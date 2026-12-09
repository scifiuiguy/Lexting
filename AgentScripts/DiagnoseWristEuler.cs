using UnityEngine;
using UnityEngine.SceneManagement;

public static class DiagnoseWristEuler
{
    public static object Main()
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (!root.name.Contains("Hand") || !root.name.Contains("Snapshot"))
                continue;

            var wrist = root.transform.Find("L_Wrist");
            var rootEuler = root.transform.localEulerAngles;
            var wristEuler = wrist != null ? wrist.localEulerAngles : Vector3.zero;
            return $"root={root.name} rootEuler={rootEuler}; L_Wrist={wristEuler}";
        }

        return "missing";
    }
}