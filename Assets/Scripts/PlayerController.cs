using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    // Physics.gravity is a global, static value that survives scene reloads.
    // We capture the project default exactly once so that restarting the game
    // never multiplies the gravity again (previously it compounded on every
    // restart because the reset used 9.8 instead of the real project value).
    private static Vector3? defaultGravity;

    private Rigidbody playerRb;
    private Animator playerAnim;
    private AudioSource playerAudio;
    public ParticleSystem explosionParticle;
    public ParticleSystem dirtParticle;
    public AudioClip jumpSound;
    public AudioClip crashSound;
    public TextMeshProUGUI gameOverText;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI scoreText;
    public Button restartButton;
    public Button startButton;
    private SpawnManager spawnManagerScript;
    public float jumpForce;
    public float gravityModifier;
    public bool isOnGround = true;
    public bool gameOver = false;
    public bool isGameActive = false;
    public int score = 0;

    void Start()
    {
        spawnManagerScript = FindObjectOfType<SpawnManager>();
        playerRb = GetComponent<Rigidbody>();
        playerAnim = GetComponent<Animator>();
        playerAudio = GetComponent<AudioSource>();

        if (!defaultGravity.HasValue)
        {
            defaultGravity = Physics.gravity;
        }
        Physics.gravity = defaultGravity.Value * gravityModifier;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isOnGround && !gameOver && isGameActive)
        {
            Jump();
        }

        if (Input.GetKeyDown(KeyCode.R) && gameOver)
        {
            RestartGame();
        }
    }

    private void Jump()
    {
        playerRb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        isOnGround = false;
        playerAnim.SetTrigger("Jump_trig");
        dirtParticle.Stop();
        playerAudio.PlayOneShot(jumpSound, 0.5f);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground") && !gameOver)
        {
            isOnGround = true;
            dirtParticle.Play();
        }
        else if (collision.gameObject.CompareTag("Obstacle") && !gameOver)
        {
            // Guarded with !gameOver: before, touching a second obstacle (or the
            // same one again) replayed the explosion, the crash sound and the
            // death animation.
            GameOver();
        }
        else if (collision.gameObject.CompareTag("Food"))
        {
            // Kept for compatibility in case a Food object still uses a solid collider.
            CollectFood(collision.gameObject);
        }
    }

    // Food is now a trigger so the player no longer bumps into (and gets
    // pushed by) the hamburger when collecting it.
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Food"))
        {
            CollectFood(other.gameObject);
        }
    }

    private void CollectFood(GameObject food)
    {
        // No points after the game has ended.
        if (gameOver || !isGameActive)
        {
            return;
        }

        ScorePoint();
        Destroy(food);
    }

    public void StartGame()
    {
        if (isGameActive)
        {
            return; // Avoid starting two spawn coroutines on a double click.
        }

        isGameActive = true;
        score = 0;
        titleText.gameObject.SetActive(false);
        startButton.gameObject.SetActive(false);
        UpdateScoreText();
        scoreText.gameObject.SetActive(true);
        spawnManagerScript.StartSpawning();
    }

    private void GameOver()
    {
        gameOver = true;
        explosionParticle.Play();
        playerAnim.SetBool("Death_b", true);
        playerAnim.SetInteger("DeathType_int", 1);
        dirtParticle.Stop();
        playerAudio.PlayOneShot(crashSound, 0.6f);
        gameOverText.gameObject.SetActive(true);
        restartButton.gameObject.SetActive(true);
    }

    public void RestartGame()
    {
        if (defaultGravity.HasValue)
        {
            Physics.gravity = defaultGravity.Value;
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ScorePoint()
    {
        score += 1;
        UpdateScoreText();
    }

    private void UpdateScoreText()
    {
        scoreText.text = "Score: " + score;
    }
}
