using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EnemyModelSetup
{
    private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
    private const string RunModelPath = "Assets/Model/Drunk Run Forward.fbx";
    private const string AttackModelPath = "Assets/Model/Mutant Punch.fbx";
    private const string BossRunModelPath = "Assets/Model/Run Forward.fbx";
    private const string BossAttackModelPath = "Assets/Model/Cross Punch.fbx";

    static EnemyModelSetup()
    {
        EditorApplication.delayCall += EnsureEnemyModelsConfigured;
    }

    [MenuItem("Ying/Setup Enemy Models and Animations")]
    public static void EnsureEnemyModelsConfigured()
    {
        ConfigureClipLooping(RunModelPath, true);
        ConfigureClipLooping(AttackModelPath, false);
        ConfigureClipLooping(BossRunModelPath, true);
        ConfigureClipLooping(BossAttackModelPath, false);

        GameObject runModel = AssetDatabase.LoadAssetAtPath<GameObject>(RunModelPath);
        GameObject attackModel = AssetDatabase.LoadAssetAtPath<GameObject>(AttackModelPath);
        AnimationClip runClip = FindAnimationClip(RunModelPath);
        AnimationClip attackClip = FindAnimationClip(AttackModelPath);
        GameObject bossRunModel = AssetDatabase.LoadAssetAtPath<GameObject>(BossRunModelPath);
        GameObject bossAttackModel = AssetDatabase.LoadAssetAtPath<GameObject>(BossAttackModelPath);
        AnimationClip bossRunClip = FindAnimationClip(BossRunModelPath);
        AnimationClip bossAttackClip = FindAnimationClip(BossAttackModelPath);

        if (runModel == null || attackModel == null || runClip == null || attackClip == null ||
            bossRunModel == null || bossAttackModel == null || bossRunClip == null || bossAttackClip == null)
        {
            Debug.LogError("Enemy model setup could not find the regular and boss FBX models and their animation clips. Check Assets/Model and make sure Import Animation is enabled.");
            return;
        }

        Scene scene = SceneManager.GetSceneByPath(GameplayScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);

        GameObject enemy = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Enemy");
        if (enemy == null)
        {
            Debug.LogError("Enemy model setup could not find the inactive Enemy template in Gameplay.unity.");
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
            return;
        }

        EnemyModelAnimator visual = enemy.GetComponent<EnemyModelAnimator>();
        if (visual == null)
            visual = enemy.AddComponent<EnemyModelAnimator>();

        if (visual.runningModel == runModel && visual.runningClip == runClip &&
            visual.attackingModel == attackModel && visual.attackingClip == attackClip &&
            visual.bossRunningModel == bossRunModel && visual.bossRunningClip == bossRunClip &&
            visual.bossAttackingModel == bossAttackModel && visual.bossAttackingClip == bossAttackClip)
        {
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
            return;
        }

        visual.runningModel = runModel;
        visual.runningClip = runClip;
        visual.attackingModel = attackModel;
        visual.attackingClip = attackClip;
        visual.bossRunningModel = bossRunModel;
        visual.bossRunningClip = bossRunClip;
        visual.bossAttackingModel = bossAttackModel;
        visual.bossAttackingClip = bossAttackClip;
        EditorUtility.SetDirty(visual);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);

        Debug.Log($"Enemy models configured: Run='{runModel.name}', Attack='{attackModel.name}', Boss Run='{bossRunModel.name}', Boss Attack='{bossAttackModel.name}'.");
    }

    static AnimationClip FindAnimationClip(string assetPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<AnimationClip>()
            .Where(clip => clip != null && clip.length > 0f)
            .OrderBy(clip => clip.name.StartsWith("__preview__") ? 1 : 0)
            .FirstOrDefault();
    }

    static void ConfigureClipLooping(string assetPath, bool loop)
    {
        ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
        if (importer == null)
            return;

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        bool needsReimport = clips == null || clips.Length == 0;
        if (needsReimport)
            clips = importer.defaultClipAnimations;

        foreach (ModelImporterClipAnimation clip in clips)
        {
            if (clip.loopTime != loop || clip.loopPose != loop)
                needsReimport = true;
            clip.loopTime = loop;
            clip.loopPose = loop;
        }

        if (!needsReimport)
            return;

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }
}
