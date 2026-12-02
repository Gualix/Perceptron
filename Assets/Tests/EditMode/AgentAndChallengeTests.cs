using NUnit.Framework;
using Perceptron.Core.Agents;
using Perceptron.Core.Challenges;
using Perceptron.Core.Quests;
using Perceptron.Core.State;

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

        [Test]
        public void CrystalChallengeSession_NavigatesFocus_AndGrantsIdempotentRewards()
        {
            var session = new CrystalChallengeSession(CrystalClassificationChallenge.CreateDefaultNimboChallenge());
            var flags = new StoryFlagStore();
            var inv = new InventoryStore();
            var agents = new AgentCollection();
            agents.AcquireAgent(AgentId.Nimbo, setAsFollower: true);

            // Slots 0, 2, 4, 5 correspond to sample indices 1, 3, 5, 6 (Orange)
            Assert.AreEqual(0, session.CursorSlot);
            session.ToggleCrystalSlot(session.CursorSlot); // Slot 0 (#1)
            session.MoveCursor(1, 0); // Slot 1 (#2 Blue)
            session.MoveCursor(1, 0); // Slot 2 (#3 Orange)
            session.ToggleCrystalSlot(session.CursorSlot);
            session.MoveCursor(2, 0); // Slot 4 (#5 Orange)
            session.ToggleCrystalSlot(session.CursorSlot);
            session.MoveCursor(1, 0); // Slot 5 (#6 Orange)
            session.ToggleCrystalSlot(session.CursorSlot);
            Assert.AreEqual(4, session.SelectedCount);

            // Move down to action row -> Clear (slot 7), then left -> Evaluate (slot 6)
            session.MoveCursor(0, -1);
            Assert.AreEqual(CrystalChallengeSession.ClearActionSlot, session.CursorSlot);
            session.MoveCursor(-1, 0);
            Assert.AreEqual(CrystalChallengeSession.EvaluateActionSlot, session.CursorSlot);

            ChallengeEvaluationResult first = session.SubmitAndApplyRewards(
                flags, inv, agents, AgentId.Nimbo, ActOneFlags.TerminalRestored, 40, 25, out bool firstTime, out _);

            Assert.IsTrue(first.Passed);
            Assert.IsTrue(firstTime);
            Assert.IsTrue(flags.HasFlag(ActOneFlags.TerminalRestored));
            Assert.AreEqual(40, agents.Get(AgentId.Nimbo).Affinity);
            Assert.AreEqual(25, agents.Get(AgentId.Nimbo).Experience);
            Assert.AreEqual(4, inv.GetQuantity("cristal_naranja"));
            Assert.AreEqual(1, inv.GetQuantity("cert_datos_basico"));

            // Second submission (practice replay) must NOT duplicate affinity or items
            ChallengeEvaluationResult replay = session.SubmitAndApplyRewards(
                flags, inv, agents, AgentId.Nimbo, ActOneFlags.TerminalRestored, 40, 25, out bool secondFirstTime, out _);

            Assert.IsTrue(replay.Passed);
            Assert.IsFalse(secondFirstTime);
            Assert.AreEqual(40, agents.Get(AgentId.Nimbo).Affinity);
            Assert.AreEqual(4, inv.GetQuantity("cristal_naranja"));
        }

        [Test]
        public void ActOneQuestEvaluator_AdvancesCleanly_AndHandlesOutOfOrderNimboRescue()
        {
            var flags = new StoryFlagStore();
            var agents = new AgentCollection();

            Assert.AreEqual(ActOneStep.CheckBrokenTerminal, ActOneQuestEvaluator.EvaluateStep(flags, agents));
            Assert.IsFalse(ActOneQuestEvaluator.IsAldeaPortalUnlocked(flags));

            flags.SetFlag(ActOneFlags.CheckedBrokenTerminal);
            Assert.AreEqual(ActOneStep.ConsultDraLuma, ActOneQuestEvaluator.EvaluateStep(flags, agents));

            flags.SetFlag(ActOneFlags.TalkedToLuma);
            Assert.AreEqual(ActOneStep.RescueNimbo, ActOneQuestEvaluator.EvaluateStep(flags, agents));

            agents.AcquireAgent(AgentId.Nimbo, setAsFollower: true);
            Assert.AreEqual(ActOneStep.RestoreAldeaTerminal, ActOneQuestEvaluator.EvaluateStep(flags, agents));

            flags.SetFlag(ActOneFlags.TerminalRestored);
            Assert.IsTrue(ActOneQuestEvaluator.IsAldeaPortalUnlocked(flags));
            Assert.AreEqual(ActOneStep.TravelToPlazaObservatory, ActOneQuestEvaluator.EvaluateStep(flags, agents));

            flags.SetFlag(ActOneFlags.ObservatoryInspected);
            Assert.AreEqual(ActOneStep.Completed, ActOneQuestEvaluator.EvaluateStep(flags, agents));

            // Out-of-order test: fresh player rescues Nimbo immediately without talking to Luma
            var outOfOrderFlags = new StoryFlagStore();
            var outOfOrderAgents = new AgentCollection();
            outOfOrderAgents.AcquireAgent(AgentId.Nimbo);
            Assert.AreEqual(ActOneStep.RestoreAldeaTerminal, ActOneQuestEvaluator.EvaluateStep(outOfOrderFlags, outOfOrderAgents));
        }

        [Test]
        public void AgentCatalog_AndInventoryCatalog_ExposeCompleteSpanishMetadata()
        {
            Assert.AreEqual(8, AgentCatalog.All.Count);
            Assert.AreEqual("Nimbo", AgentCatalog.GetInfo(AgentId.Nimbo).Name);
            Assert.AreEqual("Nodo", AgentCatalog.GetInfo(AgentId.Nodo).Name);
            Assert.AreEqual("Especialista", AgentCatalog.GetStageSpanish(AgentStage.Specialist));
            Assert.AreEqual("Cristal de Datos Naranja", InventoryCatalog.Describe("cristal_naranja").DisplayNameSpanish);
        }
    }
}
