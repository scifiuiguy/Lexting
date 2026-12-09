using SpatialGestureText.LetterCube;
using SpatialGestureText.TwoZoneCube;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupSupinatedSnapshot
{
    const string TwoZonePrefabPath =
        "Packages/com.lexting.spatialgesturetext/Runtime/Prefabs/TwoZoneCube.prefab";

    public static object Main()
    {
        if (!SetWristPronationZ(180f))
            return "hand_not_found";
        if (!ApplyRotationLetters(CubeRotationState.supinate, out var centerLabel))
            return "letters_failed";
        if (!EnableCenterHighlight(centerLabel))
            return "highlight_failed";

        var dirtyScene = FindInActiveScene("LeftHandLextingUi")?.scene ?? SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(dirtyScene);
        return "supinated_ready";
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

    static bool SetWristPronationZ(float zDegrees)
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
        euler.z = zDegrees;
        wrist.localEulerAngles = euler;
        return true;
    }

    static bool ApplyRotationLetters(CubeRotationState state, out string centerLabel)
    {
        centerLabel = null;
        var uiRoot = FindInActiveScene("LeftHandLextingUi");
        var sceneLeft = uiRoot?.transform.Find("Left_Controller");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TwoZonePrefabPath);
        var prefabLeft = prefab?.transform.Find("Left_Controller");
        if (sceneLeft == null || prefabLeft == null)
            return false;

        var rotationIndex = (int)state;
        var neutralMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.lexting.spatialgesturetext/Runtime/materials/TwoZoneChar_MAT.mat");

        foreach (var switcher in prefabLeft.GetComponentsInChildren<LetterSwitcher>(true))
        {
            if (switcher.letters == null || switcher.letters.Count <= rotationIndex)
                continue;

            var rel = RelativePath(prefabLeft, switcher.transform);
            var sceneLetter = sceneLeft.Find(rel)?.GetComponent<Text>();
            if (sceneLetter == null)
                continue;

            var label = FormatLabel(switcher.letters[rotationIndex]);
            sceneLetter.text = label;
            if (neutralMat != null)
                sceneLetter.material = neutralMat;
            sceneLetter.color = Color.white;

            if (switcher.IsCenter || rel.Contains("CenterZone/LetterDisplay"))
                centerLabel = label;
        }

        return centerLabel != null;
    }

    static bool EnableCenterHighlight(string centerLabel)
    {
        var uiRoot = FindInActiveScene("LeftHandLextingUi");
        var center = uiRoot?.transform.Find("Left_Controller/TextDisplay/Center_Scaler/CenterZone");
        if (center == null)
            return false;

        var highlightRenderer = center.Find("Center_Highlight")?.GetComponent<MeshRenderer>();
        if (highlightRenderer != null)
            highlightRenderer.enabled = true;

        var letter = center.Find("LetterDisplay")?.GetComponent<Text>();
        if (letter == null)
            return false;

        var highlightedMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.lexting.spatialgesturetext/Runtime/materials/TwoZoneHighlightChar_MAT.mat");
        letter.text = centerLabel;
        letter.color = Color.black;
        if (highlightedMat != null)
            letter.material = highlightedMat;

        return true;
    }

    static string RelativePath(Transform root, Transform node)
    {
        if (node == root)
            return string.Empty;

        var parts = new System.Collections.Generic.List<string>();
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