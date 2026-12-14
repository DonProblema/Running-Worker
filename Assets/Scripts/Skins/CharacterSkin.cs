using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>A look for the runner: a texture for the shared character model, and how it is unlocked.</summary>
    [CreateAssetMenu(menuName = "Running Worker/Character Skin", fileName = "Skin")]
    public sealed class CharacterSkin : ScriptableObject
    {
        [Tooltip("Stable id, saved in player preferences. Do not change it once released.")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Texture2D texture;
        [Tooltip("Best score needed to unlock the skin; 0 means always available.")]
        [SerializeField, Min(0)] private int requiredBestScore;
        [Tooltip("Store item that grants the skin once the game is connected to Liveforge; empty if none.")]
        [SerializeField] private string storeSku;

        public string Id => id;

        public string DisplayName => displayName;

        public Texture2D Texture => texture;

        public int RequiredBestScore => requiredBestScore;

        public string StoreSku => storeSku;

        public SkinInfo ToInfo() => new SkinInfo(id, requiredBestScore);
    }
}
