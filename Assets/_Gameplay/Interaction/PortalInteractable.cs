using UnityEngine;

namespace Perceptron.Gameplay.Interaction
{
    /// <summary>
    /// Portal connecting two independent floating islands via AdditiveIslandLoader.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PortalInteractable : InteractableBase
    {
        [SerializeField] private string targetSceneName;
        [SerializeField] private string targetSceneAssetPath;
        [SerializeField] private string targetSpawnId = "default";

        public string TargetSceneName => targetSceneName;

        public void Configure(string promptText, string sceneName, string sceneAssetPath, string spawnId = "default", float radius = 2.8f, float promptHeight = 2.6f)
        {
            interactionLabel = promptText;
            targetSceneName = sceneName;
            targetSceneAssetPath = sceneAssetPath;
            targetSpawnId = spawnId;
            interactRadius = radius;
            promptHeightOffset = promptHeight;
        }

        public override void Interact(PlayerContext player)
        {
            player?.RequestIslandTravel?.Invoke(targetSceneName, targetSceneAssetPath, targetSpawnId);
        }
    }
}
