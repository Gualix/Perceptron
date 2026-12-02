using System;
using Perceptron.Gameplay.Session;
using UnityEngine;

namespace Perceptron.Gameplay.Interaction
{
    public sealed class PlayerContext
    {
        public Transform PlayerTransform { get; }
        public PerceptronGameSession Session { get; }
        public Action<string, string[]> ShowDialogue { get; }
        public Action<string, string, string> RequestIslandTravel { get; }

        public PlayerContext(
            Transform playerTransform,
            PerceptronGameSession session,
            Action<string, string[]> showDialogue,
            Action<string, string, string> requestIslandTravel)
        {
            PlayerTransform = playerTransform;
            Session = session;
            ShowDialogue = showDialogue;
            RequestIslandTravel = requestIslandTravel;
        }
    }

    /// <summary>
    /// Unified interaction contract from Perceptron Master Plan p.15.
    /// </summary>
    public interface IInteractable
    {
        bool CanInteract(PlayerContext player);
        string GetInteractionLabel();
        Vector3 GetPromptWorldPosition();
        float GetInteractRadius();
        void Interact(PlayerContext player);
    }
}
