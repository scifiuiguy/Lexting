using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace SpatialGestureText.Streaming
{
    static class StreamPassthrough
    {
        static Material _savedSkybox;

        public static IEnumerator EnableWhenReady()
        {
            yield return new WaitUntil(() => Camera.main != null);
            // 198 cleared the skybox before passthrough was actually running, which left a black void.
            // The OpenXR scene also has no OVRManager, so the underlay never started.
            var until = Time.realtimeSinceStartup + 5f;
            Component manager = null;
            Type layerType = null;
            while (Time.realtimeSinceStartup < until && manager == null)
            {
                manager = EnsureManager(out layerType);
                if (manager == null)
                    yield return null;
            }
            if (manager == null || layerType == null)
            {
                Debug.LogWarning("Lexting stream passthrough: Meta XR runtime was not found");
                yield break;
            }

            var enabledField = manager.GetType().GetField("isInsightPassthroughEnabled");
            if (enabledField != null)
                enabledField.SetValue(manager, true);
            InvokeStatic(manager.GetType(), "InitializeInsightPassthrough");

            if (manager.GetComponent(layerType) == null && UnityEngine.Object.FindAnyObjectByType(layerType) == null)
                manager.gameObject.AddComponent(layerType);

            until = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < until && !IsInitialized(manager.GetType()))
                yield return null;

            if (!IsInitialized(manager.GetType()))
            {
                Debug.LogWarning("Lexting stream passthrough: Insight Passthrough did not initialize");
                yield break;
            }

            ApplyCamera();
            Debug.Log("Lexting stream passthrough enabled");
        }

        static Component EnsureManager(out Type layerType)
        {
            layerType = FindType("OVRPassthroughLayer");
            var managerType = FindType("OVRManager");
            if (managerType == null || layerType == null)
                return null;
            var instanceProp = managerType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static);
            var existing = instanceProp != null ? instanceProp.GetValue(null, null) as Component : null;
            if (existing != null)
                return existing;

            var go = new GameObject("LextingStreamOVRManager");
            go.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(go);
            var manager = go.AddComponent(managerType);
            var enabledField = managerType.GetField("isInsightPassthroughEnabled");
            if (enabledField != null)
                enabledField.SetValue(manager, true);
            go.SetActive(true);
            return manager as Component;
        }

        static void ApplyCamera()
        {
            if (_savedSkybox == null)
                _savedSkybox = RenderSettings.skybox;
            RenderSettings.skybox = null;
            var cam = Camera.main;
            if (cam == null)
                return;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        }

        static bool IsInitialized(Type managerType)
        {
            var method = managerType.GetMethod("IsInsightPassthroughInitialized", BindingFlags.Public | BindingFlags.Static);
            if (method == null)
                return false;
            return method.Invoke(null, null) is bool ready && ready;
        }

        static void InvokeStatic(Type type, string methodName)
        {
            var method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            method?.Invoke(null, null);
        }

        static Type FindType(string name)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(name);
                if (type != null)
                    return type;
            }
            return null;
        }
    }
}
