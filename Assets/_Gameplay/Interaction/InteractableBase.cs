using UnityEngine;

namespace Perceptron.Gameplay.Interaction
{
    public abstract class InteractableBase : MonoBehaviour, IInteractable
    {
        [Header("Interaction")]
        [SerializeField] protected string interactionLabel = "[A] Interactuar";
        [SerializeField] protected float interactRadius = 2.8f;
        [SerializeField] protected float promptHeightOffset = 2.2f;

        public virtual bool CanInteract(PlayerContext player) => isActiveAndEnabled;
        public virtual string GetInteractionLabel() => interactionLabel;
        public virtual Vector3 GetPromptWorldPosition() => transform.position + Vector3.up * promptHeightOffset;
        public virtual float GetInteractRadius() => interactRadius;
        public abstract void Interact(PlayerContext player);
    }
}
