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
        private static readonly int DeathBool = Animator.StringToHash("Death_b");
        private static readonly int DeathTypeInt = Animator.StringToHash("DeathType_int");

        [SerializeField] private Animator animator;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private ParticleSystem dirtParticle;
        [SerializeField] private ParticleSystem explosionParticle;
        [SerializeField] private AudioClip[] jumpClips = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] crashClips = System.Array.Empty<AudioClip>();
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
            player.Jumped += OnJumped;
            player.Landed += OnLanded;
            player.Damaged += OnDamaged;
            player.Died += OnDied;
        }

        private void OnDisable()
        {
            player.Jumped -= OnJumped;
            player.Landed -= OnLanded;
            player.Damaged -= OnDamaged;
            player.Died -= OnDied;
            StopBlinking();
        }

        private void OnJumped()
        {
            if (animator != null)
            {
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
            if (dirtParticle != null)
            {
                dirtParticle.Play();
            }
        }

        private void OnDamaged(float invulnerableSeconds)
        {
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
                animator.SetInteger(DeathTypeInt, 1);
            }

            if (dirtParticle != null)
            {
                dirtParticle.Stop();
            }

            if (explosionParticle != null)
            {
                explosionParticle.Play();
            }

            PlayOneShot(crashClips, crashVolume);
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
