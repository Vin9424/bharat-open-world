#if UNITY_EDITOR
using System.IO;
using BharatOpenWorld.Core;
using BharatOpenWorld.Environment;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BharatOpenWorld.EditorTools
{
    /// <summary>
    /// One-click Unity Editor scene, Animator Controller, URP Asset, and prefab generator
    /// for the Indian Village Vertical Slice.
    /// Menu: Bharat Open World -> 1. Build Complete Vertical Slice Scene
    /// </summary>
    public static class VerticalSliceSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/IndianVillage_VerticalSlice.unity";
        public const string AnimatorPath = "Assets/Animations/PlayerAnimator.controller";
        public const string UrpAssetPath = "Assets/Settings/BharatURP_Mobile.asset";

        [MenuItem("Bharat Open World/1. Build Complete Vertical Slice Scene")]
        public static void BuildVerticalSliceScene()
        {
            EnsureFolders();
            ConfigureTagsAndLayers();
            EnsureUrpAsset();
            var animatorController = CreatePlayerAnimatorController();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sun.intensity = 1.25f;
            sunGo.transform.rotation = Quaternion.Euler(46f, 130f, 0f);

            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 360f;
            camGo.tag = GameConstants.MainCameraTag;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<BharatOpenWorld.CameraSystem.ThirdPersonCameraController>();

            var bootstrapGo = new GameObject("GameBootstrap");
            var bootstrap = bootstrapGo.AddComponent<GameBootstrap>();

            // Assign Animator Controller asset reference via SerializedObject so Play Mode uses it directly.
            var so = new SerializedObject(bootstrap);
            var animProp = so.FindProperty("playerAnimatorController");
            if (animProp != null) animProp.objectReferenceValue = animatorController;
            var camProp = so.FindProperty("cameraController");
            if (camProp != null) camProp.objectReferenceValue = camGo.GetComponent<BharatOpenWorld.CameraSystem.ThirdPersonCameraController>();
            var sunProp = so.FindProperty("sunLight");
            if (sunProp != null) sunProp.objectReferenceValue = sun;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Generate reusable Player and SUV prefabs for inspection in Unity Editor.
            var tempMats = new MaterialLibrary();
            var pGo = EntityBuilder.BuildPlayer(tempMats, Vector3.zero, 0f, animatorController);
            PrefabUtility.SaveAsPrefabAsset(pGo.gameObject, "Assets/Prefabs/Player/PlayerCharacter.prefab");
            Object.DestroyImmediate(pGo.gameObject);

            var vGo = EntityBuilder.BuildVillageSUV(tempMats, Vector3.zero, 0f);
            PrefabUtility.SaveAsPrefabAsset(vGo.gameObject, "Assets/Prefabs/Vehicles/VillageSUV.prefab");
            Object.DestroyImmediate(vGo.gameObject);
            tempMats.Dispose();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[BharatOpenWorld] Built vertical slice scene at {ScenePath}. Press Play to test!");
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/Animations",
                "Assets/Scenes",
                "Assets/Settings",
                "Assets/Prefabs/Player",
                "Assets/Prefabs/Vehicles"
            };
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            }
        }

        private static void ConfigureTagsAndLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tags = tagManager.FindProperty("tags");
            EnsureTag(tags, GameConstants.VehicleTag);

            var layers = tagManager.FindProperty("layers");
            if (layers != null && layers.arraySize > GameConstants.EnvironmentLayer)
            {
                layers.GetArrayElementAtIndex(GameConstants.PlayerLayer).stringValue = "Player";
                layers.GetArrayElementAtIndex(GameConstants.VehicleLayer).stringValue = "Vehicle";
                layers.GetArrayElementAtIndex(GameConstants.EnvironmentLayer).stringValue = "Environment";
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureTag(SerializedProperty tagsProp, string tag)
        {
            if (tagsProp == null) return;
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return;
            }
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        }

        private static void EnsureUrpAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (existing != null)
            {
                UnityEngine.Rendering.GraphicsSettings.renderPipelineAsset = existing;
                QualitySettings.renderPipeline = existing;
                return;
            }

            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, "Assets/Settings/BharatURP_Renderer.asset");

            var urp = UniversalRenderPipelineAsset.Create(rendererData);
            urp.renderScale = 0.85f;
            urp.shadowDistance = 48f;
            urp.shadowCascadeCount = 2;
            urp.supportsHDR = false;
            AssetDatabase.CreateAsset(urp, UrpAssetPath);

            UnityEngine.Rendering.GraphicsSettings.renderPipelineAsset = urp;
            QualitySettings.renderPipeline = urp;
        }

        private static AnimatorController CreatePlayerAnimatorController()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorPath);
            if (existing != null) return existing;

            var controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsJumping", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsDriving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);

            var sm = controller.layers[0].stateMachine;
            var idle = sm.AddState("Idle");
            var walk = sm.AddState("Walk");
            var run = sm.AddState("Run");
            var sprint = sm.AddState("Sprint");
            var jump = sm.AddState("Jump");
            var fall = sm.AddState("Fall");
            var driving = sm.AddState("Driving");
            sm.defaultState = idle;

            AddTransition(idle, walk, false, ("Speed", AnimatorConditionMode.Greater, 0.2f));
            AddTransition(walk, idle, false, ("Speed", AnimatorConditionMode.Less, 0.15f));
            AddTransition(walk, run, false, ("Speed", AnimatorConditionMode.Greater, 2.8f));
            AddTransition(run, walk, false, ("Speed", AnimatorConditionMode.Less, 2.5f));
            AddTransition(run, sprint, false, ("IsSprinting", AnimatorConditionMode.If, 0f));
            AddTransition(sprint, run, false, ("IsSprinting", AnimatorConditionMode.IfNot, 0f));

            var anyJump = sm.AddAnyStateTransition(jump);
            anyJump.AddCondition(AnimatorConditionMode.If, 0f, "IsJumping");
            anyJump.hasExitTime = false;
            anyJump.duration = 0.08f;

            AddTransition(jump, fall, false, ("VerticalVelocity", AnimatorConditionMode.Less, 0f));
            AddTransition(fall, idle, false, ("IsGrounded", AnimatorConditionMode.If, 0f));

            var anyDrive = sm.AddAnyStateTransition(driving);
            anyDrive.AddCondition(AnimatorConditionMode.If, 0f, "IsDriving");
            anyDrive.hasExitTime = false;
            AddTransition(driving, idle, false, ("IsDriving", AnimatorConditionMode.IfNot, 0f));

            return controller;
        }

        private static void AddTransition(AnimatorState from, AnimatorState to, bool hasExit, params (string param, AnimatorConditionMode mode, float threshold)[] conds)
        {
            var tr = from.AddTransition(to);
            tr.hasExitTime = hasExit;
            tr.duration = 0.12f;
            foreach (var c in conds)
                tr.AddCondition(c.mode, c.threshold, c.param);
        }
    }
}
#endif
