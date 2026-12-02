using Perceptron.Gameplay.Session;
using UnityEngine;

namespace Perceptron.Gameplay.Interaction
{
    /// <summary>
    /// Portal or building doorway connecting two independent scenes via AdditiveIslandLoader.
    /// Supports optional StoryFlag gating and live energy visual switching (e.g. Aldea Brisa north portal).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PortalInteractable : InteractableBase
    {
        [SerializeField] private string targetSceneName;
        [SerializeField] private string targetSceneAssetPath;
        [SerializeField] private string targetSpawnId = "default";

        [Header("Optional Progression Gate")]
        [SerializeField] private string requiredFlagId;
        [SerializeField] private string setFlagOnTravel;
        [SerializeField] private string lockedPromptLabel = "[A] Portal Inactivo";
        [SerializeField] private string lockedSpeakerTitle = "PORTAL DESINCRONIZADO";
        [SerializeField] private string[] lockedDialoguePages =
        {
            "El puente energético hacia la Plaza de la Ciencia aún no tiene señal limpia.",
            "Restaura primero la terminal central de Aldea Brisa junto a Nimbo para encender el portal."
        };
        [SerializeField] private Renderer portalEnergyRenderer;
        [SerializeField] private Material unlockedEnergyMaterial;
        [SerializeField] private Material lockedEnergyMaterial;
        [SerializeField] private GameObject[] activeWhenUnlockedObjects;

        private PerceptronGameSession _session;

        public string TargetSceneName => targetSceneName;
        public string TargetSpawnId => targetSpawnId;
        public string RequiredFlagId => requiredFlagId;

        public void Configure(
            string promptText,
            string sceneName,
            string sceneAssetPath,
            string spawnId = "default",
            float radius = 2.8f,
            float promptHeight = 2.6f,
            string gateFlagId = null,
            Renderer energyRenderer = null,
            Material activeMat = null,
            Material inactiveMat = null,
            string flagOnEnter = null,
            GameObject[] unlockedObjects = null)
        {
            interactionLabel = promptText;
            targetSceneName = sceneName;
            targetSceneAssetPath = sceneAssetPath;
            targetSpawnId = spawnId;
            interactRadius = radius;
            promptHeightOffset = promptHeight;
            requiredFlagId = gateFlagId;
            portalEnergyRenderer = energyRenderer;
            unlockedEnergyMaterial = activeMat;
            lockedEnergyMaterial = inactiveMat;
            setFlagOnTravel = flagOnEnter;
            activeWhenUnlockedObjects = unlockedObjects;
        }

        private void Start()
        {
            _session = PerceptronGameSession.EnsureExists();
            RefreshPortalVisuals();
            if (_session != null) _session.OnStateChanged += RefreshPortalVisuals;
        }

        private void OnDestroy()
        {
            if (_session != null) _session.OnStateChanged -= RefreshPortalVisuals;
        }

        public bool IsUnlocked(PerceptronGameSession session)
        {
            if (string.IsNullOrWhiteSpace(requiredFlagId)) return true;
            return session != null && session.Flags.HasFlag(requiredFlagId);
        }

        public override string GetInteractionLabel()
        {
            return IsUnlocked(_session) ? interactionLabel : lockedPromptLabel;
        }

        public override void Interact(PlayerContext player)
        {
            if (player == null) return;

            if (!IsUnlocked(player.Session))
            {
                player.ShowDialogue?.Invoke(lockedSpeakerTitle, lockedDialoguePages);
                return;
            }

            if (player.Session != null && !string.IsNullOrWhiteSpace(setFlagOnTravel))
            {
                player.Session.Flags.SetFlag(setFlagOnTravel);
                player.Session.NotifyChanged();
            }

            player.RequestIslandTravel?.Invoke(targetSceneName, targetSceneAssetPath, targetSpawnId);
        }

        public void RefreshPortalVisuals()
        {
            bool unlocked = IsUnlocked(_session);
            if (portalEnergyRenderer != null)
            {
                Material mat = unlocked ? unlockedEnergyMaterial : lockedEnergyMaterial;
                if (mat != null) portalEnergyRenderer.sharedMaterial = mat;
            }
            if (activeWhenUnlockedObjects != null)
            {
                for (int i = 0; i < activeWhenUnlockedObjects.Length; i++)
                {
                    if (activeWhenUnlockedObjects[i] != null)
                    {
                        activeWhenUnlockedObjects[i].SetActive(unlocked);
                    }
                }
            }
        }
    }
}
