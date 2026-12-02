using UnityEngine;
using UnityEngine.XR;

namespace Perceptron.XR
{
    /// <summary>
    /// Defines the comfortable elevated 3/4 VR diorama vantage point (35-45 deg) for each floating island.
    /// Never tilts or rotates the player's VR head artificially (natural 6DoF tracking).
    /// Supports smooth Right-Stick zoom within clamped bounds and Skybox vs Solid backdrop switching.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DioramaCameraRig : MonoBehaviour
    {
        public const float MinPitchDegrees = 35f;
        public const float MaxPitchDegrees = 45f;
        public const float AssumedEyeHeightMeters = 1.55f;

        [Header("Diorama Framing")]
        [SerializeField] private Vector3 focusPoint = new Vector3(0f, -2.35f, 0f);
        [SerializeField, Range(MinPitchDegrees, MaxPitchDegrees)] private float pitchDegrees = 35f;
        [SerializeField] private float yawDegrees = 0f;
        [SerializeField, Range(2.0f, 32.0f)] private float defaultDistanceMeters = 26.5f;

        [Header("Zoom Limits")]
        [SerializeField, Range(2.0f, 24.0f)] private float minZoomDistanceMeters = 10.5f;
        [SerializeField, Range(4.0f, 32.0f)] private float maxZoomDistanceMeters = 30.0f;

        [Header("Sky / Backdrop")]
        [SerializeField] private bool useSolidBackdrop;
        [SerializeField] private Color solidBackdropColor = new Color(0.027f, 0.047f, 0.075f, 1f);

        private OVRCameraRig _cachedRig;
        private DesktopDioramaSimulator _cachedSim;
        private float _currentDistance;
        private bool _initialized;

        public Vector3 FocusPoint => focusPoint;
        public float PitchDegrees => pitchDegrees;
        public float YawDegrees => yawDegrees;
        public float DefaultDistanceMeters => defaultDistanceMeters;
        public float MinZoomDistanceMeters => minZoomDistanceMeters;
        public float MaxZoomDistanceMeters => maxZoomDistanceMeters;
        public float CurrentDistanceMeters => _initialized ? _currentDistance : defaultDistanceMeters;
        public bool UseSolidBackdrop => useSolidBackdrop;
        public Color SolidBackdropColor => solidBackdropColor;

        public void Configure(Vector3 focus, float pitch, float yaw, float distance, float minZoom, float maxZoom, bool solidBg = false, Color? bgColor = null)
        {
            focusPoint = focus;
            pitchDegrees = Mathf.Clamp(pitch, MinPitchDegrees, MaxPitchDegrees);
            yawDegrees = yaw;
            minZoomDistanceMeters = Mathf.Clamp(minZoom, 2.0f, 24.0f);
            maxZoomDistanceMeters = Mathf.Clamp(maxZoom, minZoomDistanceMeters, 32.0f);
            defaultDistanceMeters = Mathf.Clamp(distance, minZoomDistanceMeters, maxZoomDistanceMeters);
            useSolidBackdrop = solidBg;
            if (bgColor.HasValue) solidBackdropColor = bgColor.Value;
        }

        public Vector3 ComputeRigOriginPosition(float distanceOverride = -1f)
        {
            float dist = distanceOverride > 0f ? distanceOverride : defaultDistanceMeters;
            Quaternion rot = Quaternion.Euler(pitchDegrees, yawDegrees, 0f);
            Vector3 eyePos = focusPoint + (rot * new Vector3(0f, 0f, -dist));
            return new Vector3(eyePos.x, eyePos.y - AssumedEyeHeightMeters, eyePos.z);
        }

        public bool TryApplyToPersistentRig()
        {
            OVRCameraRig rig = ResolveRig();
            if (rig == null) return false;

            _currentDistance = defaultDistanceMeters;
            _initialized = true;

            if (IsRunningOnXrHardware())
            {
                rig.transform.SetPositionAndRotation(ComputeRigOriginPosition(_currentDistance), Quaternion.Euler(0f, yawDegrees, 0f));
            }
            else
            {
                rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (_cachedSim != null)
                {
                    _cachedSim.ApplyFraming(focusPoint, pitchDegrees, yawDegrees, _currentDistance);
                }
            }

            ApplyBackdropToRigCameras(rig, useSolidBackdrop, solidBackdropColor);
            return true;
        }

        public bool ApplyZoomDistance(float targetDistanceMeters)
        {
            float clamped = Mathf.Clamp(targetDistanceMeters, minZoomDistanceMeters, maxZoomDistanceMeters);
            _currentDistance = clamped;
            _initialized = true;

            OVRCameraRig rig = ResolveRig();
            if (rig == null) return false;

            if (IsRunningOnXrHardware())
            {
                rig.transform.position = ComputeRigOriginPosition(_currentDistance);
            }
            else if (_cachedSim != null)
            {
                _cachedSim.ApplyFraming(focusPoint, pitchDegrees, yawDegrees, _currentDistance);
            }
            return true;
        }

        public static bool TryGetCenterEyePose(out Vector3 worldPos, out Quaternion worldRot)
        {
            OVRCameraRig rig = FindAnyObjectByType<OVRCameraRig>();
            if (rig != null && rig.centerEyeAnchor != null)
            {
                worldPos = rig.centerEyeAnchor.position;
                worldRot = rig.centerEyeAnchor.rotation;
                return true;
            }
            Camera main = Camera.main;
            if (main != null)
            {
                worldPos = main.transform.position;
                worldRot = main.transform.rotation;
                return true;
            }
            worldPos = new Vector3(0f, AssumedEyeHeightMeters, 0f);
            worldRot = Quaternion.identity;
            return false;
        }

        private OVRCameraRig ResolveRig()
        {
            if (_cachedRig == null)
            {
                _cachedRig = FindAnyObjectByType<OVRCameraRig>();
                _cachedSim = _cachedRig != null ? _cachedRig.GetComponent<DesktopDioramaSimulator>() : null;
            }
            return _cachedRig;
        }

        private static void ApplyBackdropToRigCameras(OVRCameraRig rig, bool solid, Color color)
        {
            Camera[] cams = rig.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] == null) continue;
                cams[i].clearFlags = solid ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
                if (solid) cams[i].backgroundColor = color;
            }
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
