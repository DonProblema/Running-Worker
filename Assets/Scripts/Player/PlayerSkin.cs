using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>
    /// Applies a <see cref="CharacterSkin"/> to the runner's renderers with a property block, so every skin
    /// shares one material and no material instances are created.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerSkin : MonoBehaviour
    {
        private static readonly int MainTexture = Shader.PropertyToID("_MainTex");
        private static readonly int Tint = Shader.PropertyToID("_Color");

        [SerializeField] private Renderer[] renderers = System.Array.Empty<Renderer>();
        [Tooltip("Tint of a locked skin previewed in the menu.")]
        [SerializeField] private Color lockedTint = new Color(0.12f, 0.12f, 0.16f);

        private MaterialPropertyBlock block;

        /// <summary>Shows the skin; a locked one is drawn as a dark silhouette.</summary>
        public void Apply(CharacterSkin skin, bool locked = false)
        {
            if (skin == null || skin.Texture == null)
            {
                return;
            }

            block ??= new MaterialPropertyBlock();
            foreach (Renderer target in renderers)
            {
                target.GetPropertyBlock(block);
                block.SetTexture(MainTexture, skin.Texture);
                block.SetColor(Tint, locked ? lockedTint : Color.white);
                target.SetPropertyBlock(block);
            }
        }
    }
}
