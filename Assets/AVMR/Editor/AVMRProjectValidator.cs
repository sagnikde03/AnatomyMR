using System;
using System.Collections.Generic;
using System.IO;
using AVMR.AnatomyViewer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor and headless CI validation utility that verifies scene wiring, layer prefabs,
/// narration assets, build settings, and missing script references.
/// </summary>
public static class AVMRProjectValidator
{
    const string MainScenePath = "Assets/Scenes/AVMRAnatomyViewer.unity";
    const string NarrationFolder = "Assets/AVMR/Resources/Narration";
    const string SkeletonFbxPath = "Assets/AVMR/Prefabs/sm_human_skeleton.fbx";

    static readonly string[] ExpectedPrefabs =
    {
        "Assets/AVMR/Prefabs/Skin Layer.prefab",
        "Assets/AVMR/Prefabs/Skeleton Layer.prefab",
        "Assets/AVMR/Prefabs/Muscle Layer.prefab",
        "Assets/AVMR/Prefabs/Anatomy Layer.prefab",
        "Assets/AVMR/Prefabs/Heart Organ.prefab"
    };

    static readonly string[] ExpectedNarrationClips =
    {
        "skin_layer", "skeleton_layer", "muscle_layer", "anatomy_layer", "heart_organ",
        "bone_cranium", "bone_mandible", "bone_clavicle", "bone_scapula", "bone_rib_cage",
        "bone_spine", "bone_pelvis", "bone_humerus", "bone_radius", "bone_ulna",
        "bone_carpals", "bone_femur", "bone_patella", "bone_tibia", "bone_fibula",
        "bone_tarsals", "bone_metatarsals", "bone_phalanges"
    };

    [MenuItem("Tools/AVMR/Validate Project")]
    public static void ValidateMenu()
    {
        var errors = RunValidation();
        if (errors.Count == 0)
        {
            Debug.Log("AVMR Project Validation PASSED: all scenes, prefabs, scripts, and assets are valid.");
            return;
        }

        foreach (var error in errors)
            Debug.LogError($"AVMR Validation Error: {error}");

        Debug.LogError($"AVMR Project Validation FAILED with {errors.Count} error(s).");
    }

    /// <summary>
    /// Entry point for Unity batchmode CI verification:
    /// Unity -batchmode -quit -projectPath . -executeMethod AVMRProjectValidator.ValidateFromCLI
    /// </summary>
    public static void ValidateFromCLI()
    {
        var errors = RunValidation();
        if (errors.Count == 0)
        {
            Debug.Log("AVMR Project Validation PASSED.");
            EditorApplication.Exit(0);
            return;
        }

        foreach (var error in errors)
            Debug.LogError($"AVMR Validation Error: {error}");

        EditorApplication.Exit(1);
    }

    public static List<string> RunValidation()
    {
        var errors = new List<string>();

        ValidateBuildSettings(errors);
        ValidatePrefabs(errors);
        ValidateNarrationClips(errors);
        ValidateSkeletonAsset(errors);
        ValidateMainScene(errors);

        return errors;
    }

    static void ValidateBuildSettings(List<string> errors)
    {
        if (EditorBuildSettings.scenes.Length == 0)
        {
            errors.Add("EditorBuildSettings contains no scenes.");
            return;
        }

        var first = EditorBuildSettings.scenes[0];
        if (!first.enabled || first.path != MainScenePath)
            errors.Add($"Expected enabled build scene[0] to be '{MainScenePath}', found '{first.path}' (enabled={first.enabled}).");
    }

