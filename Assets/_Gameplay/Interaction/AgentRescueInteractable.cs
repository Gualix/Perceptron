using Perceptron.Core.Agents;
using UnityEngine;

namespace Perceptron.Gameplay.Interaction
{
    /// <summary>
    /// Allows Mito to rescue/acquire a Synthetic Agent (e.g. Nimbo in Aldea Brisa) and start companion following.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AgentRescueInteractable : InteractableBase
    {
        [SerializeField] private AgentId agentId = AgentId.Nimbo;
        [SerializeField] private string agentDisplayName = "NIMBO";
        [SerializeField] private string[] rescuePages =
        {
            "¡Bip-bup! Mis cristales de datos estaban mezclados por la Tormenta de Ruido.",
            "¡Gracias, Mito! Ahora te acompañaré por el Archipiélago Sintético."
        };
        [SerializeField] private string[] alreadyFollowingPages =
        {
            "¡Nimbo gira alegremente a tu alrededor! Pulsa [X] para revisar tus Agentes."
        };

        public void Configure(AgentId id, string displayName, string promptText, string[] onRescue, float radius = 2.5f)
        {
            agentId = id;
            agentDisplayName = displayName;
            interactionLabel = promptText;
            rescuePages = onRescue;
            interactRadius = radius;
            promptHeightOffset = 1.9f;
        }

        public override void Interact(PlayerContext player)
        {
            if (player?.Session == null) return;
            bool newlyAcquired = player.Session.Agents.AcquireAgent(agentId, setAsFollower: true);
            if (newlyAcquired)
            {
                player.Session.Flags.SetFlag($"agent_acquired_{agentId}");
                player.Session.NotifyChanged();
                player.ShowDialogue?.Invoke(agentDisplayName, rescuePages);
                gameObject.SetActive(false);
            }
            else
            {
                player.ShowDialogue?.Invoke(agentDisplayName, alreadyFollowingPages);
            }
        }
    }
}
