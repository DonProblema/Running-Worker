// One-off migration for Phase 5b: Kenney obstacles and food, parallax background themes, CC0 music, and the
// removal of the course and Asset Store content. Run it once from Tools > Running Worker > Apply Phase 5b world
// setup, verify the scene and then delete this file: it is intentionally not kept in the project.
using System;
using System.Collections.Generic;
using RunningWorker.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class Phase5bWorldSetup
{
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string KenneyPath = "Assets/ThirdParty/Kenney/";
    private const string MusicPath = "Assets/ThirdParty/JuhaniJunkala/";
    private const string EnvironmentFolder = "Assets/Environment";
    private const string LayersPath = EnvironmentFolder + "/Backgrounds/";
    private const string ThemesFolder = EnvironmentFolder + "/Themes";
    private const string GroundMaterialPath = EnvironmentFolder + "/Ground.mat";
    private const string OldObstaclePath = "Assets/Prefabs/Obstacle.prefab";
    private const string OldFoodPath = "Assets/Prefabs/Hamburger.prefab";
    private const string ObstaclesFolder = "Assets/Prefabs/Obstacles";
    private const string FoodFolder = "Assets/Prefabs/Food";
    private static readonly string[] RemovedFolders = { "Assets/Course Library", "Assets/AddOns" };

    // Same height as the course barrier, so jumps still clear every obstacle.
    private const float ObstacleHeight = 2f;

    // About the size of the course hamburger.
    private const float FoodSize = 1.1f;

    // Background tiles: 1024 px wide at 51.2 px per unit, from a little left of the screen to well past its right
    // edge, so the layers stay covered while they scroll one tile and jump back.
    private const float PixelsPerUnit = 51.2f;
    private const float TileWidth = 1024f / PixelsPerUnit;
    private const int TileCount = 4;
    private const float FirstTileX = -5f;

    private static readonly ThemeDefinition[] Themes =
    {
        new ThemeDefinition("grass", "Meadow", new Color(0.137f, 0.749f, 0.463f)),
        new ThemeDefinition("forest", "Forest", new Color(0.824f, 0.42f, 0.298f)),
        new ThemeDefinition("fall", "Autumn", new Color(0.824f, 0.42f, 0.298f)),
        new ThemeDefinition("desert", "Desert", new Color(0.941f, 0.89f, 0.761f)),
    };

    [MenuItem("Tools/Running Worker/Apply Phase 5b world setup")]
    private static void Apply()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        try
        {
            GameObject[] obstacles = CreatePrefabs(OldObstaclePath, ObstaclesFolder, KenneyPath + "Obstacles/",
                new[] { "construction-barrier", "construction-cone", "construction-fence" },
                new[] { "Barrier", "Cone", "Fence" }, fitHeight: ObstacleHeight, fitSize: 0f);
            GameObject[] food = CreatePrefabs(OldFoodPath, FoodFolder, KenneyPath + "Food/",
                new[] { "burger", "burger-cheese", "hot-dog", "donut-sprinkles", "fries", "sandwich" },
                new[] { "Burger", "Cheeseburger", "Hot Dog", "Donut", "Fries", "Sandwich" }, fitHeight: 0f, fitSize: FoodSize);
            EnvironmentTheme[] themes = CreateThemes();
            Material groundMaterial = CreateGroundMaterial();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Migrate(scene, obstacles, food, themes, groundMaterial);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            RemoveOldContent();
            Debug.Log("Phase 5b setup applied. Press Play to verify, then delete Assets/Editor.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Phase 5b setup failed", exception.Message, "OK");
        }
    }

    // ---- Prefabs ---------------------------------------------------------------------------------------

    // Each new prefab starts from the old one, so it keeps its tag, collider settings and ScrollLeft, and only
    // its model changes.
    private static GameObject[] CreatePrefabs(string templatePath, string folder, string modelsPath, string[] models,
        string[] names, float fitHeight, float fitSize)
    {
        EnsureFolder(folder);
        var prefabs = new GameObject[models.Length];
        for (int i = 0; i < models.Length; i++)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(templatePath);
            try
            {
                root.name = names[i];
                root.transform.localPosition = Vector3.zero;
                root.transform.localRotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;
                for (int child = root.transform.childCount - 1; child >= 0; child--)
                {
                    Object.DestroyImmediate(root.transform.GetChild(child).gameObject);
                }

                DestroyAll<MeshRenderer>(root);
                DestroyAll<MeshFilter>(root);

                var model = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"{modelsPath}{models[i]}.fbx"));
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                FitModel(root, model, fitHeight, fitSize);

                string path = $"{folder}/{names[i]}.prefab";
                AssetDatabase.DeleteAsset(path);
                prefabs[i] = PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        return prefabs;
    }

    // Turns long obstacles across the lane, scales the model, stands it on the root's origin and fits the collider.
    private static void FitModel(GameObject root, GameObject model, float height, float size)
    {
        Bounds bounds = MeasureBounds(model);
        if (height > 0f && bounds.size.x > bounds.size.z)
        {
            model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            bounds = MeasureBounds(model);
        }

        float largest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        float scale = height > 0f ? height / bounds.size.y : size / largest;
        model.transform.localScale = Vector3.one * scale;
        bounds = MeasureBounds(model);
        model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        bounds = MeasureBounds(model);

        BoxCollider collider = Require<BoxCollider>(root);
        collider.center = bounds.center;
        collider.size = bounds.size;
    }

    // World-space bounds of the model's renderers; the prefab root sits at the origin, unrotated and unscaled.
    private static Bounds MeasureBounds(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            throw new InvalidOperationException($"'{model.name}' has no renderer to measure.");
        }

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer target in renderers)
        {
            bounds.Encapsulate(target.bounds);
        }

        return bounds;
    }

    // ---- Themes ----------------------------------------------------------------------------------------

    private static EnvironmentTheme[] CreateThemes()
    {
        EnsureFolder(ThemesFolder);
        var themes = new EnvironmentTheme[Themes.Length];
        for (int i = 0; i < Themes.Length; i++)
        {
            ThemeDefinition definition = Themes[i];
            string path = $"{ThemesFolder}/{definition.Id}.asset";
            AssetDatabase.DeleteAsset(path);
            EnvironmentTheme theme = ScriptableObject.CreateInstance<EnvironmentTheme>();
            AssetDatabase.CreateAsset(theme, path);

            var serialized = new SerializedObject(theme);
            FindProperty(serialized, theme, "displayName").stringValue = definition.DisplayName;
            FindProperty(serialized, theme, "farLayer").objectReferenceValue = ImportLayer($"{definition.Id}-far.png");
            FindProperty(serialized, theme, "nearLayer").objectReferenceValue = ImportLayer($"{definition.Id}-near.png");
            FindProperty(serialized, theme, "groundColor").colorValue = definition.GroundColor;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            themes[i] = theme;
        }

        return themes;
    }

    private static Sprite ImportLayer(string file)
    {
        string path = LayersPath + file;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            throw new InvalidOperationException($"'{path}' was not found.");
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        return Load<Sprite>(path);
    }

    private static Material CreateGroundMaterial()
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            throw new InvalidOperationException("The Standard shader was not found.");
        }

        // The theme tints it at runtime with a property block; the first theme's color is the editor preview.
        var material = new Material(shader) { color = Themes[0].GroundColor };
        material.SetFloat("_Glossiness", 0f);
        AssetDatabase.DeleteAsset(GroundMaterialPath);
        AssetDatabase.CreateAsset(material, GroundMaterialPath);
        return material;
    }

    // ---- Scene -----------------------------------------------------------------------------------------

    private static void Migrate(Scene scene, GameObject[] obstacles, GameObject[] food, EnvironmentTheme[] themes,
        Material groundMaterial)
    {
        if (FindRootOrNull(scene, "Environment") != null)
        {
            throw new InvalidOperationException("The Phase 5b setup was already applied to this scene.");
        }

        GameManager manager = Require<GameManager>(FindRoot(scene, "GameManager"));

        ObstacleSpawner spawner = Require<ObstacleSpawner>(FindRoot(scene, "ObstacleSpawner"));
        SetArray(spawner, "obstaclePrefabs", obstacles);
        SetArray(spawner, "foodPrefabs", food);

        GameAudio audio = Require<GameAudio>(FindRoot(scene, "Main Camera"));
        SetArray(audio, "musicTracks", new Object[]
        {
            Load<AudioClip>(MusicPath + "stage-1.ogg"),
            Load<AudioClip>(MusicPath + "stage-2.ogg"),
            Load<AudioClip>(MusicPath + "boss-fight.ogg"),
        });

        GameObject ground = FindRoot(scene, "Ground");
        MeshRenderer groundRenderer = Require<MeshRenderer>(ground);
        groundRenderer.sharedMaterial = groundMaterial;

        // The course's city picture is replaced by the themed parallax layers.
        Object.DestroyImmediate(FindRoot(scene, "Background"));

        var environment = new GameObject("Environment");
        SceneManager.MoveGameObjectToScene(environment, scene);
        // Deck A shows the first theme in the editor, until the run picks its own.
        ParallaxLayer far = CreateLayer(environment, manager, "Far Layer", themes[0].FarLayer,
            z: 4.6f, speedScale: 0.1f, order: -20, opaque: true);
        ParallaxLayer near = CreateLayer(environment, manager, "Near Layer", themes[0].NearLayer,
            z: 4.3f, speedScale: 0.3f, order: -10, opaque: false);

        ThemeController controller = environment.AddComponent<ThemeController>();
        Set(controller, "game", manager);
        SetArray(controller, "themes", themes);
        Set(controller, "farLayer", far);
        Set(controller, "nearLayer", near);
        Set(controller, "ground", groundRenderer);
    }

    // Negative sorting orders keep the layers behind particles, which are transparent too.
    private static ParallaxLayer CreateLayer(GameObject parent, GameManager manager, string name, Sprite preview,
        float z, float speedScale, int order, bool opaque)
    {
        var layer = new GameObject(name);
        layer.transform.SetParent(parent.transform, false);
        layer.transform.localPosition = new Vector3(0f, 0f, z);

        SpriteRenderer[] deckA = CreateDeck(layer, "Deck A", order, preview, 1f);
        SpriteRenderer[] deckB = CreateDeck(layer, "Deck B", order + 1, null, 0f);

        ParallaxLayer parallax = layer.AddComponent<ParallaxLayer>();
        Set(parallax, "game", manager);
        var serialized = new SerializedObject(parallax);
        FindProperty(serialized, parallax, "speedScale").floatValue = speedScale;
        FindProperty(serialized, parallax, "tileWidth").floatValue = TileWidth;
        FindProperty(serialized, parallax, "sortingOrder").intValue = order;
        FindProperty(serialized, parallax, "opaque").boolValue = opaque;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        SetArray(parallax, "deckA", deckA);
        SetArray(parallax, "deckB", deckB);
        return parallax;
    }

    private static SpriteRenderer[] CreateDeck(GameObject layer, string name, int order, Sprite sprite, float alpha)
    {
        var deck = new GameObject(name);
        deck.transform.SetParent(layer.transform, false);
        var tiles = new SpriteRenderer[TileCount];
        for (int i = 0; i < TileCount; i++)
        {
            var tile = new GameObject($"Tile {i + 1}");
            tile.transform.SetParent(deck.transform, false);
            tile.transform.localPosition = new Vector3(FirstTileX + i * TileWidth, TileWidth / 2f, 0f);
            SpriteRenderer renderer = tile.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(1f, 1f, 1f, alpha);
            renderer.sortingOrder = order;
            tiles[i] = renderer;
        }

        return tiles;
    }

    // Deletes the course and Asset Store folders and the old prefabs, unless the scene or the new prefabs still
    // use something from them.
    private static void RemoveOldContent()
    {
        var roots = new List<string> { ScenePath };
        roots.AddRange(Array.ConvertAll(AssetDatabase.FindAssets("t:Prefab", new[] { ObstaclesFolder, FoodFolder }),
            AssetDatabase.GUIDToAssetPath));

        var stillUsed = new List<string>();
        foreach (string dependency in AssetDatabase.GetDependencies(roots.ToArray(), true))
        {
            if (dependency == OldObstaclePath || dependency == OldFoodPath
                || Array.Exists(RemovedFolders, folder => dependency.StartsWith(folder + "/", StringComparison.Ordinal)))
            {
                stillUsed.Add(dependency);
            }
        }

        if (stillUsed.Count > 0)
        {
            Debug.LogWarning("Old content was kept because it is still used:\n" + string.Join("\n", stillUsed));
            return;
        }

        AssetDatabase.DeleteAsset(OldObstaclePath);
        AssetDatabase.DeleteAsset(OldFoodPath);
        foreach (string folder in RemovedFolders)
        {
            AssetDatabase.DeleteAsset(folder);
        }

        Debug.Log("Removed the course and Asset Store content: " + string.Join(", ", RemovedFolders));
    }

    // ---- Helpers ---------------------------------------------------------------------------------------

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
        {
            return;
        }

        int slash = folder.LastIndexOf('/');
        string parent = folder.Substring(0, slash);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
    }

    private static void DestroyAll<T>(GameObject gameObject) where T : Component
    {
        foreach (T component in gameObject.GetComponents<T>())
        {
            Object.DestroyImmediate(component);
        }
    }

    private static void Set(Object target, string field, Object value)
    {
        if (value == null)
        {
            throw new InvalidOperationException($"Value for {target.GetType().Name}.{field} on '{target.name}' was not found.");
        }

        var serialized = new SerializedObject(target);
        FindProperty(serialized, target, field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(Object target, string field, IReadOnlyList<Object> values)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = FindProperty(serialized, target, field);
        property.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SerializedProperty FindProperty(SerializedObject serialized, Object target, string field)
        => serialized.FindProperty(field)
            ?? throw new InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");

    // Explicit == null checks: Unity objects override equality, so ?? would miss destroyed objects.
    private static T Require<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        if (component == null)
        {
            throw new InvalidOperationException($"'{gameObject.name}' has no {typeof(T).Name}.");
        }

        return component;
    }

    private static GameObject FindRoot(Scene scene, string name)
        => FindRootOrNull(scene, name)
            ?? throw new InvalidOperationException($"Root object '{name}' was not found in {scene.name}.");

    private static GameObject FindRootOrNull(Scene scene, string name)
        => Array.Find(scene.GetRootGameObjects(), root => root.name == name);

    private static T Load<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            throw new InvalidOperationException($"Asset '{path}' was not found.");
        }

        return asset;
    }

    private readonly struct ThemeDefinition
    {
        public ThemeDefinition(string id, string displayName, Color groundColor)
        {
            Id = id;
            DisplayName = displayName;
            GroundColor = groundColor;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public Color GroundColor { get; }
    }
}
