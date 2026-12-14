// One-off migration for Phase 5a: the Kenney runner with its animations, skins, particles and sounds.
// Run it once from Tools > Running Worker > Apply Phase 5a character setup, verify the scene and
// then delete this file: it is intentionally not kept in the project.
using System;
using System.Collections.Generic;
using RunningWorker.Gameplay;
using RunningWorker.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal static class Phase5aSceneSetup
{
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string KenneyPath = "Assets/ThirdParty/Kenney/";
    private const string ModelPath = KenneyPath + "Characters/character-medium.fbx";
    private const string AnimationsPath = KenneyPath + "Characters/Animations/";
    private const string KenneySkinsPath = KenneyPath + "Characters/Skins/";
    private const string ParticlesPath = KenneyPath + "Particles/";
    private const string AudioPath = KenneyPath + "Audio/";
    private const string CharacterFolder = "Assets/Characters";
    private const string ControllerPath = CharacterFolder + "/Runner.controller";
    private const string MaterialPath = CharacterFolder + "/Runner.mat";
    private const string SkinsFolder = "Assets/Skins";
    private const string GeneratedSkinsPath = SkinsFolder + "/Textures/";
    private const string EffectsFolder = "Assets/Effects";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    private const string ModelName = "Model";
    private const string CharacterName = "Character";

    // The old collider is 3.13 units high: the new model is scaled to about fill it.
    private const float TargetHeight = 3.2f;

    // The Kenney model faces +Z; the Player root is turned 90 degrees, so the runner faces +X.
    private const float ModelYaw = 0f;

    private static readonly Color DirtColorA = new Color(0.42f, 0.31f, 0.2f);
    private static readonly Color DirtColorB = new Color(0.62f, 0.48f, 0.32f);
    private static readonly Color SmokeColorA = new Color(0.35f, 0.35f, 0.35f, 0.85f);
    private static readonly Color SmokeColorB = new Color(0.7f, 0.7f, 0.7f, 0.85f);
    private static readonly Color StarColorA = new Color(1f, 0.84f, 0.29f);
    private static readonly Color StarColorB = new Color(1f, 0.97f, 0.7f);

    // Display order of the picker; the first skin is the default and must be free.
    private static readonly SkinDefinition[] Skins =
    {
        new SkinDefinition("worker", "Worker", GeneratedSkinsPath + "worker.png", 0, ""),
        new SkinDefinition("skater", "Skater", KenneySkinsPath + "skater-feminine.png", 1000, ""),
        new SkinDefinition("adventurer", "Adventurer", KenneySkinsPath + "adventurer.png", 2500, ""),
        new SkinDefinition("street", "Street", KenneySkinsPath + "criminal-masculine.png", 4000, ""),
        new SkinDefinition("cyborg", "Cyborg", KenneySkinsPath + "cyborg-feminine.png", 6000, ""),
        new SkinDefinition("neon-runner", "Neon Runner", GeneratedSkinsPath + "neon-runner.png", 9000, "skin-neon-runner"),
    };

    [MenuItem("Tools/Running Worker/Apply Phase 5a character setup")]
    private static void Apply()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        try
        {
            Avatar avatar = ImportModel();
            AnimatorController controller = CreateAnimator(avatar);
            Material material = CreateRunnerMaterial();
            SkinCatalog catalog = CreateSkins();
            MakeFontStatic();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Migrate(scene, avatar, controller, material, catalog);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Phase 5a setup applied. Press Play to verify, then delete Assets/Editor.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Phase 5a setup failed", exception.Message, "OK");
        }
    }

    // ---- Assets ----------------------------------------------------------------------------------------

    // The Kenney files are in centimeters with a 100x scale on their single "Root" node, and every clip
    // animates that node. By default Unity folds a single root node into the model's own transform, where
    // the clips then override the scale and rotation; keeping the hierarchy and skipping unit conversion
    // leaves "Root" as a child with the same values in the model and the clips. The size is set on the parent.
    private static Avatar ImportModel()
    {
        ModelImporter model = GetModelImporter(ModelPath);
        model.useFileScale = false;
        model.preserveHierarchy = true;
        model.animationType = ModelImporterAnimationType.Generic;
        model.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        model.importAnimation = false;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.SaveAndReimport();
        return LoadSubAsset<Avatar>(ModelPath, null);
    }

    // Each Kenney animation file holds a "Targeting Pose" and the clip itself, on the model's skeleton.
    private static AnimationClip ImportClip(string file, string clipName, bool loop, Avatar avatar)
    {
        string path = AnimationsPath + file;
        ModelImporter importer = GetModelImporter(path);
        importer.useFileScale = false;
        importer.preserveHierarchy = true;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = avatar;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;

        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        ModelImporterClipAnimation clip = Array.Find(clips, candidate => !candidate.name.Contains("Targeting"));
        if (clip == null)
        {
            string names = string.Join(", ", Array.ConvertAll(clips, candidate => candidate.name));
            throw new InvalidOperationException($"'{path}' has no animation besides the targeting pose ({names}).");
        }

        clip.name = clipName;
        clip.loopTime = loop;
        clip.loopPose = loop;
        importer.clipAnimations = new[] { clip };
        importer.SaveAndReimport();
        return LoadSubAsset<AnimationClip>(path, clipName);
    }

    private static AnimatorController CreateAnimator(Avatar avatar)
    {
        AnimationClip idleClip = ImportClip("idle.fbx", "Idle", loop: true, avatar);
        AnimationClip runClip = ImportClip("run.fbx", "Run", loop: true, avatar);
        AnimationClip jumpClip = ImportClip("jump.fbx", "Jump", loop: false, avatar);
        AnimationClip deathClip = ImportClip("death.fbx", "Death", loop: false, avatar);

        EnsureFolder(CharacterFolder);
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Running_b", AnimatorControllerParameterType.Bool);
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = "Grounded_b",
            type = AnimatorControllerParameterType.Bool,
            defaultBool = true,
        });
        controller.AddParameter("Jump_trig", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Death_b", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = AddState(machine, "Idle", idleClip);
        AnimatorState run = AddState(machine, "Run", runClip);
        AnimatorState jump = AddState(machine, "Jump", jumpClip);
        AnimatorState death = AddState(machine, "Death", deathClip);
        machine.defaultState = idle;

        AddTransition(idle.AddTransition(run), 0.15f, "Running_b");
        AddTransition(run.AddTransition(jump), 0.05f, "Jump_trig");
        AddTransition(jump.AddTransition(run), 0.1f, "Grounded_b");

        AnimatorStateTransition toDeath = machine.AddAnyStateTransition(death);
        toDeath.canTransitionToSelf = false;
        AddTransition(toDeath, 0.05f, "Death_b");

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static AnimatorState AddState(AnimatorStateMachine machine, string name, Motion motion)
    {
        AnimatorState state = machine.AddState(name);
        state.motion = motion;
        return state;
    }

    private static void AddTransition(AnimatorStateTransition transition, float duration, string condition)
    {
        transition.hasExitTime = false;
        transition.duration = duration;
        transition.AddCondition(AnimatorConditionMode.If, 0f, condition);
    }

    private static Material CreateRunnerMaterial()
    {
        var material = new Material(FindShader("Standard"))
        {
            mainTexture = Load<Texture2D>(Skins[0].TexturePath),
        };
        material.SetFloat("_Glossiness", 0.1f);
        return CreateAsset(material, MaterialPath);
    }

    private static SkinCatalog CreateSkins()
    {
        var skins = new Object[Skins.Length];
        for (int i = 0; i < Skins.Length; i++)
        {
            SkinDefinition definition = Skins[i];
            CharacterSkin skin = CreateAsset(ScriptableObject.CreateInstance<CharacterSkin>(),
                $"{SkinsFolder}/{definition.Id}.asset");
            var serialized = new SerializedObject(skin);
            FindProperty(serialized, skin, "id").stringValue = definition.Id;
            FindProperty(serialized, skin, "displayName").stringValue = definition.DisplayName;
            FindProperty(serialized, skin, "texture").objectReferenceValue = Load<Texture2D>(definition.TexturePath);
            FindProperty(serialized, skin, "requiredBestScore").intValue = definition.RequiredBestScore;
            FindProperty(serialized, skin, "storeSku").stringValue = definition.StoreSku;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            skins[i] = skin;
        }

        SkinCatalog catalog = CreateAsset(ScriptableObject.CreateInstance<SkinCatalog>(), $"{SkinsFolder}/SkinCatalog.asset");
        SetArray(catalog, "skins", skins);
        return catalog;
    }

    // A dynamic atlas rewrites the font asset whenever new characters are drawn, which leaves a modified
    // file after every play session. The game only shows ASCII text, so the atlas is filled once and frozen.
    private static void MakeFontStatic()
    {
        TMP_FontAsset font = Load<TMP_FontAsset>(FontPath);
        if (font.atlasPopulationMode == AtlasPopulationMode.Static)
        {
            return;
        }

        var ascii = new char[126 - 32 + 1];
        for (int i = 0; i < ascii.Length; i++)
        {
            ascii[i] = (char)(32 + i);
        }

        if (!font.TryAddCharacters(new string(ascii), out string missing))
        {
            Debug.LogWarning($"The font is missing these characters: {missing}");
        }

        font.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(font);
    }

    // ---- Scene -----------------------------------------------------------------------------------------

    private static void Migrate(Scene scene, Avatar avatar, AnimatorController controller, Material material,
        SkinCatalog catalog)
    {
        GameObject player = FindRoot(scene, "Player");
        if (FindChildOrNull(player, ModelName) != null)
        {
            throw new InvalidOperationException("The Phase 5a setup was already applied to this scene.");
        }

        GameManager manager = Require<GameManager>(FindRoot(scene, "GameManager"));
        PlayerSkin skin = RebuildPlayer(player, avatar, controller, material);
        SetupPicker(FindRoot(scene, "Canvas"), manager, catalog, skin);
    }

    // The Player keeps its GameObject, physics and scripts, so every reference to it stays valid;
    // only the course model and its effects are replaced.
    private static PlayerSkin RebuildPlayer(GameObject player, Avatar avatar, AnimatorController controller,
        Material material)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(player))
        {
            PrefabUtility.UnpackPrefabInstance(player, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        for (int i = player.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(player.transform.GetChild(i).gameObject);
        }

        DestroyAll<Animator>(player);
        DestroyAll<Renderer>(player);
        DestroyAll<MeshFilter>(player);

        // The clips animate the bones' scale, so the size is set on a parent the animator never touches,
        // and measured in an animated pose rather than the import pose.
        var model = new GameObject(ModelName);
        model.transform.SetParent(player.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, ModelYaw, 0f);
        model.transform.localScale = Vector3.one;

        var character = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(ModelPath));
        character.name = CharacterName;
        character.transform.SetParent(model.transform, false);
        character.transform.localPosition = Vector3.zero;
        character.transform.localRotation = Quaternion.identity;
        character.transform.localScale = Vector3.one;

        Animator animator = GetOrAdd<Animator>(character);
        animator.runtimeAnimatorController = controller;
        animator.avatar = avatar;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        SkinnedMeshRenderer[] renderers = character.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (renderers.Length == 0)
        {
            throw new InvalidOperationException($"'{ModelPath}' has no skinned mesh.");
        }

        foreach (SkinnedMeshRenderer target in renderers)
        {
            var materials = new Material[target.sharedMaterials.Length];
            Array.Fill(materials, material);
            target.sharedMaterials = materials;
        }

        AnimationClip idle = LoadSubAsset<AnimationClip>(AnimationsPath + "idle.fbx", "Idle");
        idle.SampleAnimation(character, 0f);
        ScaleToHeight(model, character);

        PlayerSkin skin = GetOrAdd<PlayerSkin>(player);
        SetArray(skin, "renderers", renderers);

        PlayerFeedback feedback = Require<PlayerFeedback>(player);
        Set(feedback, "animator", animator);
        Set(feedback, "dirtParticle", CreateDirt(player.transform));
        Set(feedback, "explosionParticle", CreateSmoke(player.transform));
        Set(feedback, "hitParticle", CreateStars(player.transform));
        SetArray(feedback, "jumpClips", LoadAll<AudioClip>(
            AudioPath + "phaseJump1.ogg", AudioPath + "phaseJump2.ogg", AudioPath + "phaseJump3.ogg"));
        SetArray(feedback, "crashClips", LoadAll<AudioClip>(
            AudioPath + "impactPlank_medium_000.ogg", AudioPath + "impactPlank_medium_001.ogg",
            AudioPath + "impactPlank_medium_002.ogg"));
        SetArray(feedback, "deathClips", LoadAll<AudioClip>(
            AudioPath + "impactPunch_heavy_000.ogg", AudioPath + "impactPunch_heavy_001.ogg",
            AudioPath + "impactPunch_heavy_002.ogg"));

        return skin;
    }

    // In Kenney's rest pose the head bone sits at 2.698 of the model's 3.765 units.
    private const float HeadBoneRatio = 2.698f / 3.765f;

    // Measured from the head bone after sampling a clip: bone transforms are exactly what the animator
    // will produce, while mesh bounds and baked meshes outside play mode depend on import scale settings.
    private static void ScaleToHeight(GameObject model, GameObject character)
    {
        Transform head = FindChild(character, "Head").transform;
        float headHeight = head.position.y - character.transform.position.y;
        if (headHeight <= 0.0001f)
        {
            throw new InvalidOperationException($"Could not measure the runner model (head at {headHeight}).");
        }

        float scale = TargetHeight * HeadBoneRatio / headHeight;
        model.transform.localScale = Vector3.one * scale;
        Debug.Log($"Runner head bone measured at {headHeight:F4} units when animated; model scaled by {scale:F4}.");
    }

    // Kicked up behind the feet while running; the Player faces +X, so behind is the root's -Z.
    private static ParticleSystem CreateDirt(Transform player)
    {
        ParticleSystem dirt = CreateParticles("Dirt", player, new Vector3(0f, 0.1f, -0.5f),
            Quaternion.Euler(-30f, 180f, 0f), "Dirt", "dirt_01.png");
        ParticleSystem.MainModule main = dirt.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        main.startColor = new ParticleSystem.MinMaxGradient(DirtColorA, DirtColorB);
        main.gravityModifier = 1.2f;

        ParticleSystem.EmissionModule emission = dirt.emission;
        emission.rateOverTime = 25f;

        ParticleSystem.ShapeModule shape = dirt.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;
        shape.radius = 0.2f;
        return dirt;
    }

    // The final crash.
    private static ParticleSystem CreateSmoke(Transform player)
    {
        ParticleSystem smoke = CreateParticles("Crash Smoke", player, new Vector3(0f, 1.2f, 0.4f),
            Quaternion.identity, "Smoke", "smoke_01.png");
        ParticleSystem.MainModule main = smoke.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(1f, 2.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(SmokeColorA, SmokeColorB);
        main.gravityModifier = -0.1f;
        Burst(smoke, 20);

        ParticleSystem.ShapeModule shape = smoke.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.5f;
        return smoke;
    }

    // A lost life: stars around the head.
    private static ParticleSystem CreateStars(Transform player)
    {
        ParticleSystem stars = CreateParticles("Hit Stars", player, new Vector3(0f, 2.6f, 0f),
            Quaternion.identity, "Star", "star_01.png");
        ParticleSystem.MainModule main = stars.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        main.startColor = new ParticleSystem.MinMaxGradient(StarColorA, StarColorB);
        main.gravityModifier = 0.8f;
        Burst(stars, 10);

        ParticleSystem.ShapeModule shape = stars.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;
        return stars;
    }

    private static ParticleSystem CreateParticles(string name, Transform parent, Vector3 position, Quaternion rotation,
        string materialName, string texture)
    {
        var gameObject = new GameObject(name);
        gameObject.transform.SetParent(parent, false);
        gameObject.transform.localPosition = position;
        gameObject.transform.localRotation = rotation;

        ParticleSystem particles = gameObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
        main.maxParticles = 100;

        // Fade out instead of popping.
        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        fade.color = new ParticleSystem.MinMaxGradient(gradient);

        var renderer = gameObject.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = CreateParticleMaterial(materialName, texture);
        return particles;
    }

    private static void Burst(ParticleSystem particles, short count)
    {
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
    }

    private static Material CreateParticleMaterial(string name, string texture)
    {
        string path = $"{EffectsFolder}/{name}.mat";
        var material = new Material(FindShader("Legacy Shaders/Particles/Alpha Blended"))
        {
            mainTexture = Load<Texture2D>(ParticlesPath + texture),
        };
        return CreateAsset(material, path);
    }

    // The picker lives at the bottom of the menu; the runner in the scene is the preview.
    private static void SetupPicker(GameObject canvas, GameManager manager, SkinCatalog catalog, PlayerSkin skin)
    {
        GameObject menuPanel = FindChild(canvas, "Menu Panel");
        TextMeshProUGUI textTemplate = Require<TextMeshProUGUI>(FindChild(menuPanel, "Menu Best Text"));
        Button buttonTemplate = Require<Button>(FindChild(menuPanel, "Start Button"));
        var bottom = new Vector2(0.5f, 0f);

        TextMeshProUGUI nameText = CloneText(textTemplate, menuPanel, "Skin Name Text", "Worker", 30f,
            bottom, new Vector2(0f, 112f), new Vector2(260f, 44f));
        TextMeshProUGUI lockText = CloneText(textTemplate, menuPanel, "Skin Lock Text", "Reach 0 points to unlock", 20f,
            bottom, new Vector2(0f, 76f), new Vector2(600f, 30f));
        lockText.color = new Color(1f, 0.84f, 0.29f);
        lockText.gameObject.SetActive(false);
        Button previous = CloneButton(buttonTemplate, menuPanel, "Previous Skin Button", "<",
            bottom, new Vector2(-170f, 106f), new Vector2(56f, 56f));
        Button next = CloneButton(buttonTemplate, menuPanel, "Next Skin Button", ">",
            bottom, new Vector2(170f, 106f), new Vector2(56f, 56f));

        // On the canvas, which is never hidden: the saved skin must be applied even when a restart skips the menu.
        SkinPicker picker = GetOrAdd<SkinPicker>(canvas);
        Set(picker, "game", manager);
        Set(picker, "catalog", catalog);
        Set(picker, "player", skin);
        Set(picker, "previousButton", previous);
        Set(picker, "nextButton", next);
        Set(picker, "nameText", nameText);
        Set(picker, "lockText", lockText);
    }

    // ---- Helpers ---------------------------------------------------------------------------------------

    private static TextMeshProUGUI CloneText(TextMeshProUGUI template, GameObject parent, string name, string text,
        float fontSize, Vector2 anchor, Vector2 position, Vector2 size)
    {
        TextMeshProUGUI clone = Object.Instantiate(template, parent.transform);
        clone.name = name;
        clone.gameObject.SetActive(true);
        Place(clone.gameObject, anchor, position, size);
        clone.text = text;
        clone.fontSize = fontSize;
        clone.alignment = TextAlignmentOptions.Center;
        clone.textWrappingMode = TextWrappingModes.NoWrap;
        clone.raycastTarget = false;
        EditorUtility.SetDirty(clone);
        return clone;
    }

    private static Button CloneButton(Button template, GameObject parent, string name, string label,
        Vector2 anchor, Vector2 position, Vector2 size)
    {
        Button clone = Object.Instantiate(template, parent.transform);
        clone.name = name;
        clone.gameObject.SetActive(true);
        Place(clone.gameObject, anchor, position, size);
        TextMeshProUGUI text = clone.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null)
        {
            text.text = label;
            EditorUtility.SetDirty(text);
        }

        return clone;
    }

    private static void Place(GameObject element, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)element.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static ModelImporter GetModelImporter(string path)
        => AssetImporter.GetAtPath(path) as ModelImporter
            ?? throw new InvalidOperationException($"'{path}' was not found or is not a model.");

    private static Shader FindShader(string name)
    {
        Shader shader = Shader.Find(name);
        if (shader == null)
        {
            throw new InvalidOperationException($"Shader '{name}' was not found.");
        }

        return shader;
    }

    // Replaces an asset left by an earlier, failed run, so the setup can be retried.
    private static T CreateAsset<T>(T asset, string path) where T : Object
    {
        EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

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
            if (child != parent.transform && child.name == name)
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

    // Sub-assets of a model, such as its avatar or clips; the editor's "__preview__" clips are skipped.
    private static T LoadSubAsset<T>(string path, string name) where T : Object
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is T match && !asset.name.StartsWith("__preview__", StringComparison.Ordinal)
                && (name == null || asset.name == name))
            {
                return match;
            }
        }

        throw new InvalidOperationException($"'{path}' has no {typeof(T).Name}{(name == null ? "" : $" named '{name}'")}.");
    }

    private readonly struct SkinDefinition
    {
        public SkinDefinition(string id, string displayName, string texturePath, int requiredBestScore, string storeSku)
        {
            Id = id;
            DisplayName = displayName;
            TexturePath = texturePath;
            RequiredBestScore = requiredBestScore;
            StoreSku = storeSku;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string TexturePath { get; }

        public int RequiredBestScore { get; }

        public string StoreSku { get; }
    }
}
