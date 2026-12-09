using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DiagnoseLeftUiPaths
{
    public static object Main()
    {
        var left = SceneManager.GetActiveScene().GetRootGameObjects()
            .FirstOrDefault(g => g.name == "LeftHandLextingUi")
            ?.transform.Find("Left_Controller");
        if (left == null)
            return "no_left";

        var sb = new StringBuilder();
        foreach (var text in left.GetComponentsInChildren<Text>(true))
        {
            if (text.gameObject.name != "LetterDisplay")
                continue;
            sb.Append(GetRel(left, text.transform)).Append('=').Append(text.text).Append(';');
        }

        return sb.ToString();
    }

    static string GetRel(Transform root, Transform node)
    {
        var parts = new System.Collections.Generic.List<string>();
        var t = node;
        while (t != null && t != root)
        {
            parts.Add(t.name);
            t = t.parent;
        }
        parts.Reverse();
        return string.Join("/", parts);
    }
}