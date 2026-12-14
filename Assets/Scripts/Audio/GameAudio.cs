using System.Collections;
using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>Background music and the sounds of run events (food, extra lives).</summary>
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Music")]
        [Tooltip("One track is picked at random for each run.")]
        [SerializeField] private AudioClip[] musicTracks = System.Array.Empty<AudioClip>();
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float gameOverMusicVolume = 0.12f;
        [SerializeField, Min(0f)] private float fadeSeconds = 1.2f;

        [Header("Effects")]
        [SerializeField] private AudioClip collectClip;
        [SerializeField, Range(0f, 1f)] private float collectVolume = 0.6f;
        [Tooltip("Pitch added per combo step, so a streak sounds like it is climbing.")]
        [SerializeField, Range(0f, 0.2f)] private float comboPitchStep = 0.07f;
        [SerializeField] private AudioClip extraLifeClip;
        [SerializeField, Range(0f, 1f)] private float extraLifeVolume = 0.7f;

        private int lives;
        private Coroutine fade;

        private void Start()
        {
            GameSession session = game.Session;
            lives = session.Lives;
            session.FoodCollected += OnFoodCollected;
            session.LivesChanged += OnLivesChanged;
            session.StateChanged += OnStateChanged;
            PlayMusic();
        }

        private void OnDestroy()
        {
            if (game == null || game.Session == null)
            {
                return;
            }

            game.Session.FoodCollected -= OnFoodCollected;
            game.Session.LivesChanged -= OnLivesChanged;
            game.Session.StateChanged -= OnStateChanged;
        }

        private void PlayMusic()
        {
            AudioClip track = AudioUtil.PickRandom(musicTracks);
            if (musicSource == null || track == null)
            {
                return;
            }

            musicSource.clip = track;
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        private void OnFoodCollected(int points)
        {
            int multiplier = Mathf.Max(1, points / Mathf.Max(1, game.Session.Rules.FoodPoints));
            PlayEffect(collectClip, collectVolume, 1f + (comboPitchStep * (multiplier - 1)));
        }

        private void OnLivesChanged(int current)
        {
            if (current > lives)
            {
                PlayEffect(extraLifeClip, extraLifeVolume, 1f);
            }

            lives = current;
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.GameOver && musicSource != null)
            {
                if (fade != null)
                {
                    StopCoroutine(fade);
                }

                fade = StartCoroutine(FadeMusic(gameOverMusicVolume));
            }
        }

        private IEnumerator FadeMusic(float target)
        {
            float from = musicSource.volume;
            for (float elapsed = 0f; elapsed < fadeSeconds; elapsed += Time.unscaledDeltaTime)
            {
                musicSource.volume = Mathf.Lerp(from, target, elapsed / fadeSeconds);
                yield return null;
            }

            musicSource.volume = target;
            fade = null;
        }

        private void PlayEffect(AudioClip clip, float volume, float pitch)
        {
            if (sfxSource == null || clip == null)
            {
                return;
            }

            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
