using NUnit.Framework;
using Perceptron.Core.Agents;
using Perceptron.Core.Challenges;

namespace Perceptron.Tests.EditMode
{
    public sealed class AgentAndChallengeTests
    {
        [Test]
        public void AgentCollection_SupportsAll8Agents_ThreeStages_AndSingleActiveFollower()
        {
            var col = new AgentCollection();
            Assert.AreEqual(8, col.All.Count);
            Assert.AreEqual(0, col.AcquiredCount);
            Assert.IsNull(col.GetActiveFollower());

            Assert.IsTrue(col.AcquireAgent(AgentId.Nimbo, setAsFollower: true));
            Assert.AreEqual(1, col.AcquiredCount);
            Assert.AreEqual(AgentId.Nimbo, col.GetActiveFollower().Id);
            Assert.AreEqual(AgentStage.Nucleus, col.Get(AgentId.Nimbo).Stage);

            bool evolvedSpecialist = col.Get(AgentId.Nimbo).AddProgress(100, 50);
            Assert.IsTrue(evolvedSpecialist);
            Assert.AreEqual(AgentStage.Specialist, col.Get(AgentId.Nimbo).Stage);

            bool evolvedMaster = col.Get(AgentId.Nimbo).AddProgress(200, 120);
            Assert.IsTrue(evolvedMaster);
            Assert.AreEqual(AgentStage.Master, col.Get(AgentId.Nimbo).Stage);

            col.AcquireAgent(AgentId.Vector, setAsFollower: true);
            Assert.AreEqual(AgentId.Vector, col.GetActiveFollower().Id);
            Assert.AreEqual(AgentLifecycleState.Available, col.Get(AgentId.Nimbo).LifecycleState);
        }

        [Test]
        public void NimboCrystalChallenge_EvaluatesCleanDataset_FalsePositives_AndMissedTargets()
        {
            CrystalClassificationChallenge ch = CrystalClassificationChallenge.CreateDefaultNimboChallenge();

            // Exact clean orange crystals: 1, 3, 5, 6
            ChallengeEvaluationResult pass = ch.Evaluate(new[] { 1, 3, 5, 6 });
            Assert.IsTrue(pass.Passed);
            Assert.AreEqual(4, pass.TruePositives);
            Assert.AreEqual(0, pass.FalsePositives);
            Assert.AreEqual(0, pass.MissedTargets);
            Assert.Greater(pass.AffinityReward, 0);

            // Includes noise crystal #2 (Blue)
            ChallengeEvaluationResult noisy = ch.Evaluate(new[] { 1, 2, 3, 5, 6 });
            Assert.IsFalse(noisy.Passed);
            Assert.AreEqual(1, noisy.FalsePositives);

            // Missing crystal #6
            ChallengeEvaluationResult incomplete = ch.Evaluate(new[] { 1, 3, 5 });
            Assert.IsFalse(incomplete.Passed);
            Assert.AreEqual(1, incomplete.MissedTargets);
        }
    }
}
