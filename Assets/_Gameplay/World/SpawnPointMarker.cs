using UnityEngine;

namespace Perceptron.Gameplay.World
{
    [DisallowMultipleComponent]
    public sealed class SpawnPointMarker : MonoBehaviour
    {
        public const string DefaultSpawnId = "default";

        [SerializeField] private string spawnId = DefaultSpawnId;
        [SerializeField] private float facingYawDegrees;

        public string SpawnId => string.IsNullOrWhiteSpace(spawnId) ? DefaultSpawnId : spawnId;
        public float FacingYawDegrees => facingYawDegrees;

        public void Configure(string id, float yawDegrees = 0f)
        {
            spawnId = string.IsNullOrWhiteSpace(id) ? DefaultSpawnId : id;
            facingYawDegrees = yawDegrees;
        }
    }
}
