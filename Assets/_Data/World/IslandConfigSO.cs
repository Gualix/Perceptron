using UnityEngine;

namespace Perceptron.Data.World
{
    public enum IslandBiome
    {
        Meadow = 0,
        ScienceHub = 1,
        DataForest = 2,
        VectorMountains = 3,
        GlacialValley = 4,
        ThermalIsland = 5,
        SynapticIsland = 6,
        NoiseZone = 7
    }

    public enum IslandSizePreset
    {
        Small = 0,
        Medium = 1,
        Large = 2
    }

    /// <summary>
    /// Data-driven configuration for any floating island in the Synthetic Archipelago (foundation for Island Builder).
    /// </summary>
    [CreateAssetMenu(menuName = "Perceptron/Island Config", fileName = "Island_New")]
    public sealed class IslandConfigSO : ScriptableObject
    {
        public string islandId = "plaza_de_la_ciencia";
        public string displayNameSpanish = "PLAZA DE LA CIENCIA";
        public string sceneName = "PlazaDeLaCiencia";
        public IslandSizePreset sizePreset = IslandSizePreset.Large;
        public IslandBiome biome = IslandBiome.ScienceHub;
        [Range(3f, 14f)] public float cliffDepthMeters = 10.65f;
        [Range(5f, 14f)] public float islandRadiusMeters = 9.45f;

        [Header("Cardinal Connections")]
        public bool connectNorth;
        public bool connectSouth;
        public bool connectEast;
        public bool connectWest;

        public string restorationFlagId = "island_restored_plaza";
    }
}
