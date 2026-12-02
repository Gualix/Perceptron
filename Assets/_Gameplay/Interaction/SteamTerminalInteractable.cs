using Perceptron.Core.Agents;
using Perceptron.Core.Quests;
using Perceptron.Data.Challenges;
using Perceptron.Gameplay.Session;
using UnityEngine;

namespace Perceptron.Gameplay.Interaction
{
    /// <summary>
    /// Interactive STEAM terminal in Aldea Brisa (and Lab practice stations):
    /// - Guides Mito to Dra. Luma / Nimbo if Nimbo is not yet rescued.
    /// - Opens the focus-navigable Crystal Classification Challenge when Nimbo is acquired.
    /// - Switches screen visual material from amber warning to stable cyan hologram once restored.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SteamTerminalInteractable : InteractableBase
    {
        [SerializeField] private ChallengeDefinitionSO challengeDefinition;
        [SerializeField] private Renderer screenRenderer;
        [SerializeField] private Material brokenScreenMaterial;
        [SerializeField] private Material restoredScreenMaterial;
        [SerializeField] private bool isPracticeStation;

        private PerceptronGameSession _session;

        public void Configure(
            ChallengeDefinitionSO challenge,
            Renderer screen,
            Material brokenMat,
            Material restoredMat,
            bool practiceMode = false,
            float radius = 2.6f,
            float promptHeight = 2.25f)
        {
            challengeDefinition = challenge;
            screenRenderer = screen;
            brokenScreenMaterial = brokenMat;
            restoredScreenMaterial = restoredMat;
            isPracticeStation = practiceMode;
            interactRadius = radius;
            promptHeightOffset = promptHeight;
            interactionLabel = practiceMode ? "[A] Simulador de Clasificación" : "[A] Revisar Terminal de Datos";
        }

        private void Start()
        {
            _session = PerceptronGameSession.EnsureExists();
            RefreshVisualState();
            if (_session != null) _session.OnStateChanged += RefreshVisualState;
        }

        private void OnDestroy()
        {
            if (_session != null) _session.OnStateChanged -= RefreshVisualState;
        }

        public override string GetInteractionLabel()
        {
            if (isPracticeStation) return "[A] Simulador de Clasificación";
            if (_session == null) return interactionLabel;

            string flagId = GetCompletionFlagId();
            if (_session.Flags.HasFlag(flagId))
            {
                return "[A] Terminal Restaurada (Practicar)";
            }

            return _session.Agents.Get(AgentId.Nimbo).IsAcquired
                ? "[A] Reparar Terminal con Nimbo"
                : "[A] Revisar Terminal Apagada";
        }

        public override void Interact(PlayerContext player)
        {
            if (player?.Session == null) return;

            if (!isPracticeStation)
            {
                player.Session.Flags.SetFlag(ActOneFlags.CheckedBrokenTerminal);
            }

            bool hasNimbo = player.Session.Agents.Get(AgentId.Nimbo).IsAcquired;
            if (!hasNimbo)
            {
                player.Session.NotifyChanged();
                player.ShowDialogue?.Invoke("TERMINAL DE ALDEA BRISA", new[]
                {
                    "Estado: SEÑAL INTERMITENTE. Los cristales de datos locales contienen ruido tras la tormenta.",
                    "Habla con la Dra. Luma o busca la señal naranja de Nimbo junto a los árboles del oeste para filtrarlos."
                });
                return;
            }

            if (player.OpenCrystalChallenge != null)
            {
                player.OpenCrystalChallenge.Invoke(challengeDefinition, () =>
                {
                    RefreshVisualState();
                    if (player.PlayerTransform != null)
                    {
                        player.Session.SaveToDisk(gameObject.scene.name, player.PlayerTransform.localPosition);
                    }
                });
            }
        }

        public void RefreshVisualState()
        {
            if (screenRenderer == null) return;
            bool restored = isPracticeStation || (_session != null && _session.Flags.HasFlag(GetCompletionFlagId()));
            Material targetMat = restored ? restoredScreenMaterial : brokenScreenMaterial;
            if (targetMat != null) screenRenderer.sharedMaterial = targetMat;
        }

        private string GetCompletionFlagId()
        {
            return challengeDefinition != null && !string.IsNullOrWhiteSpace(challengeDefinition.completionFlagId)
                ? challengeDefinition.completionFlagId
                : ActOneFlags.TerminalRestored;
        }
    }
}
