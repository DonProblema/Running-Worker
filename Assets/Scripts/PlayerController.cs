using UnityEngine;
using UnityEngine.EventSystems;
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

    // Points given for each hamburger collected.
    public int foodPoints = 10;
    // Points per metre travelled (distance = speed * time / 10).
    private float distanceScore;
    private float runTime;
    private int bestScore;
    private const string DefaultPlayerName = "Player";

    /// <summary>Current scroll speed, used by MoveLeft. Increases during a run.</summary>
    public float CurrentSpeed
    {
        get { return isGameActive ? GameDifficulty.SpeedAt(runTime) : GameDifficulty.BaseSpeed; }
    }

    /// <summary>Seconds since the current run started.</summary>
    public float RunTime { get { return runTime; } }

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

        // Mobile platforms default to 30 FPS; a runner needs 60 to feel smooth.
        Application.targetFrameRate = 60;

        bestScore = HighScoreTable.Best(XMLManager.GetOrCreate().LoadScores());
    }

    void Update()
    {
        if (isGameActive && !gameOver)
        {
            runTime += Time.deltaTime;
            distanceScore += CurrentSpeed * Time.deltaTime / 10f;
            UpdateScoreText();

            if (JumpPressed() && isOnGround)
            {
                Jump();
            }
        }

        if (Input.GetKeyDown(KeyCode.R) && gameOver)
        {
            RestartGame();
        }
    }

    /// <summary>
    /// Keyboard (Space), mouse click or screen tap. Taps on UI elements
    /// (buttons) are ignored so they don't trigger a jump.
    /// </summary>
    private bool JumpPressed()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            return true;
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Began && !IsPointerOverUI(touch.fingerId))
            {
                return true;
            }
        }

        // Mouse (desktop / WebGL). On mobile, touches are also reported as
        // mouse clicks, so skip this when there are touches to avoid doubles.
        if (Input.touchCount == 0 && Input.GetMouseButtonDown(0) && !IsPointerOverUI(-1))
        {
            return true;
        }

        return false;
    }

    private static bool IsPointerOverUI(int pointerId)
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointerId);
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
        foodScore = 0;
        distanceScore = 0f;
        runTime = 0f;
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

        SaveHighScore();
    }

    private void SaveHighScore()
    {
        XMLManager storage = XMLManager.GetOrCreate();
        var table = storage.LoadScores();
        bool isNewRecord = score > bestScore;
        if (HighScoreTable.Insert(table, new HighScoreEntry { name = DefaultPlayerName, score = score }) >= 0)
        {
            storage.SaveScores(table);
        }
        bestScore = HighScoreTable.Best(table);

        if (isNewRecord)
        {
            gameOverText.text = "Game Over\nNew record: " + score;
        }
    }

    public void RestartGame()
    {
        if (defaultGravity.HasValue)
        {
            Physics.gravity = defaultGravity.Value;
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private int foodScore;

    private void ScorePoint()
    {
        foodScore += foodPoints;
        UpdateScoreText();
    }

    private int lastShownScore = -1;

    private void UpdateScoreText()
    {
        score = foodScore + Mathf.FloorToInt(distanceScore);
        if (score == lastShownScore)
        {
            return; // Avoid allocating a new string every frame (GC spikes on mobile).
        }
        lastShownScore = score;
        scoreText.text = "Score: " + score + "   Best: " + Mathf.Max(score, bestScore);
    }
}
