using System.Collections;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    // [0] = obstacle prefab, [1] = food prefab
    public GameObject[] objectPrefab;
    private Vector3 spawnPosObstacle = new Vector3(25, 0, 0);
    private Vector3 spawnPosFood = new Vector3(25, 5, 0);
    private float minSpawnDelay = 1.5f;
    private float maxSpawnDelay = 5f;
    private PlayerController playerControllerScript;
    private Coroutine spawnRoutine;

    void Start()
    {
        playerControllerScript = FindObjectOfType<PlayerController>();
    }

    public void StartSpawning()
    {
        if (spawnRoutine != null)
        {
            return; // Already spawning.
        }
        spawnRoutine = StartCoroutine(SpawnObjects());
    }

    IEnumerator SpawnObjects()
    {
        // Stop the loop when the game is over instead of looping forever
        // until the scene is reloaded.
        while (playerControllerScript.isGameActive && !playerControllerScript.gameOver)
        {
            yield return new WaitForSeconds(Random.Range(minSpawnDelay, maxSpawnDelay));

            if (playerControllerScript.gameOver || !playerControllerScript.isGameActive)
            {
                break;
            }

            Spawn(0, spawnPosObstacle);
            Spawn(1, spawnPosFood);
        }
        spawnRoutine = null;
    }

    private void Spawn(int index, Vector3 position)
    {
        if (objectPrefab == null || index >= objectPrefab.Length || objectPrefab[index] == null)
        {
            Debug.LogWarning("SpawnManager: prefab at index " + index + " is not assigned.");
            return;
        }
        Instantiate(objectPrefab[index], position, objectPrefab[index].transform.rotation);
    }
}
