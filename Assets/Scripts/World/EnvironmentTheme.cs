using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>A look for the world: two parallax layers and the matching ground color.</summary>
    [CreateAssetMenu(menuName = "Running Worker/Environment Theme", fileName = "Theme")]
    public sealed class EnvironmentTheme : ScriptableObject
    {
        [SerializeField] private string displayName;
        [Tooltip("Opaque layer at the back: sky and distant scenery.")]
        [SerializeField] private Sprite farLayer;
        [Tooltip("Transparent layer in front of it: hills, trees and the ground line.")]
        [SerializeField] private Sprite nearLayer;
        [SerializeField] private Color groundColor = Color.gray;

        public string DisplayName => displayName;

        public Sprite FarLayer => farLayer;

        public Sprite NearLayer => nearLayer;

        public Color GroundColor => groundColor;
    }
}
