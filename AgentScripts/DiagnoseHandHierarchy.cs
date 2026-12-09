using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DiagnoseHandHierarchy
{
    public static object Main()
    {
        GameObject hand = null;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name.Contains("Hand") && root.name.Contains("Snapshot"))
            {
                hand = root;
                break;
            }
        }

        if (hand == null)
            return "no_hand";

        var sb = new StringBuilder();
        sb.Append(hand.name).Append(" children: ");
        foreach (Transform child in hand.transform)
            sb.Append(child.name).Append('/');
        sb.Append(" | deep wrists: ");
        foreach (var t in hand.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.ToLowerInvariant().Contains("wrist"))
                sb.Append(t.name).Append('@').Append(GetPath(t)).Append(';');
        }

        return sb.ToString();
    }

    static string GetPath(Transform t)
    {
        var parts = new System.Collections.Generic.List<string>();
        while (t != null)
        {
            parts.Add(t.name);
            t = t.parent;
        }
        parts.Reverse();
        return string.Join("/", parts);
    }
}