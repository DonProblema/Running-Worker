using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>Snaps scenery back to its start once it has scrolled half its width.</summary>
    [RequireComponent(typeof(BoxCollider))]
    [DisallowMultipleComponent]
    public sealed class RepeatBackground : MonoBehaviour
    {
        private Vector3 startPosition;
        private float repeatWidth;

        private void Start()
        {
            startPosition = transform.position;
            repeatWidth = GetComponent<BoxCollider>().size.x / 2f;
        }

        private void Update()
        {
            if (transform.position.x < startPosition.x - repeatWidth)
            {
                transform.position = startPosition;
            }
        }
    }
}
