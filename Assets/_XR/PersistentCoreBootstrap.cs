using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perceptron.XR
{
    /// <summary>
    /// Automatically loads Persistent_Core.unity additively before any playable floating island starts,
    /// ensuring Build Index 0 is ALWAYS a playable island while Persistent_Core owns the single OVRCameraRig.
    /// </summary>
    public static class PersistentCoreBootstrap
    {
        public const string PersistentCoreSceneName = "Persistent_Core";
        public const string PersistentCoreScenePath = "Assets/_Scenes/Persistent_Core.unity";

        public static bool AutoBootstrapEnabled { get; set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void OnBeforeSceneLoad()
        {
            if (!AutoBootstrapEnabled) return;
            EnsurePersistentCoreLoaded();
        }

        public static bool EnsurePersistentCoreLoaded()
        {
            if (IsPersistentCoreLoaded()) return true;

            if (Application.CanStreamedLevelBeLoaded(PersistentCoreSceneName))
            {
                SceneManager.LoadScene(PersistentCoreSceneName, LoadSceneMode.Additive);
                return true;
            }

#if UNITY_EDITOR
            if (System.IO.File.Exists(PersistentCoreScenePath))
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    PersistentCoreScenePath,
                    new LoadSceneParameters(LoadSceneMode.Additive));
                return true;
            }
#endif
            Debug.LogWarning("[Perceptron] Persistent_Core.unity not found in Build Settings.");
            return false;
        }

        public static bool IsPersistentCoreLoaded()
        {
            int count = SceneManager.sceneCount;
            for (int i = 0; i < count; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s.name == PersistentCoreSceneName) return true;
            }
            return false;
        }
    }
}