    static void ValidatePrefabs(List<string> errors)
    {
        foreach (var path in ExpectedPrefabs)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                errors.Add($"Missing required layer prefab: '{path}'.");
                continue;
            }

            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab) > 0)
                errors.Add($"Prefab '{path}' has missing MonoBehaviour script references.");
        }
    }

    static void ValidateNarrationClips(List<string> errors)
    {
        foreach (var clipName in ExpectedNarrationClips)
        {
            var path = $"{NarrationFolder}/{clipName}.aiff";
            if (!File.Exists(path) || AssetDatabase.LoadAssetAtPath<AudioClip>(path) == null)
                errors.Add($"Missing or invalid narration AudioClip: '{path}'.");
        }
    }

    static void ValidateSkeletonAsset(List<string> errors)
    {
        var skeleton = AssetDatabase.LoadAssetAtPath<GameObject>(SkeletonFbxPath);
        if (skeleton == null)
        {
            errors.Add($"Missing skeleton FBX asset: '{SkeletonFbxPath}'.");
            return;
        }

        var hasPelvisRoot = false;
        foreach (var t in skeleton.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "SK_Pelvis")
            {
                hasPelvisRoot = true;
                break;
            }
        }

        if (!hasPelvisRoot)
            errors.Add($"Skeleton asset '{SkeletonFbxPath}' is missing expected root node 'SK_Pelvis'.");
    }

    static void ValidateMainScene(List<string> errors)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) == null)
        {
            errors.Add($"Main scene not found at '{MainScenePath}'.");
            return;
        }

        var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                var missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                if (missing > 0)
                    errors.Add($"GameObject '{transform.name}' in '{MainScenePath}' has {missing} missing script(s).");
            }
        }

        var experience = UnityEngine.Object.FindFirstObjectByType<AnatomyViewerExperience>();
        if (experience == null)
        {
            errors.Add($"Scene '{MainScenePath}' is missing AnatomyViewerExperience.");
        }
        else if (experience.LayerCount != ExpectedPrefabs.Length)
        {
            errors.Add($"Expected {ExpectedPrefabs.Length} layers on AnatomyViewerExperience, found {experience.LayerCount}.");
        }
        else
        {
            var so = new SerializedObject(experience);
            CheckRef(so, "anchorRig", errors);
            CheckRef(so, "infoPanel", errors);
            CheckRef(so, "lightingRig", errors);
            CheckRef(so, "tableSurfaceBinder", errors);
            CheckRef(so, "innerLayerButton", errors);
            CheckRef(so, "outerLayerButton", errors);
        }

        var panel = UnityEngine.Object.FindFirstObjectByType<AnatomyInfoPanelController>();
        if (panel == null)
        {
            errors.Add($"Scene '{MainScenePath}' is missing AnatomyInfoPanelController.");
        }
        else if (panel.NarrationCount != ExpectedNarrationClips.Length)
        {
            errors.Add($"Expected {ExpectedNarrationClips.Length} narration entries on AnatomyInfoPanelController, found {panel.NarrationCount}.");
        }

        if (UnityEngine.Object.FindFirstObjectByType<DeskAnchorRig>() == null)
            errors.Add($"Scene '{MainScenePath}' is missing DeskAnchorRig.");
        if (UnityEngine.Object.FindFirstObjectByType<AnatomyLightingRig>() == null)
            errors.Add($"Scene '{MainScenePath}' is missing AnatomyLightingRig.");
        if (UnityEngine.Object.FindFirstObjectByType<TableSurfaceBinder>() == null)
            errors.Add($"Scene '{MainScenePath}' is missing TableSurfaceBinder.");
        if (UnityEngine.Object.FindFirstObjectByType<MRFeatureBootstrap>() == null)
            errors.Add($"Scene '{MainScenePath}' is missing MRFeatureBootstrap.");
        if (UnityEngine.Object.FindFirstObjectByType<TableOnlySurfaceVisualizer>() == null)
            errors.Add($"Scene '{MainScenePath}' is missing TableOnlySurfaceVisualizer.");
    }

    static void CheckRef(SerializedObject so, string fieldName, List<string> errors)
    {
        var prop = so.FindProperty(fieldName);
        if (prop == null || prop.objectReferenceValue == null)
            errors.Add($"{so.targetObject.GetType().Name}.{fieldName} is unassigned in '{MainScenePath}'.");
    }
}
