using UnityEngine;
using UnityEngine.SceneManagement;

public static class FixPronationAxis
{
    public static object Main()
    {
        Transform wrist = null;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name != "LeftHand_Snapshot")
                continue;
            wrist = root.transform.Find("L_Wrist");
            break;
        }

        if (wrist == null)
            return "no_wrist";

        // Prior +90° on local X read as palm-up; flip to palm-down pronation.
        wrist.localRotation *= Quaternion.AngleAxis(-180f, Vector3.right);
        return "fixed";
    }
}