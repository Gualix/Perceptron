using System;
using System.Collections;
using Perceptron.XR;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perceptron.Gameplay.World
{
    /// <summary>
    /// Smoothly transitions between independent floating island scenes while keeping Persistent_Core alive.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AdditiveIslandLoader : MonoBehaviour
    {
        private static AdditiveIslandLoader _instance;
        private bool _isTransitioning;
        private string _pendingSpawnId;

        public bool IsTransitioning => _isTransitioning;

        public static AdditiveIslandLoader EnsureExists()
        {
            if (_instance == null) _instance = FindAnyObjectByType<AdditiveIslandLoader>();
            if (_instance == null)
            {
                GameObject go = new GameObject("AdditiveIslandLoader");
                _instance = go.AddComponent<AdditiveIslandLoader>();
                if (Application.isPlaying) DontDestroyOnLoad(go);
            }
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            if (Application.isPlaying && transform.parent == null) DontDestroyOnLoad(gameObject);
        }

        public string ConsumePendingSpawnId()
        {
            string id = _pendingSpawnId;
            _pendingSpawnId = null;
            return string.IsNullOrWhiteSpace(id) ? SpawnPointMarker.DefaultSpawnId : id;
        }

        public bool TravelToIsland(string sceneName, string sceneAssetPath, string spawnId = "default")
        {
            if (_isTransitioning || string.IsNullOrWhiteSpace(sceneName)) return false;
            StartCoroutine(TransitionRoutine(sceneName, sceneAssetPath, spawnId));
            return true;
        }

        private IEnumerator TransitionRoutine(string targetSceneName, string targetAssetPath, string spawnId)
        {
            _isTransitioning = true;
            _pendingSpawnId = spawnId;
            Scene previous = FindActiveIslandScene();

            AsyncOperation loadOp = null;
            if (Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                loadOp = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Additive);
            }
#if UNITY_EDITOR
            else if (!string.IsNullOrWhiteSpace(targetAssetPath) && System.IO.File.Exists(targetAssetPath))
            {
                loadOp = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    targetAssetPath, new LoadSceneParameters(LoadSceneMode.Additive));
            }
#endif
            if (loadOp == null)
            {
                Debug.LogError($"[Perceptron] Could not load island scene '{targetSceneName}'.");
                _isTransitioning = false;
                yield break;
            }

            while (!loadOp.isDone) yield return null;

            Scene target = SceneManager.GetSceneByName(targetSceneName);
            if (target.IsValid() && target.isLoaded)
            {
                SceneManager.SetActiveScene(target);
                DioramaCameraRig[] rigs = FindObjectsByType<DioramaCameraRig>(FindObjectsSortMode.None);
                for (int i = 0; i < rigs.Length; i++)
                {
                    if (rigs[i] != null && rigs[i].gameObject.scene == target)
                    {
                        rigs[i].TryApplyToPersistentRig();
                        break;
                    }
                }
            }

            if (previous.IsValid() && previous.isLoaded &&
                !string.Equals(previous.name, PersistentCoreBootstrap.PersistentCoreSceneName, StringComparison.Ordinal) &&
                !string.Equals(previous.name, targetSceneName, StringComparison.Ordinal))
            {
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(previous);
                if (unloadOp != null) { while (!unloadOp.isDone) yield return null; }
            }

            _isTransitioning = false;
        }

        private static Scene FindActiveIslandScene()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.IsValid() && active.name != PersistentCoreBootstrap.PersistentCoreSceneName) return active;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s.isLoaded && s.name != PersistentCoreBootstrap.PersistentCoreSceneName) return s;
            }
            return default;
        }
    }
}
