using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Perceptron.XR
{
    /// <summary>
    /// PC/Editor preview camera simulator (active ONLY when no XR headset is connected).
    /// On Meta Quest hardware, never overrides 6DoF head tracking; only honors manual Recenter.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DesktopDioramaSimulator : MonoBehaviour
    {
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private PerceptronInputReader inputReader;
        [SerializeField] private float minDistance = 2.0f;
        [SerializeField] private float maxDistance = 32.0f;

        private Vector3 _focus;
        private float _pitch = 35f;
        private float _yaw;
        private float _distance = 24f;

        public void ConfigureReferences(Transform pivot, PerceptronInputReader reader)
        {
            cameraPivot = pivot;
            inputReader = reader;
        }

        public void ApplyFraming(Vector3 focus, float pitch, float yaw, float distance)
        {
            _focus = focus;
            _pitch = Mathf.Clamp(pitch, 20f, 65f);
            _yaw = yaw;
            _distance = Mathf.Clamp(distance, minDistance, maxDistance);

            if (!IsRunningOnXrHardware())
            {
                ApplyPose();
            }
        }

        private void LateUpdate()
        {
            if (IsRunningOnXrHardware())
            {
                if (inputReader != null && inputReader.RecenterPressedThisFrame)
                {
                    OVRManager.display?.RecenterPose();
                }
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                bool dirty = false;
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    if (d.sqrMagnitude > 0.0001f)
                    {
                        _yaw += d.x * 0.22f;
                        _pitch = Mathf.Clamp(_pitch - d.y * 0.22f, 20f, 65f);
                        dirty = true;
                    }
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    _distance = Mathf.Clamp(_distance - scroll * 0.01f, minDistance, maxDistance);
                    dirty = true;
                }
                if (dirty) ApplyPose();
            }
        }

        private void ApplyPose()
        {
            if (cameraPivot == null)
            {
                OVRCameraRig rig = GetComponent<OVRCameraRig>();
                cameraPivot = rig != null && rig.centerEyeAnchor != null ? rig.centerEyeAnchor : transform;
            }
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            cameraPivot.SetPositionAndRotation(_focus + rot * new Vector3(0f, 0f, -_distance), rot);
        }

        private static bool IsRunningOnXrHardware()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return true;
#else
            return XRSettings.isDeviceActive || OVRManager.isHmdPresent;
#endif
        }
    }
}
