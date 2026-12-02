using System.IO;
using System.Reflection;
using NUnit.Framework;
using Perceptron.Core.Agents;
using Perceptron.Core.Persistence;
using Perceptron.Core.State;

namespace Perceptron.Tests.EditMode
{
    public sealed class CoreIsolationAndSaveTests
    {
        [Test]
        public void CoreAssembly_HasZeroUnityOrXrReferences()
        {
            Assembly coreAsm = typeof(StoryFlagStore).Assembly;
            foreach (AssemblyName refAsm in coreAsm.GetReferencedAssemblies())
            {
                Assert.IsFalse(refAsm.Name.StartsWith("UnityEngine"), $"Perceptron.Core must not reference {refAsm.Name}");
                Assert.IsFalse(refAsm.Name.StartsWith("UnityEditor"), $"Perceptron.Core must not reference {refAsm.Name}");
                Assert.IsFalse(refAsm.Name.StartsWith("Oculus"), $"Perceptron.Core must not reference {refAsm.Name}");
            }
        }

        [Test]
        public void SaveSystem_RoundTripAndBackupRecovery_PreservesWorldStateLosslessly()
        {
            string tmpDir = Path.Combine(Path.GetTempPath(), "PerceptronSaveTests");
            string filePath = Path.Combine(tmpDir, "save_test.json");
            try
            {
                var flags = new StoryFlagStore();
                flags.SetFlag("aldea_talked_luma");
                flags.SetFlag("agent_acquired_Nimbo");

                var inv = new InventoryStore();
                inv.AddItem("crystal_orange", 4);
                inv.AddItem("repair_cell", 2);

                var agents = new AgentCollection();
                agents.AcquireAgent(AgentId.Nimbo, setAsFollower: true);
                agents.Get(AgentId.Nimbo).AddProgress(120, 80); // Evolves to Specialist!

                PerceptronSaveSnapshot snap = SaveSystem.Capture("AldeaBrisa", -2.5f, 0f, 3.25f, flags, inv, agents);
                Assert.IsTrue(SaveSystem.SaveToFile(filePath, snap));

                Assert.IsTrue(SaveSystem.TryLoadFromFile(filePath, out PerceptronSaveSnapshot loaded));
                Assert.AreEqual("AldeaBrisa", loaded.ActiveIslandScene);
                Assert.AreEqual(-2.5f, loaded.PlayerX, 0.001f);
                Assert.AreEqual(3.25f, loaded.PlayerZ, 0.001f);
                Assert.Contains("aldea_talked_luma", loaded.StoryFlags);
                Assert.AreEqual(4, loaded.Inventory["crystal_orange"]);
                Assert.IsTrue(loaded.Agents.Exists(a => a.Id == AgentId.Nimbo && a.Stage == AgentStage.Specialist && a.Affinity == 120));

                // Save a second time to create .bak, corrupt main file, verify .bak recovery succeeds!
                Assert.IsTrue(SaveSystem.SaveToFile(filePath, snap));
                File.WriteAllText(filePath, "CORRUPTED_DATA");
                Assert.IsTrue(SaveSystem.TryLoadFromFile(filePath, out PerceptronSaveSnapshot recovered));
                Assert.AreEqual("AldeaBrisa", recovered.ActiveIslandScene);
            }
            finally
            {
                if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
            }
        }
    }
}
