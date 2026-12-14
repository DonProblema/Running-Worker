// One-off migration of "Prototype 3" to the Phase 1 architecture.
// Run it once from Tools > Running Worker > Apply Phase 1 scene setup, verify the scene and
// then delete this file: it is intentionally not kept in the project.
using System;
using RunningWorker.Gameplay;
using RunningWorker.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal static class Phase1SceneSetup
{
    private const string ScenePath = "Assets/Scenes/Prototype 3.unity";
    private const string ActionsPath = "Assets/Input/RunningWorker.inputactions";
    private const string ObstaclePrefabGuid = "1d2705f4200014f4bab7a7bfe35afcd3";
    private const string FoodPrefabGuid = "e5471b6441c9f19489bfbd0b8406641f";
    private const string JumpClipGuid = "0f7d0b7c3397f4dac91f20e8a77d2d57";
    private const string CrashClipGuid = "4bcde6de2166e41e284ec46d8a01fb90";

    [MenuItem("Tools/Running Worker/Apply Phase 1 scene setup")]
    private static void Apply()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        try
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Migrate(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Phase 1 scene setup applied. Press Play to verify, then delete Assets/Editor/Phase1SceneSetup.cs.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Phase 1 scene setup failed", exception.Message, "OK");
        }
    }

    private static void Migrate(Scene scene)
    {
        InputActionAsset actions = Load<InputActionAsset>(ActionsPath);

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
            }
        }

        // Player: input + presentation split.
        GameObject playerObject = FindRoot(scene, "Player");
        PlayerController player = Require<PlayerController>(playerObject);
        Set(player, "actions", actions);

        PlayerFeedback feedback = GetOrAdd<PlayerFeedback>(playerObject);
        Set(feedback, "animator", playerObject.GetComponent<Animator>());
        Set(feedback, "audioSource", playerObject.GetComponent<AudioSource>());
        Set(feedback, "dirtParticle", FindChild(playerObject, "FX_DirtSplatter").GetComponent<ParticleSystem>());
        Set(feedback, "explosionParticle", FindChild(playerObject, "FX_Explosion_Smoke").GetComponent<ParticleSystem>());
        Set(feedback, "jumpClip", LoadByGuid<AudioClip>(JumpClipGuid));
        Set(feedback, "crashClip", LoadByGuid<AudioClip>(CrashClipGuid));

        // Game manager.
        GameObject managerObject = FindRootOrNull(scene, "GameManager") ?? new GameObject("GameManager");
        SceneManager.MoveGameObjectToScene(managerObject, scene);
        managerObject.transform.SetAsFirstSibling();
        GameManager manager = GetOrAdd<GameManager>(managerObject);
        Set(manager, "actions", actions);
        Set(manager, "player", player);

        // Spawner.
        GameObject spawnerObject = FindRootOrNull(scene, "ObstacleSpawner") ?? FindRoot(scene, "SpawnManager");
        spawnerObject.name = "ObstacleSpawner";
        ObstacleSpawner spawner = Require<ObstacleSpawner>(spawnerObject);
        Set(spawner, "game", manager);
        Set(spawner, "obstaclePrefab", LoadByGuid<GameObject>(ObstaclePrefabGuid));
        Set(spawner, "foodPrefab", LoadByGuid<GameObject>(FoodPrefabGuid));

        // Scrolling scenery.
        foreach (string name in new[] { "Background", "Ground" })
        {
            Set(Require<ScrollLeft>(FindRoot(scene, name)), "game", manager);
        }

        // HUD: buttons are wired in code now, so drop the persistent listeners.
        GameObject canvas = FindRoot(scene, "Canvas");
        Button startButton = FindChild(canvas, "Start Button").GetComponent<Button>();
        Button restartButton = FindChild(canvas, "Restart Button").GetComponent<Button>();
        ClearPersistentListeners(startButton);
        ClearPersistentListeners(restartButton);

        GameHud hud = GetOrAdd<GameHud>(canvas);
        Set(hud, "game", manager);
        Set(hud, "titleText", FindChild(canvas, "Title Text").GetComponent<TextMeshProUGUI>());
        Set(hud, "scoreText", FindChild(canvas, "Score Text").GetComponent<TextMeshProUGUI>());
        Set(hud, "gameOverText", FindChild(canvas, "Game Over Text").GetComponent<TextMeshProUGUI>());
        Set(hud, "startButton", startButton);
        Set(hud, "restartButton", restartButton);

        // UI input: the legacy module does not work with the Input System only backend.
        GameObject eventSystem = FindRoot(scene, "EventSystem");
        StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
        {
            Object.DestroyImmediate(legacyModule, true);
        }

        InputSystemUIInputModule uiModule = GetOrAdd<InputSystemUIInputModule>(eventSystem);
        if (uiModule.actionsAsset == null)
        {
            uiModule.AssignDefaultActions();
        }

        EditorUtility.SetDirty(uiModule);
    }

    private static void ClearPersistentListeners(Button button)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        }

        EditorUtility.SetDirty(button);
    }

    private static void Set(Component target, string field, Object value)
    {
        if (value == null)
        {
            throw new InvalidOperationException($"Value for {target.GetType().Name}.{field} on '{target.name}' was not found.");
        }

        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field)
            ?? throw new InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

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

    private static GameObject FindRootOrNull(Scene scene, string name)
        => Array.Find(scene.GetRootGameObjects(), root => root.name == name);

    private static GameObject FindRoot(Scene scene, string name)
        => FindRootOrNull(scene, name)
            ?? throw new InvalidOperationException($"Root object '{name}' was not found in {scene.name}.");

    private static GameObject FindChild(GameObject parent, string name)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name)
            {
                return child.gameObject;
            }
        }

        throw new InvalidOperationException($"Child '{name}' was not found under '{parent.name}'.");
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

    private static T LoadByGuid<T>(string guid) where T : Object
    {
        string path = AssetDatabase.GUIDToAssetPath(guid);
        if (string.IsNullOrEmpty(path))
        {
            throw new InvalidOperationException($"No asset with GUID {guid}.");
        }

        return Load<T>(path);
    }
}
