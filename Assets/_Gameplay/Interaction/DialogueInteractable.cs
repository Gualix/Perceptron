using UnityEngine;

namespace Perceptron.Gameplay.Interaction
{
    /// <summary>
    /// Interactive NPC, building, or scientific exhibit displaying Spanish dialogue and setting StoryFlags.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DialogueInteractable : InteractableBase
    {
        [SerializeField] private string speakerTitle = "ESTACIÓN";
        [SerializeField] private string[] defaultPages = { "..." };
        [SerializeField] private string setFlagOnInteract;
        [SerializeField] private string conditionalFlagId;
        [SerializeField] private string[] conditionalPages;
        [SerializeField] private string oneTimeRewardItemId;
        [SerializeField] private int oneTimeRewardQuantity = 1;

        public void Configure(
            string title,
            string promptText,
            string[] pages,
            string flagToSet = null,
            string requiredFlag = null,
            string[] altPages = null,
            float radius = 2.8f,
            float promptHeight = 2.4f,
            string rewardItemId = null,
            int rewardQty = 1)
        {
            speakerTitle = title;
            interactionLabel = promptText;
            defaultPages = pages;
            setFlagOnInteract = flagToSet;
            conditionalFlagId = requiredFlag;
            conditionalPages = altPages;
            interactRadius = radius;
            promptHeightOffset = promptHeight;
            oneTimeRewardItemId = rewardItemId;
            oneTimeRewardQuantity = rewardQty;
        }

        public override void Interact(PlayerContext player)
        {
            string[] pages = defaultPages;
            if (player?.Session != null &&
                !string.IsNullOrWhiteSpace(conditionalFlagId) &&
                conditionalPages != null && conditionalPages.Length > 0 &&
                player.Session.Flags.HasFlag(conditionalFlagId))
            {
                pages = conditionalPages;
            }

            if (player?.Session != null && !string.IsNullOrWhiteSpace(setFlagOnInteract))
            {
                bool wasNewFlag = player.Session.Flags.SetFlag(setFlagOnInteract);
                if (wasNewFlag && !string.IsNullOrWhiteSpace(oneTimeRewardItemId) && oneTimeRewardQuantity > 0)
                {
                    player.Session.Inventory.AddItem(oneTimeRewardItemId, oneTimeRewardQuantity);
                }
                player.Session.NotifyChanged();
            }

            player?.ShowDialogue?.Invoke(speakerTitle, pages);
        }
    }
}
