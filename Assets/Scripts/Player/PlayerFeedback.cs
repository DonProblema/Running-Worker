using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>Animation, particles, blinking and sound reacting to <see cref="PlayerController"/> events.</summary>
    [RequireComponent(typeof(PlayerController))]
    [DisallowMultipleComponent]
    public sealed class PlayerFeedback : MonoBehaviour
    {
        private static readonly int JumpTrigger = Animator.StringToHash("Jump_trig");
        private static readonly int RunningBool = Animator.StringToHash("Running_b");
        private static readonly int GroundedBool = Animator.StringToHash("Grounded_b");
        private static readonly int DeathBool = Animator.StringToHash("Death_b");

        [SerializeField] private Animator animator;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private ParticleSystem dirtParticle;
        [SerializeField] private ParticleSystem explosionParticle;
        [Tooltip("Played when a life is lost; the explosion is kept for the final crash.")]
        [SerializeField] private ParticleSystem hitParticle;
        [SerializeField] private AudioClip[] jumpClips = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] crashClips = System.Array.Empty<AudioClip>();
        [Tooltip("Played on the final crash; falls back to the crash clips when empty.")]
        [SerializeField] private AudioClip[] deathClips = System.Array.Empty<AudioClip>();
        [Tooltip("Random pitch variation, so repeated sounds do not feel mechanical.")]
        [SerializeField, Range(0f, 0.3f)] private float pitchJitter = 0.06f;
        [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float crashVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] private float hurtVolume = 0.4f;
        [Tooltip("Seconds the body stays visible or hidden while blinking.")]
        [SerializeField, Min(0.02f)] private float blinkInterval = 0.1f;

        private readonly List<Renderer> bodyRenderers = new List<Renderer>();
        private PlayerController player;
        private Coroutine blinking;

        private void Awake()
        {
            player = GetComponent<PlayerController>();

            // Blink the character only, not its particle effects.
            foreach (Renderer candidate in GetComponentsInChildren<Renderer>(true))
            {
                if (!(candidate is ParticleSystemRenderer))
                {
                    bodyRenderers.Add(candidate);
                }
            }
        }

        private void OnEnable()
        {
            player.ControllableChanged += OnControllableChanged;
            player.Jumped += OnJumped;
            player.Landed += OnLanded;
            player.Damaged += OnDamaged;
            player.Died += OnDied;
        }

        private void OnDisable()
        {
            player.ControllableChanged -= OnControllableChanged;
            player.Jumped -= OnJumped;
            player.Landed -= OnLanded;
            player.Damaged -= OnDamaged;
            player.Died -= OnDied;
            StopBlinking();
        }

        // Idle in the menu, running once the run starts. A pause never goes back to idle: time is frozen,
        // and a restart reloads the scene.
        private void OnControllableChanged(bool controllable)
        {
            if (!controllable)
            {
                return;
            }

            if (animator != null)
            {
                animator.SetBool(RunningBool, true);
            }

            if (dirtParticle != null && player.IsGrounded)
            {
                dirtParticle.Play();
            }
        }

        private void OnJumped()
        {
            if (animator != null)
            {
                animator.SetBool(GroundedBool, false);
                animator.SetTrigger(JumpTrigger);
            }

            if (dirtParticle != null)
            {
                dirtParticle.Stop();
            }

            PlayOneShot(jumpClips, jumpVolume);
        }

        private void OnLanded()
        {
            if (animator != null)
            {
                animator.SetBool(GroundedBool, true);
            }

            if (dirtParticle != null)
            {
                dirtParticle.Play();
            }
        }

        private void OnDamaged(float invulnerableSeconds)
        {
            if (hitParticle != null)
            {
                hitParticle.Play();
            }

            PlayOneShot(crashClips, hurtVolume);
            StopBlinking();
            blinking = StartCoroutine(Blink(invulnerableSeconds));
        }

        private void OnDied()
        {
            StopBlinking();

            if (animator != null)
            {
                animator.SetBool(DeathBool, true);
            }

            if (dirtParticle != null)
            {
                dirtParticle.Stop();
            }

            if (explosionParticle != null)
            {
                explosionParticle.Play();
            }

            PlayOneShot(deathClips.Length > 0 ? deathClips : crashClips, crashVolume);
        }

        private IEnumerator Blink(float seconds)
        {
            // Scaled time: blinking freezes with the game while paused, like the invulnerability timer.
            var wait = new WaitForSeconds(blinkInterval);
            bool visible = true;
            for (float elapsed = 0f; elapsed < seconds; elapsed += blinkInterval)
            {
                visible = !visible;
                SetVisible(visible);
                yield return wait;
            }

            SetVisible(true);
            blinking = null;
        }

        private void StopBlinking()
        {
            if (blinking != null)
            {
                StopCoroutine(blinking);
                blinking = null;
            }

            SetVisible(true);
        }

        private void SetVisible(bool visible)
        {
            foreach (Renderer bodyRenderer in bodyRenderers)
            {
                bodyRenderer.enabled = visible;
            }
        }

        private void PlayOneShot(AudioClip[] clips, float volume)
        {
            AudioClip clip = AudioUtil.PickRandom(clips);
            if (audioSource != null && clip != null)
            {
                audioSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
                audioSource.PlayOneShot(clip, volume);
            }
        }
    }
}
