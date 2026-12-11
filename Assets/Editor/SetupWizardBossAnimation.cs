using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

[InitializeOnLoad]
public static class SetupWizardBossAnimation
{
    private const string WizardBossDir = "Assets/Character/Game Character/Characters(100x100 split)/Wizard Boss";
    private const string AnimOutDir = "Assets/Animation/WizardBoss";
    private const string ControllerPath = "Assets/Animation/WizardBoss/WizardBoss.controller";
    private const string BossPrefabPath = "Assets/Prefabs/enemyBoss 2.prefab";
    private const int CellSize = 250;
    private const float PixelsPerUnit = 55f;

    static SetupWizardBossAnimation()
    {
        EditorApplication.delayCall += RunIfNeeded;
    }

    private static void RunIfNeeded()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            return;

        Run();
    }

    [MenuItem("Tools/Setup Wizard Boss Animation")]
    public static void Run()
    {
        EnsureFolder(AnimOutDir);

        Sprite[] idleSprites = SliceGridSheet($"{WizardBossDir}/Idle.png", "Idle");
        Sprite[] runSprites = SliceGridSheet($"{WizardBossDir}/Run.png", "Run");
        Sprite[] attack1Sprites = SliceGridSheet($"{WizardBossDir}/Attack1.png", "Attack1");
        Sprite[] attack2Sprites = SliceGridSheet($"{WizardBossDir}/Attack2.png", "Attack2");
        Sprite[] hitSprites = SliceGridSheet($"{WizardBossDir}/Take hit.png", "TakeHit");
        Sprite[] deathSprites = SliceGridSheet($"{WizardBossDir}/Death.png", "Death");

        if (idleSprites.Length == 0 || runSprites.Length == 0 || attack1Sprites.Length == 0 ||
            attack2Sprites.Length == 0 || hitSprites.Length == 0 || deathSprites.Length == 0)
        {
            Debug.LogError("[SetupWizardBossAnimation] Failed to slice one or more Wizard Boss sprite sheets.");
            return;
        }

        AnimationClip idleClip = CreateSpriteClip($"{AnimOutDir}/IdleWizardBoss.anim", idleSprites, 10f, true);
        AnimationClip runClip = CreateSpriteClip($"{AnimOutDir}/RunWizardBoss.anim", runSprites, 10f, true);
        AnimationClip attack1Clip = CreateSpriteClip($"{AnimOutDir}/Attack1WizardBoss.anim", attack1Sprites, 12f, false);
        AnimationClip attack2Clip = CreateSpriteClip($"{AnimOutDir}/Attack2WizardBoss.anim", attack2Sprites, 12f, false);
        AnimationClip hitClip = CreateSpriteClip($"{AnimOutDir}/HitWizardBoss.anim", hitSprites, 10f, false);
        AnimationClip deathClip = CreateSpriteClip($"{AnimOutDir}/DeathWizardBoss.anim", deathSprites, 10f, false);

        AnimatorController controller = BuildController(idleClip, runClip, attack1Clip, attack2Clip, hitClip, deathClip);
        UpdateBossPrefab(idleSprites[0], controller);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[SetupWizardBossAnimation] Successfully configured Wizard Boss on enemyBoss 2.prefab.");
    }

    private static void EnsureFolder(string assetFolderPath)
    {
        string[] parts = assetFolderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private static Sprite[] SliceGridSheet(string assetPath, string prefix)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[SetupWizardBossAnimation] TextureImporter not found: {assetPath}");
            return Array.Empty<Sprite>();
        }

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (tex == null)
        {
            Debug.LogError($"[SetupWizardBossAnimation] Texture2D not found: {assetPath}");
            return Array.Empty<Sprite>();
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsToUnits = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        int width = tex.width;
        int height = tex.height;
        int cols = Mathf.Max(1, width / CellSize);
        int rows = Mathf.Max(1, height / CellSize);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();

        List<SpriteRect> rects = new List<SpriteRect>();
        int index = 0;
        for (int r = rows - 1; r >= 0; r--)
        {
            for (int c = 0; c < cols; c++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}_{index}",
                    spriteID = GUID.Generate(),
                    rect = new Rect(c * CellSize, r * CellSize, CellSize, CellSize),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                });
                index++;
            }
        }

        dataProvider.SetSpriteRects(rects.ToArray());
        dataProvider.Apply();
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

        UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        Sprite[] sprites = all.OfType<Sprite>()
            .OrderBy(s =>
            {
                int underscore = s.name.LastIndexOf('_');
                return underscore >= 0 && int.TryParse(s.name.Substring(underscore + 1), out int n) ? n : 0;
            })
            .ToArray();

        Debug.Log($"[SetupWizardBossAnimation] Sliced {assetPath} into {sprites.Length} sprites ({CellSize}x{CellSize}, PPU={PixelsPerUnit}).");
        return sprites;
    }

    private static AnimationClip CreateSpriteClip(string path, Sprite[] sprites, float fps, bool loop)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.ClearCurves();
        clip.frameRate = fps;

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / fps,
                value = sprites[i]
            };
        }

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController BuildController(
        AnimationClip idleClip,
        AnimationClip runClip,
        AnimationClip attack1Clip,
        AnimationClip attack2Clip,
        AnimationClip hitClip,
        AnimationClip deathClip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        for (int i = controller.parameters.Length - 1; i >= 0; i--)
            controller.RemoveParameter(i);
        for (int i = controller.layers.Length - 1; i >= 0; i--)
            controller.RemoveLayer(i);

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Attack2", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        controller.AddLayer("Base Layer");
        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState idleState = sm.AddState("Idle", new Vector3(260f, 120f, 0f));
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState walkState = sm.AddState("Walk", new Vector3(520f, 60f, 0f));
        walkState.motion = runClip;

        AnimatorState runState = sm.AddState("Run", new Vector3(520f, 180f, 0f));
        runState.motion = runClip;
        runState.speed = 1.4f;

        AnimatorState attack1State = sm.AddState("Attack1", new Vector3(260f, -30f, 0f));
        attack1State.motion = attack1Clip;

        AnimatorState attack2State = sm.AddState("Attack2", new Vector3(500f, -30f, 0f));
        attack2State.motion = attack2Clip;

        AnimatorState hitState = sm.AddState("Hit", new Vector3(260f, 260f, 0f));
        hitState.motion = hitClip;

        AnimatorState dieState = sm.AddState("Death", new Vector3(30f, 260f, 0f));
        dieState.motion = deathClip;

        AddTransition(idleState, walkState, false, 0f, (AnimatorConditionMode.If, 0f, "IsWalking"));
        AddTransition(idleState, runState, false, 0f, (AnimatorConditionMode.If, 0f, "IsRunning"));

        AddTransition(walkState, runState, false, 0f, (AnimatorConditionMode.If, 0f, "IsRunning"));
        AddTransition(walkState, idleState, false, 0f,
            (AnimatorConditionMode.IfNot, 0f, "IsWalking"),
            (AnimatorConditionMode.IfNot, 0f, "IsRunning"));

        AddTransition(runState, walkState, false, 0f, (AnimatorConditionMode.If, 0f, "IsWalking"));
        AddTransition(runState, idleState, false, 0f,
            (AnimatorConditionMode.IfNot, 0f, "IsWalking"),
            (AnimatorConditionMode.IfNot, 0f, "IsRunning"));

        AddAnyStateTrigger(sm, attack1State, "Attack", true);
        AddAnyStateTrigger(sm, attack2State, "Attack2", true);
        AddAnyStateTrigger(sm, hitState, "Hit", true);
        AddAnyStateTrigger(sm, dieState, "Die", false);

        AddExitToMoveOrIdle(attack1State, walkState, runState, idleState);
        AddExitToMoveOrIdle(attack2State, walkState, runState, idleState);
        AddExitToMoveOrIdle(hitState, walkState, runState, idleState);

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddAnyStateTrigger(AnimatorStateMachine sm, AnimatorState target, string param, bool canSelf)
    {
        AnimatorStateTransition t = sm.AddAnyStateTransition(target);
        t.hasExitTime = false;
        t.duration = 0f;
        t.canTransitionToSelf = canSelf;
        t.AddCondition(AnimatorConditionMode.If, 0f, param);
    }

    private static void AddExitToMoveOrIdle(AnimatorState from, AnimatorState walkState, AnimatorState runState, AnimatorState idleState)
    {
        AddTransition(from, walkState, true, 1f, (AnimatorConditionMode.If, 0f, "IsWalking"));
        AddTransition(from, runState, true, 1f, (AnimatorConditionMode.If, 0f, "IsRunning"));
        AddTransition(from, idleState, true, 1f);
    }

    private static void AddTransition(
        AnimatorState from,
        AnimatorState to,
        bool hasExitTime,
        float exitTime,
        params (AnimatorConditionMode mode, float threshold, string param)[] conditions)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = hasExitTime;
        t.exitTime = exitTime;
        t.hasFixedDuration = true;
        t.duration = 0f;
        foreach (var c in conditions)
            t.AddCondition(c.mode, c.threshold, c.param);
    }

    private static void UpdateBossPrefab(Sprite defaultSprite, AnimatorController controller)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(BossPrefabPath);
        if (root == null)
        {
            Debug.LogError($"[SetupWizardBossAnimation] Failed to load prefab: {BossPrefabPath}");
            return;
        }

        try
        {
            SpriteRenderer sr = root.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = defaultSprite;
                sr.color = Color.white;
            }

            Animator anim = root.GetComponent<Animator>();
            if (anim == null)
                anim = root.AddComponent<Animator>();

            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.updateMode = AnimatorUpdateMode.Normal;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            EnemyHealth health = root.GetComponent<EnemyHealth>();
            if (health != null && health.deathDestroyDelay < 0.75f)
            {
                health.deathDestroyDelay = 0.75f;
            }

            PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
