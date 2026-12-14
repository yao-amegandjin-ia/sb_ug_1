#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Bootstrap
{
    /// <summary>Editor only. Makes Play mode always start from Assets/Scenes/Bootstrap.unity, whichever scene is open.</summary>
    [InitializeOnLoad]
    public class ForceBootstrapEntry
    {
        //Static constructors called before any instance of a class is created and called only once.
        static ForceBootstrapEntry()
        {
            // Path to your bootstrap scene asset
            var path = "Assets/Scenes/Bootstrap.unity";
            SceneAsset bootstrap = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            EditorSceneManager.playModeStartScene = bootstrap;
        }
    }
}
#endif
