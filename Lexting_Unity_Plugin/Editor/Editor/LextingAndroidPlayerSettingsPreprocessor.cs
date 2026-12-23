using System;
using System.Reflection;
using UnityEngine.Assemblies;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Quest APK builds: disable Unity splash in Player Settings before the build runs
/// (greenfield ProjectSettings often reverts while the Editor is open).
/// </summary>
class LextingAndroidPlayerSettingsPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android)
            return;

        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        EnsureQuestHandTrackingManifest();
    }

    /// <summary>
    /// Meta XR Core's default Quest config is Controllers Only, which strips
    /// oculus.software.handtracking from the APK. Lexting needs that feature.
    /// </summary>
    static void EnsureQuestHandTrackingManifest()
    {
        var configType = FindType("OVRProjectConfig");
        if (configType == null)
            return;

        var cached = configType.GetProperty("CachedProjectConfig", BindingFlags.Public | BindingFlags.Static);
        if (cached?.GetValue(null) is not UnityEngine.Object config)
            return;

        var field = configType.GetField("handTrackingSupport");
        if (field == null || !field.FieldType.IsEnum)
            return;

        // HandTrackingSupport.ControllersOnly == 0. ControllersAndHands == 1.
        if (Convert.ToInt32(field.GetValue(config)) != 0)
            return;

        field.SetValue(config, Enum.ToObject(field.FieldType, 1));
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        Debug.Log("Lexting: Quest hand tracking was Controllers Only. Set it to Controllers And Hands so the APK requests hand tracking.");
    }

    static Type FindType(string typeName)
    {
        foreach (var assembly in CurrentAssemblies.GetLoadedAssemblies())
        {
            var type = assembly.GetType(typeName);
            if (type != null)
                return type;
        }

        return null;
    }
}
