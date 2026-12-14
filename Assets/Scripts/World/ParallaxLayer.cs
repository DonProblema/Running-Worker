using System.Collections;
using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>
    /// A row of tiles that scrolls slower than the run, so it looks further away, and loops by jumping back one
    /// tile. It has two decks of tiles at the same place: one shows the current sprite, the other fades in the next.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [Tooltip("Multiplier on the run speed: lower for layers further away.")]
        [SerializeField, Min(0f)] private float speedScale = 0.2f;
        [Tooltip("Width of one tile, in world units: the layer jumps back by it to loop.")]
        [SerializeField, Min(0.01f)] private float tileWidth = 20f;
        [Tooltip("Sorting order of the shown deck; the incoming deck draws just above it.")]
        [SerializeField] private int sortingOrder;
        [Tooltip("An opaque layer keeps the old sprite under the new one while fading, so nothing behind shows through.")]
        [SerializeField] private bool opaque;
        [SerializeField] private SpriteRenderer[] deckA = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private SpriteRenderer[] deckB = System.Array.Empty<SpriteRenderer>();

        private SpriteRenderer[] shown;
        private SpriteRenderer[] incoming;
        private float startX;
        private Coroutine fading;

        /// <summary>Shows a sprite at once, for the first theme of the run.</summary>
        public void Show(Sprite sprite)
        {
            FinishFade();
            SetSprite(shown, sprite);
            SetAlpha(shown, 1f);
            SetAlpha(incoming, 0f);
        }

        /// <summary>Cross-fades to another sprite.</summary>
        public void FadeTo(Sprite sprite, float seconds)
        {
            FinishFade();
            fading = StartCoroutine(Fade(sprite, seconds));
        }

        private void Awake()
        {
            shown = deckA;
            incoming = deckB;
            startX = transform.localPosition.x;
        }

        private void Update()
        {
            if (game == null || game.Session.State == GameState.GameOver)
            {
                return;
            }

            Vector3 position = transform.localPosition;
            position.x -= game.Session.Speed * speedScale * Time.deltaTime;
            while (position.x <= startX - tileWidth)
            {
                position.x += tileWidth;
            }

            transform.localPosition = position;
        }

        private IEnumerator Fade(Sprite sprite, float seconds)
        {
            SetSprite(incoming, sprite);
            SetOrder(shown, sortingOrder);
            SetOrder(incoming, sortingOrder + 1);

            // Scaled time: the fade freezes with the game while paused.
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
            {
                float progress = elapsed / seconds;
                SetAlpha(incoming, progress);
                if (!opaque)
                {
                    SetAlpha(shown, 1f - progress);
                }

                yield return null;
            }

            fading = null;
            Swap();
        }

        // Jumps an interrupted fade to its end, so a new one always starts from a single visible deck.
        private void FinishFade()
        {
            if (fading == null)
            {
                return;
            }

            StopCoroutine(fading);
            fading = null;
            Swap();
        }

        private void Swap()
        {
            SetAlpha(incoming, 1f);
            SetAlpha(shown, 0f);
            (shown, incoming) = (incoming, shown);
        }

        private static void SetSprite(SpriteRenderer[] deck, Sprite sprite)
        {
            foreach (SpriteRenderer tile in deck)
            {
                tile.sprite = sprite;
            }
        }

        private static void SetAlpha(SpriteRenderer[] deck, float alpha)
        {
            foreach (SpriteRenderer tile in deck)
            {
                Color color = tile.color;
                color.a = alpha;
                tile.color = color;
            }
        }

        private static void SetOrder(SpriteRenderer[] deck, int order)
        {
            foreach (SpriteRenderer tile in deck)
            {
                tile.sortingOrder = order;
            }
        }
    }
}
