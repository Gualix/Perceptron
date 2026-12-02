using System;
using System.IO;
using Perceptron.Core.Agents;
using Perceptron.Core.Persistence;
using Perceptron.Core.State;
using UnityEngine;

namespace Perceptron.Gameplay.Session
{
    /// <summary>
    /// Persistent runtime session owning Mito's offline world state, Synthetic Agents, inventory, and JSON save/load.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PerceptronGameSession : MonoBehaviour
    {
        private const string SaveFileName = "perceptron_save.json";
        private static PerceptronGameSession _instance;

        public StoryFlagStore Flags { get; } = new StoryFlagStore();
        public InventoryStore Inventory { get; } = new InventoryStore();
        public AgentCollection Agents { get; } = new AgentCollection();

        public event Action OnStateChanged;

        public string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public static PerceptronGameSession EnsureExists()
        {
            if (_instance == null) _instance = FindAnyObjectByType<PerceptronGameSession>();
            if (_instance == null)
            {
                GameObject go = new GameObject("PerceptronGameSession");
                _instance = go.AddComponent<PerceptronGameSession>();
                if (Application.isPlaying) DontDestroyOnLoad(go);
            }
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            if (Application.isPlaying && transform.parent == null) DontDestroyOnLoad(gameObject);
            TryLoadFromDisk();
        }

        public void NotifyChanged() => OnStateChanged?.Invoke();

        public bool SaveToDisk(string activeScene, Vector3 playerLocalPos)
        {
            PerceptronSaveSnapshot snap = SaveSystem.Capture(
                activeScene, playerLocalPos.x, playerLocalPos.y, playerLocalPos.z,
                Flags, Inventory, Agents);
            return SaveSystem.SaveToFile(SaveFilePath, snap);
        }

        public bool TryLoadFromDisk()
        {
            if (!SaveSystem.TryLoadFromFile(SaveFilePath, out PerceptronSaveSnapshot snap) || snap == null)
            {
                return false;
            }

            Flags.ImportFlags(snap.StoryFlags);
            Inventory.ImportItems(snap.Inventory);
            if (snap.Agents != null)
            {
                foreach (AgentSaveRecord rec in snap.Agents)
                {
                    AgentInstance inst = Agents.Get(rec.Id);
                    if (rec.State != AgentLifecycleState.Unacquired)
                    {
                        inst.Acquire(rec.State == AgentLifecycleState.Following);
                        inst.SetLifecycleState(rec.State);
                        inst.AddProgress(rec.Affinity, rec.Experience);
                    }
                }
            }
            NotifyChanged();
            return true;
        }
    }
}
