using UnityEngine;

public class MoveLeft : MonoBehaviour
{
    private PlayerController playerControllerScript;
    private float leftBound = -15;

    void Start()
    {
        // FindObjectOfType does not depend on the GameObject being named "Player".
        playerControllerScript = FindObjectOfType<PlayerController>();
    }

    void Update()
    {
        if (playerControllerScript != null && !playerControllerScript.gameOver)
        {
            transform.Translate(Vector3.left * Time.deltaTime * playerControllerScript.CurrentSpeed);
        }

        // Only spawned objects are destroyed; the background also uses this
        // script but is recycled by RepeatBackground instead.
        if (transform.position.x < leftBound &&
            (gameObject.CompareTag("Obstacle") || gameObject.CompareTag("Food")))
        {
            Destroy(gameObject);
        }
    }
}
