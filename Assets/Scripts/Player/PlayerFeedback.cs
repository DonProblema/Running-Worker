using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>Animation, particles and sound reacting to <see cref="PlayerController"/> events.</summary>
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
        [SerializeField] private AudioClip jumpClip;
        [SerializeField] private AudioClip crashClip;
        [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float crashVolume = 0.6f;

        private PlayerController player;

        private void Awake() => player = GetComponent<PlayerController>();

        private void OnEnable()
        {
            player.Jumped += OnJumped;
            player.Landed += OnLanded;
            player.Crashed += OnCrashed;
        }

        private void OnDisable()
        {
            player.Jumped -= OnJumped;
            player.Landed -= OnLanded;
            player.Crashed -= OnCrashed;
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

            PlayOneShot(jumpClip, jumpVolume);
        }

        private void OnLanded()
        {
            if (dirtParticle != null)
            {
                dirtParticle.Play();
            }
        }

        private void OnCrashed()
        {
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

            PlayOneShot(crashClip, crashVolume);
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip, volume);
            }
        }
    }
}
