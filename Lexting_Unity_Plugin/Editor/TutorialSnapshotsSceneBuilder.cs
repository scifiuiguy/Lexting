using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SpatialGestureText.Editor
{
    /// <summary>
    /// Builds a minimal capture scene: left-hand Lexting nodes at origin, left hand mesh, ortho camera.
    /// </summary>
    public static class TutorialSnapshotsSceneBuilder
    {
        const string PackageTwoZoneCubePath =
            "Packages/com.lexting.spatialgesturetext/Runtime/Prefabs/TwoZoneCube.prefab";
        const string MonolithTwoZoneCubePath = "Assets/Lexting/Prefabs/TwoZoneCube.prefab";
        const string OvrLeftHandPrefabPath = "Assets/Oculus/VR/Prefabs/OVRCustomHandPrefab_L.prefab";
        const string PackageLeftHandVisualPath =
            "Packages/com.lexting.spatialgesturetext/Runtime/ThirdParty/XRHandsHandVisualizer/Prefabs/Left Hand Tracking.prefab";

        const float CameraDistanceMeters = 1f;
        const float OrbitYawDegrees = 45f;
        const float OrbitPitchDegrees = 45f;
        const float HandOffsetFromUiMeters = 0.32f;
        const float HandVerticalOffsetMeters = -0.04f;

        [MenuItem("Lexting/Scenes/Create Tutorial Snapshots Scene")]
        public static void CreateFromMenu()
        {
            CreateOrUpdate();
        }

        public static void CreateOrUpdate()
        {
            var scenePath = ResolveSceneAssetPath();
            EnsureParentFolder(scenePath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "tutorial_snapshots";

            ConfigureRenderSettings();
            CreateDirectionalLight();
            PlaceLeftHandUiAtOrigin();
            PlaceLeftHandMesh();
            CreateSnapshotCamera();

            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[TutorialSnapshots] Scene saved to {scenePath}");
        }

        static string ResolveSceneAssetPath()
        {
            if (AssetDatabase.IsValidFolder("Assets/Scenes"))
                return "Assets/Scenes/tutorial_snapshots.unity";
            return "Assets/Lexting/_Scenes/tutorial_snapshots.unity";
        }

        static void EnsureParentFolder(string sceneAssetPath)
        {
            var folder = Path.GetDirectoryName(sceneAssetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
                return;

            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            var leaf = Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(leaf))
                AssetDatabase.CreateFolder(parent, leaf);
        }

        static GameObject LoadTwoZoneCubePrefab()
        {
            return LoadFirstPrefab(MonolithTwoZoneCubePath, PackageTwoZoneCubePath)
                   ?? LoadPrefabByName("TwoZoneCube");
        }

        static GameObject LoadLeftHandVisualPrefab()
        {
            return LoadFirstPrefab(OvrLeftHandPrefabPath, PackageLeftHandVisualPath)
                   ?? LoadPrefabByName("OVRCustomHandPrefab_L")
                   ?? LoadPrefabByName("Left Hand Tracking");
        }

        static GameObject LoadFirstPrefab(params string[] paths)
        {
            foreach (var path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                    return prefab;
            }

            return null;
        }

        static GameObject LoadPrefabByName(string prefabName)
        {
            foreach (var guid in AssetDatabase.FindAssets($"{prefabName} t:Prefab"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != prefabName)
                    continue;

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                    return prefab;
            }

            return null;
        }

        static void ConfigureRenderSettings()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.92f, 0.92f, 0.94f);
            RenderSettings.skybox = null;
        }

        static void CreateDirectionalLight()
        {
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.color = new Color(1f, 0.96f, 0.9f);
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void PlaceLeftHandUiAtOrigin()
        {
            var prefab = LoadTwoZoneCubePrefab();
            if (prefab == null)
            {
                Debug.LogError("[TutorialSnapshots] Could not find TwoZoneCube prefab.");
                return;
            }

            var root = PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene()) as GameObject;
            if (root == null)
                return;

            root.name = "LeftHandLextingUi";
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.transform.localScale = Vector3.one * 0.5f;

            var right = root.transform.Find("Right_Controller");
            if (right != null)
                right.gameObject.SetActive(false);

            var wordDisplay = root.transform.Find("WordDisplayCanvas");
            if (wordDisplay != null)
                wordDisplay.gameObject.SetActive(false);

            var left = root.transform.Find("Left_Controller");
            if (left != null)
                left.localPosition = Vector3.zero;

            StripGameplayBehaviours(root);
        }

        static void PlaceLeftHandMesh()
        {
            var prefab = LoadLeftHandVisualPrefab();
            if (prefab == null)
            {
                Debug.LogError("[TutorialSnapshots] Could not find a left-hand visual prefab.");
                return;
            }

            var handRoot = PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene()) as GameObject;
            if (handRoot == null)
                return;

            handRoot.name = "LeftHand_Snapshot";

            var cameraDirection = OrbitCameraPosition().normalized;
            var handPosition = cameraDirection * HandOffsetFromUiMeters + Vector3.up * HandVerticalOffsetMeters;
            handRoot.transform.position = handPosition;

            var palmForward = -cameraDirection;
            palmForward.y = 0f;
            if (palmForward.sqrMagnitude < 1e-4f)
                palmForward = Vector3.forward;
            handRoot.transform.rotation = Quaternion.LookRotation(palmForward.normalized, Vector3.up);

            StripHandTrackingBehaviours(handRoot);

            foreach (var skinned in handRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skinned.updateWhenOffscreen = true;
                skinned.enabled = true;
            }

            foreach (var meshRenderer in handRoot.GetComponentsInChildren<MeshRenderer>(true))
                meshRenderer.enabled = true;
        }

        static void CreateSnapshotCamera()
        {
            var cameraGo = new GameObject("SnapshotCamera");
            cameraGo.tag = "MainCamera";

            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 0.14f;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 10f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
            cameraGo.AddComponent<AudioListener>();

            var position = OrbitCameraPosition();
            cameraGo.transform.position = position;
            cameraGo.transform.rotation = Quaternion.LookRotation(-position.normalized, Vector3.up);
        }

        static Vector3 OrbitCameraPosition()
        {
            var yaw = OrbitYawDegrees * Mathf.Deg2Rad;
            var pitch = OrbitPitchDegrees * Mathf.Deg2Rad;
            var horizontal = Mathf.Cos(pitch);
            return new Vector3(
                CameraDistanceMeters * horizontal * Mathf.Sin(yaw),
                CameraDistanceMeters * Mathf.Sin(pitch),
                CameraDistanceMeters * horizontal * Mathf.Cos(yaw));
        }

        static void StripGameplayBehaviours(GameObject root)
        {
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null)
                    continue;

                var ns = behaviour.GetType().Namespace;
                if (ns != null && ns.StartsWith("SpatialGestureText"))
                    Object.DestroyImmediate(behaviour);
            }
        }

        static void StripHandTrackingBehaviours(GameObject handRoot)
        {
            foreach (var behaviour in handRoot.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null)
                    continue;

                var typeName = behaviour.GetType().Name;
                if (typeName is "OVRHand" or "OVRSkeleton" or "OVRCustomSkeleton" or "OVRMesh" or "OVRMeshRenderer"
                    or "XRHandSkeletonDriver" or "XRHandTrackingEvents" or "HandVisualizer"
                    or "XRHandMeshController" or "XRHandSkeletonDriverUtility")
                    Object.DestroyImmediate(behaviour);
            }
        }
    }
}