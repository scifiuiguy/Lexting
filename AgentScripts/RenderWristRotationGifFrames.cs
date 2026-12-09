using System.Collections.Generic;
using System.IO;
using SpatialGestureText.LetterCube;
using SpatialGestureText.TwoZoneCube;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class RenderWristRotationGifFrames
{
    const string TwoZonePrefabPath =
        "Packages/com.lexting.spatialgesturetext/Runtime/Prefabs/TwoZoneCube.prefab";
    const string FramesDir =
        "F:/Lexting/marketing/captures/unity/tutorial_snapshot/frames";
    const int HoldFrames = 24;
    const int LerpSteps = 6;
    const int Width = 1024;
    const int Height = 1024;
    const float ForwardWristX = -70f;

    enum Pose
    {
        Relax,
        Pronate,
        Forward,
        Supinate
    }

    struct FrameSpec
    {
        public float WristZ;
        public float WristX;
        public Pose UiPose;
    }

    public static object Main()
    {
        Directory.CreateDirectory(FramesDir);

        var camera = Camera.main;
        if (camera == null)
        {
            var snap = FindInActiveScene("SnapshotCamera");
            camera = snap != null ? snap.GetComponent<Camera>() : null;
        }

        if (camera == null)
            return "no_camera";

        var frames = BuildFrameSequence();
        for (var i = 0; i < frames.Count; i++)
        {
            ApplyFrame(frames[i]);
            var path = Path.Combine(FramesDir, $"frame_{i + 1:D4}.png");
            if (!CaptureCamera(camera, path))
                return $"capture_failed_{i + 1}";
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return $"frames={frames.Count}; dir={FramesDir}";
    }

    static List<FrameSpec> BuildFrameSequence()
    {
        var frames = new List<FrameSpec>();
        // relax → pronate → forward → pronate → relax → supinate → relax
        AddHold(frames, Pose.Relax, HoldFrames);
        AddLerpZ(frames, Pose.Relax, Pose.Pronate);
        AddHold(frames, Pose.Pronate, HoldFrames);
        AddLerpX(frames, Pose.Pronate, Pose.Forward);
        AddHold(frames, Pose.Forward, HoldFrames);
        AddLerpX(frames, Pose.Forward, Pose.Pronate);
        AddHold(frames, Pose.Pronate, HoldFrames);
        AddLerpZ(frames, Pose.Pronate, Pose.Relax);
        AddHold(frames, Pose.Relax, HoldFrames);
        AddLerpZ(frames, Pose.Relax, Pose.Supinate);
        AddHold(frames, Pose.Supinate, HoldFrames);
        AddLerpZ(frames, Pose.Supinate, Pose.Relax);
        AddHold(frames, Pose.Relax, HoldFrames);
        return frames;
    }

    static void AddHold(List<FrameSpec> frames, Pose pose, int count)
    {
        for (var i = 0; i < count; i++)
            frames.Add(new FrameSpec { WristZ = WristZ(pose), WristX = WristX(pose), UiPose = pose });
    }

    static void AddLerpZ(List<FrameSpec> frames, Pose from, Pose to)
    {
        var z0 = WristZ(from);
        var z1 = WristZ(to);
        var x0 = WristX(from);
        var x1 = WristX(to);
        for (var step = 1; step <= LerpSteps; step++)
        {
            var t = step / (float)LerpSteps;
            frames.Add(new FrameSpec
            {
                WristZ = Mathf.Lerp(z0, z1, t),
                WristX = Mathf.Lerp(x0, x1, t),
                UiPose = step <= LerpSteps / 2 ? from : to
            });
        }
    }

    static void AddLerpX(List<FrameSpec> frames, Pose from, Pose to)
    {
        var x0 = WristX(from);
        var x1 = WristX(to);
        var z = WristZ(from);
        for (var step = 1; step <= LerpSteps; step++)
        {
            var t = step / (float)LerpSteps;
            frames.Add(new FrameSpec
            {
                WristZ = z,
                WristX = Mathf.Lerp(x0, x1, t),
                UiPose = step <= LerpSteps / 2 ? from : to
            });
        }
    }

    static float WristZ(Pose pose) => pose switch
    {
        Pose.Relax => 90f,
        Pose.Pronate => 0f,
        Pose.Forward => 0f,
        Pose.Supinate => 180f,
        _ => 90f
    };

    static float WristX(Pose pose) => pose switch
    {
        Pose.Forward => ForwardWristX,
        _ => 0f
    };

    static void ApplyFrame(FrameSpec frame)
    {
        SetWristEuler(frame.WristX, frame.WristZ);
        ApplyUi(frame.UiPose, highlightCenter: true);
    }

    static bool SetWristEuler(float xDegrees, float zDegrees)
    {
        var handRoot = FindInActiveScene("LeftHand_Snapshot")
                       ?? FindInActiveScene("OVR_LeftHand_Snapshot");
        if (handRoot == null)
            return false;

        var wrist = handRoot.transform.Find("L_Wrist")
                    ?? handRoot.transform.Find("OculusHand_L/b_l_wrist");
        if (wrist == null)
            return false;

        var euler = wrist.localEulerAngles;
        euler.x = xDegrees;
        euler.z = zDegrees;
        wrist.localEulerAngles = euler;
        return true;
    }

    static void ApplyUi(Pose pose, bool highlightCenter)
    {
        var uiRoot = FindInActiveScene("LeftHandLextingUi");
        var sceneLeft = uiRoot?.transform.Find("Left_Controller");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TwoZonePrefabPath);
        var prefabLeft = prefab?.transform.Find("Left_Controller");
        if (sceneLeft == null || prefabLeft == null)
            return;

        var state = RotationState(pose);
        var neutralMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.lexting.spatialgesturetext/Runtime/materials/TwoZoneChar_MAT.mat");
        var highlightedMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.lexting.spatialgesturetext/Runtime/materials/TwoZoneHighlightChar_MAT.mat");

        string centerLabel = null;
        foreach (var switcher in prefabLeft.GetComponentsInChildren<LetterSwitcher>(true))
        {
            if (switcher.letters == null || switcher.letters.Count == 0)
                continue;

            if (!TryLabelForPose(switcher, pose, out var label))
                continue;

            var rel = RelativePath(prefabLeft, switcher.transform);
            var sceneLetter = sceneLeft.Find(rel)?.GetComponent<Text>();
            if (sceneLetter == null)
                continue;

            var isCenter = rel.Contains("CenterZone/LetterDisplay");
            label = FormatLabel(label);

            if (isCenter)
            {
                centerLabel = label;
                sceneLetter.text = label;
                if (highlightCenter)
                {
                    sceneLetter.color = Color.black;
                    if (highlightedMat != null)
                        sceneLetter.material = highlightedMat;
                }
                else
                {
                    sceneLetter.color = Color.white;
                    if (neutralMat != null)
                        sceneLetter.material = neutralMat;
                }

                continue;
            }

            sceneLetter.text = label;
            sceneLetter.color = Color.white;
            if (neutralMat != null)
                sceneLetter.material = neutralMat;
        }

        var center = sceneLeft.Find("TextDisplay/Center_Scaler/CenterZone");
        var highlightRenderer = center?.Find("Center_Highlight")?.GetComponent<MeshRenderer>();
        if (highlightRenderer != null)
            highlightRenderer.enabled = highlightCenter;
    }

    static bool TryLabelForPose(LetterSwitcher switcher, Pose pose, out string label)
    {
        label = null;
        if (pose == Pose.Forward)
        {
            if (switcher.letters.Count > 9)
            {
                label = switcher.letters[9];
                return true;
            }

            return false;
        }

        var index = (int)RotationState(pose);
        if (switcher.letters.Count <= index)
            return false;

        label = switcher.letters[index];
        return true;
    }

    static CubeRotationState RotationState(Pose pose) => pose switch
    {
        Pose.Relax => CubeRotationState.relax,
        Pose.Pronate => CubeRotationState.pronate,
        Pose.Supinate => CubeRotationState.supinate,
        Pose.Forward => CubeRotationState.forward,
        _ => CubeRotationState.relax
    };

    static bool CaptureCamera(Camera camera, string path)
    {
        var prevTarget = camera.targetTexture;
        var prevActive = RenderTexture.active;

        var rt = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        try
        {
            camera.targetTexture = rt;
            camera.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();

            var png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(path, png);
            return png != null && png.Length > 0;
        }
        finally
        {
            camera.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    static GameObject FindInActiveScene(string objectName)
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
            return null;

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == objectName)
                return root;

            var nested = root.transform.Find(objectName);
            if (nested != null)
                return nested.gameObject;
        }

        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name != objectName || EditorUtility.IsPersistent(go))
                continue;
            if (!go.scene.IsValid() || go.scene != scene)
                continue;
            return go;
        }

        return null;
    }

    static string RelativePath(Transform root, Transform node)
    {
        if (node == root)
            return string.Empty;

        var parts = new List<string>();
        var t = node;
        while (t != null && t != root)
        {
            parts.Add(t.name);
            t = t.parent;
        }

        if (t != root)
            return null;

        parts.Reverse();
        return string.Join("/", parts);
    }

    static string FormatLabel(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return raw;
        return raw.Length == 1 ? raw.ToUpperInvariant() : raw;
    }
}