using UnityEngine;

namespace Perceptron.Gameplay.World
{
    [DisallowMultipleComponent]
    public sealed class FloatingCloudDrift : MonoBehaviour
    {
        [SerializeField] private float verticalAmplitude = 0.24f;
        [SerializeField] private float verticalSpeed = 0.62f;
        [SerializeField] private float horizontalAmplitude = 0.16f;
        [SerializeField] private float horizontalSpeed = 0.26f;
        [SerializeField] private float phaseOffset;

        private Vector3 _baseLocalPos;
        private bool _ready;

        public void Configure(float vAmp, float vSpeed, float hAmp, float hSpeed, float phase)
        {
            verticalAmplitude = vAmp;
            verticalSpeed = vSpeed;
            horizontalAmplitude = hAmp;
            horizontalSpeed = hSpeed;
            phaseOffset = phase;
        }

        private void Awake() { _baseLocalPos = transform.localPosition; _ready = true; }

        private void Update()
        {
            if (!_ready) { _baseLocalPos = transform.localPosition; _ready = true; }
            float t = Time.time;
            transform.localPosition = new Vector3(
                _baseLocalPos.x + Mathf.Cos(t * horizontalSpeed + phaseOffset * 1.37f) * horizontalAmplitude,
                _baseLocalPos.y + Mathf.Sin(t * verticalSpeed + phaseOffset) * verticalAmplitude,
                _baseLocalPos.z);
        }
    }
}
