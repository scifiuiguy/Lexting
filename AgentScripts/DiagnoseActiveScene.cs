using System.Linq;
using UnityEngine.SceneManagement;

public static class DiagnoseActiveScene
{
    public static object Main()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects().Select(g => g.name).ToArray();
        return $"scene={scene.path}; roots=[{string.Join(", ", roots)}]";
    }
}