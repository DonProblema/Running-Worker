// One-off migration of the Game scene for Phase 2b: audio, camera shake and the new HUD.
// Run it once from Tools > Running Worker > Apply Phase 2b scene setup, verify the scene and
// then delete this file: it is intentionally not kept in the project.
using System;
using RunningWorker.Gameplay;
using RunningWorker.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal static class Phase2bSceneSetup
{
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string HeartPath = "Assets/UI/Heart.png";
    private const string CollectClipPath = "Assets/Audio/Collect.wav";
    private const string ExtraLifeClipPath = "Assets/Audio/ExtraLife.wav";
    private const string CourseSound = "Assets/Course Library/Sound/";

    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    private static readonly Vector2 TopRight = new Vector2(1f, 1f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.6f);
    private static readonly Color ComboColor = new Color(1f, 0.84f, 0.29f);
    private static readonly Color HeartColor = new Color(1f, 0.27f, 0.33f);

    [MenuItem("Tools/Running Worker/Apply Phase 2b scene setup")]
    private static void Apply()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        try
        {
            Sprite heart = ImportHeartSprite();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Migrate(scene, heart);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Phase 2b scene setup applied. Press Play to verify, then delete Assets/Editor.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Phase 2b scene setup failed", exception.Message, "OK");
        }
    }

    private static Sprite ImportHeartSprite()
    {
        var importer = AssetImporter.GetAtPath(HeartPath) as TextureImporter;
        if (importer == null)
        {
            throw new InvalidOperationException($"'{HeartPath}' was not found.");
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return Load<Sprite>(HeartPath);
    }

    private static void Migrate(Scene scene, Sprite heartSprite)
    {
        GameObject canvas = FindRoot(scene, "Canvas");
        if (FindChildOrNull(canvas, "HUD Panel") != null)
        {
            throw new InvalidOperationException("The Phase 2b setup was already applied to this scene.");
        }

        GameManager manager = Require<GameManager>(FindRoot(scene, "GameManager"));
        SetupAudioAndCamera(scene, manager);
        SetupPlayerSounds(scene);
        SetupCanvasScaler(canvas);
        SetupHud(canvas, manager, heartSprite);
    }

    private static void SetupAudioAndCamera(Scene scene, GameManager manager)
    {
        GameObject camera = FindRoot(scene, "Main Camera");
        AudioSource[] sources = camera.GetComponents<AudioSource>();
        AudioSource music = sources.Length > 0 ? sources[0] : camera.AddComponent<AudioSource>();
        AudioSource sfx = sources.Length > 1 ? sources[1] : camera.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        sfx.playOnAwake = false;
        sfx.loop = false;

        GameAudio audio = GetOrAdd<GameAudio>(camera);
        Set(audio, "game", manager);
        Set(audio, "musicSource", music);
        Set(audio, "sfxSource", sfx);
        SetArray(audio, "musicTracks", LoadAll<AudioClip>(
            CourseSound + "Music/cron_audio_8-bit_modern01.ogg",
            CourseSound + "Music/cron_audio_8-bit_modern02.ogg",
            CourseSound + "Music/cron_audio_8-bit_modern03.ogg"));
        Set(audio, "collectClip", Load<AudioClip>(CollectClipPath));
        Set(audio, "extraLifeClip", Load<AudioClip>(ExtraLifeClipPath));

        CameraShake shake = GetOrAdd<CameraShake>(camera);
        Set(shake, "game", manager);
    }

    private static void SetupPlayerSounds(Scene scene)
    {
        PlayerFeedback feedback = Require<PlayerFeedback>(FindRoot(scene, "Player"));
        SetArray(feedback, "jumpClips", LoadAll<AudioClip>(
            CourseSound + "SFX/jump1.wav", CourseSound + "SFX/jump2.wav", CourseSound + "SFX/jump3.wav"));
        SetArray(feedback, "crashClips", LoadAll<AudioClip>(
            CourseSound + "SFX/crash1.wav", CourseSound + "SFX/crash2.wav", CourseSound + "SFX/crash3.wav"));
    }

    // Scale with the screen, so the HUD reads the same on a phone, a browser window and a monitor.
    private static void SetupCanvasScaler(GameObject canvas)
    {
        CanvasScaler scaler = Require<CanvasScaler>(canvas);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        EditorUtility.SetDirty(scaler);
    }

    private static void SetupHud(GameObject canvas, GameManager manager, Sprite heartSprite)
    {
        // Existing elements, reused so they keep their font and style.
        TextMeshProUGUI scoreText = FindText(canvas, "Score Text");
        TextMeshProUGUI titleText = FindText(canvas, "Title Text");
        TextMeshProUGUI gameOverText = FindText(canvas, "Game Over Text");
        TextMeshProUGUI pausedText = FindText(canvas, "Paused Text");
        Button startButton = Require<Button>(FindChild(canvas, "Start Button"));
        Button restartButton = Require<Button>(FindChild(canvas, "Restart Button"));

        // HUD: stats top left, lives top right, combo and pause top center.
        GameObject hudPanel = CreatePanel(canvas, "HUD Panel", overlay: false);
        Place(scoreText.gameObject, hudPanel, TopLeft, new Vector2(24f, -16f), new Vector2(420f, 56f));
        Style(scoreText, "0", 44f, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI distanceText = CloneText(scoreText, hudPanel, "Distance Text", "0 m", 26f,
            TextAlignmentOptions.TopLeft, TopLeft, new Vector2(24f, -70f), new Vector2(420f, 34f));
        TextMeshProUGUI bestText = CloneText(scoreText, hudPanel, "Best Text", "Best 0", 22f,
            TextAlignmentOptions.TopLeft, TopLeft, new Vector2(24f, -102f), new Vector2(420f, 30f));
        TextMeshProUGUI comboText = CloneText(scoreText, hudPanel, "Combo Text", "x2 COMBO", 40f,
            TextAlignmentOptions.Center, TopCenter, new Vector2(0f, -90f), new Vector2(420f, 56f));
        comboText.color = ComboColor;

        Button pauseButton = CloneButton(restartButton, hudPanel, "Pause Button", "II",
            TopCenter, new Vector2(0f, -16f), new Vector2(56f, 56f));

        GameObject lives = CreateRect("Lives", hudPanel);
        Place(lives, hudPanel, TopRight, new Vector2(-24f, -16f), new Vector2(240f, 44f));
        HorizontalLayoutGroup layout = lives.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperRight;
        layout.spacing = 8f;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        GameObject heart = CreateRect("Heart", lives);
        ((RectTransform)heart.transform).sizeDelta = new Vector2(44f, 44f);
        Image heartImage = heart.AddComponent<Image>();
        heartImage.sprite = heartSprite;
        heartImage.color = HeartColor;
        heartImage.preserveAspect = true;
        heartImage.raycastTarget = false;

        GameObject progress = CreateRect("Life Progress", hudPanel);
        Place(progress, hudPanel, TopRight, new Vector2(-24f, -70f), new Vector2(152f, 10f));
        Image progressBackground = progress.AddComponent<Image>();
        progressBackground.color = new Color(0f, 0f, 0f, 0.45f);
        progressBackground.raycastTarget = false;

        GameObject fill = CreateRect("Fill", progress);
        var fillRect = (RectTransform)fill.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0.5f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = HeartColor;
        fillImage.raycastTarget = false;

        TextMeshProUGUI progressText = CloneText(scoreText, progress, "Life Progress Text", "Next life 0/8", 18f,
            TextAlignmentOptions.TopRight, TopRight, new Vector2(0f, -14f), new Vector2(260f, 26f));

        // Menu.
        GameObject menuPanel = CreatePanel(canvas, "Menu Panel", overlay: false);
        Reparent(titleText.gameObject, menuPanel);
        Reparent(startButton.gameObject, menuPanel);
        TextMeshProUGUI menuBestText = CloneText(scoreText, menuPanel, "Menu Best Text", "Best 0", 26f,
            TextAlignmentOptions.Center, Center, new Vector2(0f, -110f), new Vector2(600f, 40f));
        CloneText(scoreText, menuPanel, "Controls Text", "Space / Up / Tap: jump      Esc / P: pause", 20f,
            TextAlignmentOptions.Center, Center, new Vector2(0f, -150f), new Vector2(900f, 32f));

        // Pause.
        GameObject pausePanel = CreatePanel(canvas, "Pause Panel", overlay: true);
        Place(pausedText.gameObject, pausePanel, Center, new Vector2(0f, 70f), new Vector2(600f, 120f));
        Button resumeButton = CloneButton(restartButton, pausePanel, "Resume Button", "Resume",
            Center, new Vector2(0f, -30f), new Vector2(220f, 44f));
        Button pauseRestartButton = CloneButton(restartButton, pausePanel, "Pause Restart Button", "Restart",
            Center, new Vector2(0f, -86f), new Vector2(220f, 44f));

        // Game over.
        GameObject gameOverPanel = CreatePanel(canvas, "Game Over Panel", overlay: true);
        Place(gameOverText.gameObject, gameOverPanel, Center, new Vector2(0f, 140f), new Vector2(700f, 90f));
        TextMeshProUGUI summaryText = CloneText(scoreText, gameOverPanel, "Summary Text", "Score  0", 30f,
            TextAlignmentOptions.Center, Center, new Vector2(0f, 10f), new Vector2(700f, 170f));
        Place(restartButton.gameObject, gameOverPanel, Center, new Vector2(0f, -120f), new Vector2(220f, 44f));
        SetLabel(restartButton, "Restart");

        // Draw order: HUD, then menu, then the overlays on top.
        hudPanel.transform.SetAsLastSibling();
        menuPanel.transform.SetAsLastSibling();
        pausePanel.transform.SetAsLastSibling();
        gameOverPanel.transform.SetAsLastSibling();

        // Views.
        StatsView stats = hudPanel.AddComponent<StatsView>();
        Set(stats, "game", manager);
        Set(stats, "scoreText", scoreText);
        Set(stats, "distanceText", distanceText);
        Set(stats, "bestText", bestText);

        LivesView livesView = lives.AddComponent<LivesView>();
        Set(livesView, "game", manager);
        Set(livesView, "heartTemplate", heartImage);
        Set(livesView, "progressRoot", progress);
        Set(livesView, "progressFill", fillRect);
        Set(livesView, "progressText", progressText);

        ComboView comboView = hudPanel.AddComponent<ComboView>();
        Set(comboView, "game", manager);
        Set(comboView, "label", comboText);

        // GameHud keeps its GUID; its old fields (title, score, paused texts) are dropped on save.
        GameHud hud = Require<GameHud>(canvas);
        Set(hud, "game", manager);
        Set(hud, "menuPanel", menuPanel);
        Set(hud, "hudPanel", hudPanel);
        Set(hud, "pausePanel", pausePanel);
        Set(hud, "gameOverPanel", gameOverPanel);
        Set(hud, "startButton", startButton);
        Set(hud, "pauseButton", pauseButton);
        Set(hud, "resumeButton", resumeButton);
        Set(hud, "pauseRestartButton", pauseRestartButton);
        Set(hud, "restartButton", restartButton);
        Set(hud, "menuBestText", menuBestText);
        Set(hud, "summaryText", summaryText);

        // Elements are always active inside their panel; GameHud only switches the panels.
        foreach (GameObject element in new[]
                 {
                     titleText.gameObject, startButton.gameObject, scoreText.gameObject, gameOverText.gameObject,
                     pausedText.gameObject, restartButton.gameObject,
                 })
        {
            element.SetActive(true);
        }

        menuPanel.SetActive(true);
        hudPanel.SetActive(false);
        pausePanel.SetActive(false);
        gameOverPanel.SetActive(false);
    }

    private static GameObject CreatePanel(GameObject canvas, string name, bool overlay)
    {
        GameObject panel = CreateRect(name, canvas);
        var rect = (RectTransform)panel.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        if (overlay)
        {
            Image image = panel.AddComponent<Image>();
            image.color = OverlayColor;
        }

        return panel;
    }

    private static GameObject CreateRect(string name, GameObject parent)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = parent.layer;
        gameObject.transform.SetParent(parent.transform, false);
        return gameObject;
    }

    private static void Reparent(GameObject child, GameObject parent) => child.transform.SetParent(parent.transform, false);

    private static void Place(GameObject element, GameObject parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        element.transform.SetParent(parent.transform, false);
        var rect = (RectTransform)element.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static TextMeshProUGUI CloneText(TextMeshProUGUI template, GameObject parent, string name, string text,
        float fontSize, TextAlignmentOptions alignment, Vector2 anchor, Vector2 position, Vector2 size)
    {
        TextMeshProUGUI clone = Object.Instantiate(template, parent.transform);
        clone.name = name;
        clone.gameObject.SetActive(true);
        Place(clone.gameObject, parent, anchor, position, size);
        Style(clone, text, fontSize, alignment);
        return clone;
    }

    private static void Style(TextMeshProUGUI label, string text, float fontSize, TextAlignmentOptions alignment)
    {
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        EditorUtility.SetDirty(label);
    }

    private static Button CloneButton(Button template, GameObject parent, string name, string label,
        Vector2 anchor, Vector2 position, Vector2 size)
    {
        Button clone = Object.Instantiate(template, parent.transform);
        clone.name = name;
        clone.gameObject.SetActive(true);
        Place(clone.gameObject, parent, anchor, position, size);
        SetLabel(clone, label);
        return clone;
    }

    private static void SetLabel(Button button, string label)
    {
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null)
        {
            text.text = label;
            EditorUtility.SetDirty(text);
        }
    }

    private static void Set(Component target, string field, Object value)
    {
        if (value == null)
        {
            throw new InvalidOperationException($"Value for {target.GetType().Name}.{field} on '{target.name}' was not found.");
        }

        var serialized = new SerializedObject(target);
        FindProperty(serialized, target, field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(Component target, string field, Object[] values)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = FindProperty(serialized, target, field);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SerializedProperty FindProperty(SerializedObject serialized, Component target, string field)
        => serialized.FindProperty(field)
            ?? throw new InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");

    // Explicit == null checks: Unity objects override equality, so ?? would miss destroyed objects.
    private static T GetOrAdd<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    private static T Require<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        if (component == null)
        {
            throw new InvalidOperationException($"'{gameObject.name}' has no {typeof(T).Name}.");
        }

        return component;
    }

    private static TextMeshProUGUI FindText(GameObject parent, string name) => Require<TextMeshProUGUI>(FindChild(parent, name));

    private static GameObject FindRoot(Scene scene, string name)
        => Array.Find(scene.GetRootGameObjects(), root => root.name == name)
            ?? throw new InvalidOperationException($"Root object '{name}' was not found in {scene.name}.");

    private static GameObject FindChild(GameObject parent, string name)
        => FindChildOrNull(parent, name)
            ?? throw new InvalidOperationException($"Child '{name}' was not found under '{parent.name}'.");

    private static GameObject FindChildOrNull(GameObject parent, string name)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name)
            {
                return child.gameObject;
            }
        }

        return null;
    }

    private static T Load<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            throw new InvalidOperationException($"Asset '{path}' was not found.");
        }

        return asset;
    }

    private static T[] LoadAll<T>(params string[] paths) where T : Object => Array.ConvertAll(paths, Load<T>);
}
