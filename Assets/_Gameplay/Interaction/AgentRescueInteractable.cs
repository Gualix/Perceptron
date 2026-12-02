using Perceptron.Core.Agents;
using Perceptron.Gameplay.Session;
using UnityEngine;

namespace Perceptron.Gameplay.Interaction
{
    /// <summary>
    /// Allows Mito to rescue/acquire a Synthetic Agent (e.g. Nimbo in Aldea Brisa) and start companion following.
    /// Automatically hides itself on scene load if the Agent was already acquired in a saved session.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AgentRescueInteractable : InteractableBase
    {
        [SerializeField] private AgentId agentId = AgentId.Nimbo;
        [SerializeField] private string agentDisplayName = "NIMBO";
        [SerializeField] private string[] rescuePages =
        {
            "¡Bip-bup! Mis cristales de datos estaban mezclados por la Tormenta de Ruido.",
            "¡Gracias, Mito! Ahora te acompañaré por el Archipiélago Sintético. Pulsa [Gatillo Der.] para escanear datos cercanos."
        };
        [SerializeField] private string[] alreadyFollowingPages =
        {
            "¡Nimbo gira alegremente a tu alrededor! Pulsa [X] para revisar tus Agentes."
        };

        private PerceptronGameSession _session;

        public void Configure(AgentId id, string displayName, string promptText, string[] onRescue, float radius = 2.5f)
        {
            agentId = id;
            agentDisplayName = displayName;
            interactionLabel = promptText;
            rescuePages = onRescue;
            interactRadius = radius;
            promptHeightOffset = 1.9f;
        }

        private void Start()
        {
            _session = PerceptronGameSession.EnsureExists();
            RefreshPickupVisibility();
            if (_session != null) _session.OnStateChanged += RefreshPickupVisibility;
        }

        private void OnDestroy()
        {
            if (_session != null) _session.OnStateChanged -= RefreshPickupVisibility;
        }

        private void RefreshPickupVisibility()
        {
            if (_session != null && _session.Agents.Get(agentId).IsAcquired && gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        public override void Interact(PlayerContext player)
        {
            if (player?.Session == null) return;
            bool newlyAcquired = player.Session.Agents.AcquireAgent(agentId, setAsFollower: true);
            if (newlyAcquired)
            {
                player.Session.Agents.Get(agentId).AddProgress(10, 5);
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
