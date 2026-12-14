using RunningWorker.Core;
using RunningWorker.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RunningWorker.UI
{
    /// <summary>
    /// Menu control to browse skins. Unlocked skins are applied and saved right away; locked ones are
    /// previewed as a silhouette with what unlocks them, and the run starts with the last unlocked skin.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SkinPicker : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private SkinCatalog catalog;
        [SerializeField] private PlayerSkin player;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI lockText;

        private SkinSelection selection;

        private void Awake()
        {
            // Built in Awake, so the saved skin is on the runner before the first frame is drawn.
            selection = new SkinSelection(catalog.ToInfos(), BestScoreStore.Load(), SkinPreferences.Load());
            selection.ActiveChanged += skin => SkinPreferences.Save(skin.Id);
            Refresh();
        }

        private void OnEnable()
        {
            previousButton.onClick.AddListener(OnPrevious);
            nextButton.onClick.AddListener(OnNext);
        }

        private void OnDisable()
        {
            previousButton.onClick.RemoveListener(OnPrevious);
            nextButton.onClick.RemoveListener(OnNext);
        }

        private void Start() => game.Session.StateChanged += OnStateChanged;

        private void OnDestroy()
        {
            if (game != null && game.Session != null)
            {
                game.Session.StateChanged -= OnStateChanged;
            }
        }

        private void OnPrevious()
        {
            selection.Previous();
            Deselect();
            Refresh();
        }

        private void OnNext()
        {
            selection.Next();
            Deselect();
            Refresh();
        }

        // A run never starts with a locked preview: go back to the active skin.
        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Playing)
            {
                selection.Commit();
                Refresh();
            }
        }

        private void Refresh()
        {
            CharacterSkin skin = catalog[selection.Browsed];
            bool unlocked = selection.IsBrowsedUnlocked;
            player.Apply(skin, locked: !unlocked);

            nameText.text = skin.DisplayName;
            lockText.gameObject.SetActive(!unlocked);
            if (!unlocked)
            {
                lockText.SetText("Reach {0} points to unlock", skin.RequiredBestScore);
            }
        }

        // Same as the HUD buttons: Space must not press the arrow again while jumping.
        private static void Deselect()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }
}
