using System.Collections;
using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>
    /// Starts each run in a random environment theme and moves to a different one every few hundred meters,
    /// fading the parallax layers and the ground color. <see cref="ThemeRotation"/> decides which theme is next.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ThemeController : MonoBehaviour
    {
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");

        [SerializeField] private GameManager game;
        [SerializeField] private EnvironmentTheme[] themes = System.Array.Empty<EnvironmentTheme>();
        [SerializeField] private ParallaxLayer farLayer;
        [SerializeField] private ParallaxLayer nearLayer;
        [SerializeField] private Renderer ground;
        [SerializeField, Min(50f)] private float metersPerTheme = 400f;
        [SerializeField, Min(0f)] private float fadeSeconds = 2f;

        private ThemeRotation rotation;
        private MaterialPropertyBlock groundBlock;
        private Color groundColor;
        private Coroutine groundFade;

        private void Start()
        {
            rotation = new ThemeRotation(themes.Length, metersPerTheme, UnityRandomSource.Instance);
            EnvironmentTheme theme = themes[rotation.Current];
            farLayer.Show(theme.FarLayer);
            nearLayer.Show(theme.NearLayer);
            SetGroundColor(theme.GroundColor);
        }

        private void Update()
        {
            if (!rotation.Advance(game.Session.Distance))
            {
                return;
            }

            EnvironmentTheme theme = themes[rotation.Current];
            farLayer.FadeTo(theme.FarLayer, fadeSeconds);
            nearLayer.FadeTo(theme.NearLayer, fadeSeconds);

            if (groundFade != null)
            {
                StopCoroutine(groundFade);
            }

            groundFade = StartCoroutine(FadeGround(theme.GroundColor));
        }

        private IEnumerator FadeGround(Color target)
        {
            Color from = groundColor;
            for (float elapsed = 0f; elapsed < fadeSeconds; elapsed += Time.deltaTime)
            {
                SetGroundColor(Color.Lerp(from, target, elapsed / fadeSeconds));
                yield return null;
            }

            SetGroundColor(target);
            groundFade = null;
        }

        // A property block tints the ground without creating a material copy.
        private void SetGroundColor(Color color)
        {
            groundColor = color;
            if (ground == null)
            {
                return;
            }

            groundBlock ??= new MaterialPropertyBlock();
            ground.GetPropertyBlock(groundBlock);
            groundBlock.SetColor(ColorProperty, color);
            ground.SetPropertyBlock(groundBlock);
        }
    }
}
