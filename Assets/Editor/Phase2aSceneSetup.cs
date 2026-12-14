// One-off migration of "Prototype 3" for the Phase 2a core loop.
// Run it once from Tools > Running Worker > Apply Phase 2a scene setup, verify the scene and
// then delete this file: it is intentionally not kept in the project.
using System;
using RunningWorker.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class Phase2aSceneSetup
{
    private const string ScenePath = "Assets/Scenes/Prototype 3.unity";
    private const string PausedTextName = "Paused Text";

    [MenuItem("Tools/Running Worker/Apply Phase 2a scene setup")]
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
            Debug.Log("Phase 2a scene setup applied. Press Play to verify, then delete Assets/Editor/Phase2aSceneSetup.cs.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Phase 2a scene setup failed", exception.Message, "OK");
        }
    }

    private static void Migrate(Scene scene)
    {
        GameObject canvas = FindRoot(scene, "Canvas");
        GameHud hud = canvas.GetComponent<GameHud>();
        if (hud == null)
        {
            throw new InvalidOperationException("Canvas has no GameHud. Was the Phase 1 setup applied?");
        }

        // A paused label styled like the game over one, in the same place: they are never shown together.
        GameObject paused = FindChildOrNull(canvas, PausedTextName);
        if (paused == null)
        {
            GameObject gameOver = FindChildOrNull(canvas, "Game Over Text")
                ?? throw new InvalidOperationException("'Game Over Text' was not found under the Canvas.");
            paused = Object.Instantiate(gameOver, gameOver.transform.parent);
            paused.name = PausedTextName;
            paused.transform.SetSiblingIndex(gameOver.transform.GetSiblingIndex() + 1);
        }

        TextMeshProUGUI pausedLabel = paused.GetComponent<TextMeshProUGUI>();
        pausedLabel.text = "Paused\n<size=50%>Esc / P / Start to resume</size>";
        paused.SetActive(false);
        EditorUtility.SetDirty(pausedLabel);

        var serialized = new SerializedObject(hud);
        serialized.FindProperty("pausedText").objectReferenceValue = pausedLabel;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject FindRoot(Scene scene, string name)
        => Array.Find(scene.GetRootGameObjects(), root => root.name == name)
            ?? throw new InvalidOperationException($"Root object '{name}' was not found in {scene.name}.");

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
}
