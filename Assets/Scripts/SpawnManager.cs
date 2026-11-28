using System.Collections;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    // [0] = obstacle prefab, [1] = food prefab
    public GameObject[] objectPrefab;
    private Vector3 spawnPosObstacle = new Vector3(25, 0, 0);
    private Vector3 spawnPosFood = new Vector3(25, 5, 0);
    // Chance (0-1) of spawning a hamburger together with an obstacle.
    [Range(0f, 1f)] public float foodChance = 0.7f;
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
            float t = playerControllerScript.RunTime;
            yield return new WaitForSeconds(Random.Range(
                GameDifficulty.MinSpawnDelayAt(t), GameDifficulty.MaxSpawnDelayAt(t)));

            if (playerControllerScript.gameOver || !playerControllerScript.isGameActive)
            {
                break;
            }

            Spawn(0, spawnPosObstacle);
            if (Random.value < foodChance)
            {
                Spawn(1, spawnPosFood);
            }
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
