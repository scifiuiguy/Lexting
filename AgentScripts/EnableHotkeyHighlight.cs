using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class EnableHotkeyHighlight
{
    public static object Main()
    {
        var center = GameObject.Find("LeftHandLextingUi")
            ?.transform.Find("Left_Controller/TextDisplay/Center_Scaler/CenterZone");
        if (center == null)
            return "center_not_found";

        var highlightRenderer = center.Find("Center_Highlight")?.GetComponent<MeshRenderer>();
        if (highlightRenderer != null)
            highlightRenderer.enabled = true;

        var letter = center.Find("LetterDisplay")?.GetComponent<Text>();
        if (letter != null)
        {
            var highlightedMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.lexting.spatialgesturetext/Runtime/materials/TwoZoneHighlightChar_MAT.mat");
            if (highlightedMat != null)
                letter.material = highlightedMat;
            letter.text = "HOTKEY";
        }

        EditorSceneManager.MarkSceneDirty(center.gameObject.scene);
        return "hotkey_highlight_on";
    }
}