using UnityEngine;

namespace Perceptron.Gameplay.World
{
    [DisallowMultipleComponent]
    public sealed class AmbientSpinner : MonoBehaviour
    {
        [SerializeField] private Vector3 degreesPerSecond = new Vector3(0f, 24f, 0f);

        public void Configure(Vector3 angularVel) => degreesPerSecond = angularVel;

        private void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
