using System;
using System.Collections.Generic;
using Perceptron.Data.Challenges;
using Perceptron.Gameplay.Agents;
using Perceptron.Gameplay.Interaction;
using Perceptron.Gameplay.Session;
using Perceptron.Gameplay.UI;
using Perceptron.Gameplay.World;
using Perceptron.XR;
using UnityEngine;
using UnityEngine.UI;

namespace Perceptron.Gameplay.Player
{
    /// <summary>
    /// XR-independent 3rd-person controller for Mito on floating-island dioramas:
    /// - Left Stick / WASD: 8-direction movement with capsule collision sliding + exact 2D polygon island clamping.
    /// - Right Stick Left/Right (Q/E): smooth +-90 deg diorama rotation (with Physics.SyncTransforms).
    /// - Right Stick Up/Down (+/-): comfortable clamped diorama zoom along the 3/4 viewing ray.
    /// - Unified IInteractable discovery + auto-scaled World-Space [A] prompt + WorldSpaceDialoguePanel.
    /// Zero GC allocations per frame during exploration.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MitoPlayerController : MonoBehaviour
    {
        private const float CapsuleBottomOffset = 0.25f;
        private const float CapsuleTopOffset = 1.15f;
        private const float CollisionSkinWidth = 0.03f;

        [Header("Scene References")]
        [SerializeField] private DioramaCameraRig cameraRigAnchor;
        [SerializeField] private IslandWalkableBounds walkableBounds;
        [SerializeField] private Transform dioramaWorldRoot;
        [SerializeField] private Transform mitoAvatarTransform;
        [SerializeField] private Animator mitoAnimator;

        [Header("Movement & Diorama Tuning")]
        [SerializeField] private float moveSpeedMetersPerSec = 3.4f;
        [SerializeField] private float collisionRadius = 0.34f;
        [SerializeField] private float zoomSpeedMetersPerSec = 10.0f;

        private readonly List<IInteractable> _interactables = new List<IInteractable>(24);
        private IPerceptronInputSource _input;
        private PerceptronGameSession _session;
        private AdditiveIslandLoader _islandLoader;
        private WorldSpaceDialoguePanel _dialoguePanel;
        private WorldSpaceCrystalChallengePanel _crystalChallengePanel;
        private WorldSpaceAgentsMenuPanel _agentsMenuPanel;
        private WorldSpaceInventoryPanel _inventoryPanel;
        private AgentSkillController _agentSkillController;
        private PlayerContext _playerContext;

        private Canvas _promptCanvas;
        private Text _promptLabelText;
        private IInteractable _focusedInteractable;

        private bool _cameraApplied;
        private bool _spawnApplied;
        private float _worldTargetYaw;
        private float _turnCooldown;
        private float _targetZoomDistance;
        private bool _zoomInitialized;

        public void Configure(
            DioramaCameraRig anchor,
            IslandWalkableBounds bounds,
            Transform worldRoot,
            Transform mitoTransform)
        {
            cameraRigAnchor = anchor;
            walkableBounds = bounds;
            dioramaWorldRoot = worldRoot;
            mitoAvatarTransform = mitoTransform;
            if (mitoTransform != null) mitoAnimator = mitoTransform.GetComponentInChildren<Animator>();
            _worldTargetYaw = worldRoot != null ? worldRoot.eulerAngles.y : 0f;
        }

        private void Awake()
        {
            _dialoguePanel = gameObject.AddComponent<WorldSpaceDialoguePanel>();
            _crystalChallengePanel = gameObject.AddComponent<WorldSpaceCrystalChallengePanel>();
            _agentsMenuPanel = gameObject.AddComponent<WorldSpaceAgentsMenuPanel>();
            _inventoryPanel = gameObject.AddComponent<WorldSpaceInventoryPanel>();
            _agentSkillController = gameObject.AddComponent<AgentSkillController>();
            BuildPromptBadge();
        }

        private void Start()
        {
            _session = PerceptronGameSession.EnsureExists();
            _islandLoader = AdditiveIslandLoader.EnsureExists();

            if (mitoAvatarTransform != null && mitoAnimator == null)
            {
                mitoAnimator = mitoAvatarTransform.GetComponentInChildren<Animator>();
            }

            _agentSkillController.Initialize(mitoAvatarTransform, _session);

            _playerContext = new PlayerContext(
                mitoAvatarTransform,
                _session,
                ShowDialogue,
                RequestIslandTravel,
                OpenCrystalChallenge);

            CacheSceneInteractables();
            ApplyInitialSpawn();
            TryApplyCamera();
        }

        private void Update()
        {
            if (!_cameraApplied) TryApplyCamera();
            if (!_spawnApplied) ApplyInitialSpawn();
            if (_input == null) _input = FindAnyObjectByType<PerceptronInputReader>();
            if (_input == null || (_islandLoader != null && _islandLoader.IsTransitioning)) return;

            if (_input.RecenterPressedThisFrame && cameraRigAnchor != null)
            {
                cameraRigAnchor.TryApplyToPersistentRig();
                _targetZoomDistance = cameraRigAnchor.DefaultDistanceMeters;
                _zoomInitialized = true;
            }

            if (_crystalChallengePanel != null && _crystalChallengePanel.IsOpen)
            {
                SetPromptVisible(false);
                _crystalChallengePanel.HandleInput(
                    _input.MoveAxis,
                    _input.InteractPressedThisFrame,
                    _input.CancelPressedThisFrame,
                    Time.deltaTime);
                return;
            }

            if (_agentsMenuPanel != null && _agentsMenuPanel.IsOpen)
            {
                SetPromptVisible(false);
                _agentsMenuPanel.HandleInput(
                    _input.MoveAxis,
                    _input.InteractPressedThisFrame,
                    _input.CancelPressedThisFrame || _input.AgentsMenuPressedThisFrame,
                    Time.deltaTime);
                return;
            }

            if (_inventoryPanel != null && _inventoryPanel.IsOpen)
            {
                SetPromptVisible(false);
                _inventoryPanel.HandleInput(
                    _input.MoveAxis,
                    _input.InteractPressedThisFrame,
                    _input.CancelPressedThisFrame || _input.InventoryPressedThisFrame,
                    Time.deltaTime);
                return;
            }

            if (_dialoguePanel != null && _dialoguePanel.IsOpen)
            {
                SetPromptVisible(false);
                if (_input.InteractPressedThisFrame) _dialoguePanel.AdvanceOrClose();
                else if (_input.CancelPressedThisFrame) _dialoguePanel.Close();
                return;
            }

            if (_input.AgentsMenuPressedThisFrame)
            {
                StopMitoWalkAnim();
                _agentsMenuPanel?.Open(_session);
                return;
            }

            if (_input.InventoryPressedThisFrame)
            {
                StopMitoWalkAnim();
                _inventoryPanel?.Open(_session, SaveCurrentProgressSilent);
                return;
            }

            if (_input.AgentSkillPressedThisFrame && _agentSkillController != null)
            {
                _agentSkillController.TryTriggerActiveSkill(ShowDialogue);
                return;
            }

            if (_input.PausePressedThisFrame)
            {
                SaveCurrentProgressAndNotify();
                return;
            }

            UpdateDioramaRotationAndZoom();
            MoveMito();
            UpdateFocusedInteractable();

            if (_focusedInteractable != null && _input.InteractPressedThisFrame)
            {
                _focusedInteractable.Interact(_playerContext);
            }
        }

        private void TryApplyCamera()
        {
            if (cameraRigAnchor != null && cameraRigAnchor.TryApplyToPersistentRig())
            {
                _targetZoomDistance = cameraRigAnchor.DefaultDistanceMeters;
                _zoomInitialized = true;
                _cameraApplied = true;
            }
        }

        private void ApplyInitialSpawn()
        {
            if (mitoAvatarTransform == null) { _spawnApplied = true; return; }

            string requestedId = _islandLoader != null ? _islandLoader.ConsumePendingSpawnId() : SpawnPointMarker.DefaultSpawnId;
            SpawnPointMarker[] markers = FindObjectsByType<SpawnPointMarker>(FindObjectsSortMode.None);
            SpawnPointMarker chosen = null;
            for (int i = 0; i < markers.Length; i++)
            {
                if (markers[i] == null || markers[i].gameObject.scene != gameObject.scene) continue;
                if (markers[i].SpawnId == requestedId) { chosen = markers[i]; break; }
                if (chosen == null || markers[i].SpawnId == SpawnPointMarker.DefaultSpawnId) chosen = markers[i];
            }

            if (chosen != null)
            {
                mitoAvatarTransform.position = chosen.transform.position;
                mitoAvatarTransform.rotation = Quaternion.Euler(0f, chosen.FacingYawDegrees, 0f);
            }
            _spawnApplied = true;
        }

        private void UpdateDioramaRotationAndZoom()
        {
            float dt = Time.deltaTime;
            Vector2 stick = _input.DioramaControlAxis;

            if (dioramaWorldRoot != null)
            {
                if (_turnCooldown > 0f) _turnCooldown -= dt;
                if (_turnCooldown <= 0f && Mathf.Abs(stick.x) > 0.65f && Mathf.Abs(stick.x) > Mathf.Abs(stick.y))
                {
                    float step = stick.x > 0f ? -90f : 90f;
                    _worldTargetYaw = Mathf.Repeat(_worldTargetYaw + step, 360f);
                    _turnCooldown = 0.34f;
                }

                Quaternion prev = dioramaWorldRoot.rotation;
                Quaternion next = Quaternion.Slerp(prev, Quaternion.Euler(0f, _worldTargetYaw, 0f), 1f - Mathf.Exp(-12f * dt));
                dioramaWorldRoot.rotation = next;
                if (Quaternion.Angle(prev, next) > 0.01f) Physics.SyncTransforms();
            }

            if (cameraRigAnchor != null && _cameraApplied)
            {
                if (!_zoomInitialized)
                {
                    _targetZoomDistance = cameraRigAnchor.DefaultDistanceMeters;
                    _zoomInitialized = true;
                }

                if (Mathf.Abs(stick.y) > 0.22f && Mathf.Abs(stick.y) >= Mathf.Abs(stick.x))
                {
                    _targetZoomDistance = Mathf.Clamp(
                        _targetZoomDistance - stick.y * zoomSpeedMetersPerSec * dt,
                        cameraRigAnchor.MinZoomDistanceMeters,
                        cameraRigAnchor.MaxZoomDistanceMeters);
                }

                float currentDist = cameraRigAnchor.CurrentDistanceMeters;
                if (Mathf.Abs(_targetZoomDistance - currentDist) > 0.002f)
                {
                    float smoothed = Mathf.Lerp(currentDist, _targetZoomDistance, 1f - Mathf.Exp(-10f * dt));
                    cameraRigAnchor.ApplyZoomDistance(smoothed);
                }
            }
        }

        private void MoveMito()
        {
            if (mitoAvatarTransform == null) return;
            Vector2 stick = _input.MoveAxis;
            float dt = Time.deltaTime;
            if (stick.sqrMagnitude <= 0.01f || dt <= 0f)
            {
                if (mitoAnimator != null) mitoAnimator.SetFloat("Speed", 0f);
                return;
            }

            Vector3 moveDir = new Vector3(stick.x, 0f, stick.y);
            if (cameraRigAnchor != null && Mathf.Abs(cameraRigAnchor.YawDegrees) > 0.01f)
            {
                moveDir = Quaternion.Euler(0f, cameraRigAnchor.YawDegrees, 0f) * moveDir;
            }
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            Vector3 currentPos = mitoAvatarTransform.position;
            Vector3 safeDelta = ResolveCollisionSlide(currentPos, moveDir * (moveSpeedMetersPerSec * dt));
            Vector3 nextPos = currentPos + safeDelta;

            float groundY = walkableBounds != null ? walkableBounds.GroundY : 0f;
            Vector3 finalPos;
            if (dioramaWorldRoot != null)
            {
                Vector3 localNext = dioramaWorldRoot.InverseTransformPoint(nextPos);
                Vector2 clamped = walkableBounds != null
                    ? walkableBounds.ClampPointToWalkableXZ(new Vector2(localNext.x, localNext.z), out _)
                    : new Vector2(Mathf.Clamp(localNext.x, -9f, 9f), Mathf.Clamp(localNext.z, -9f, 9f));
                finalPos = dioramaWorldRoot.TransformPoint(new Vector3(clamped.x, groundY, clamped.y));
            }
            else
            {
                Vector2 clamped = walkableBounds != null
                    ? walkableBounds.ClampPointToWalkableXZ(new Vector2(nextPos.x, nextPos.z), out _)
                    : new Vector2(Mathf.Clamp(nextPos.x, -9f, 9f), Mathf.Clamp(nextPos.z, -9f, 9f));
                finalPos = new Vector3(clamped.x, groundY, clamped.y);
            }

            mitoAvatarTransform.position = finalPos;
            Vector3 faceDir = new Vector3(finalPos.x - currentPos.x, 0f, finalPos.z - currentPos.z);
            bool isMoving = faceDir.sqrMagnitude > 0.000001f;
            if (mitoAnimator != null) mitoAnimator.SetFloat("Speed", isMoving ? 1f : 0f);
            if (isMoving)
            {
                Quaternion targetRot = Quaternion.LookRotation(faceDir.normalized, Vector3.up);
                mitoAvatarTransform.rotation = Quaternion.Slerp(mitoAvatarTransform.rotation, targetRot, 1f - Mathf.Exp(-14f * dt));
            }
        }

        private Vector3 ResolveCollisionSlide(Vector3 groundPos, Vector3 deltaXZ)
        {
            float dist = deltaXZ.magnitude;
            if (dist < 0.0001f) return Vector3.zero;

            Vector3 dir = deltaXZ / dist;
            Vector3 p1 = new Vector3(groundPos.x, groundPos.y + CapsuleBottomOffset, groundPos.z);
            Vector3 p2 = new Vector3(groundPos.x, groundPos.y + CapsuleTopOffset, groundPos.z);

            if (!Physics.CapsuleCast(p1, p2, collisionRadius, dir, out RaycastHit hit, dist + CollisionSkinWidth, ~0, QueryTriggerInteraction.Ignore))
            {
                return deltaXZ;
            }

            float safeDist = Mathf.Max(0f, hit.distance - CollisionSkinWidth);
            Vector3 step1 = dir * safeDist;
            Vector3 rem = deltaXZ - step1;
            Vector3 n = new Vector3(hit.normal.x, 0f, hit.normal.z);
            if (n.sqrMagnitude < 0.0001f) return step1;
            n.Normalize();

            Vector3 slide = rem - Vector3.Dot(rem, n) * n;
            float slideDist = slide.magnitude;
            if (slideDist < 0.0001f) return step1;

            Vector3 slideDir = slide / slideDist;
            if (Physics.CapsuleCast(p1 + step1, p2 + step1, collisionRadius, slideDir, out RaycastHit hit2, slideDist + CollisionSkinWidth, ~0, QueryTriggerInteraction.Ignore))
            {
                return step1 + slideDir * Mathf.Max(0f, hit2.distance - CollisionSkinWidth);
            }
            return step1 + slide;
        }

        private void UpdateFocusedInteractable()
        {
            if (mitoAvatarTransform == null) return;
            Vector3 playerPos = mitoAvatarTransform.position;
            DioramaCameraRig.TryGetCenterEyePose(out Vector3 eyePos, out _);

            IInteractable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _interactables.Count; i++)
            {
                IInteractable c = _interactables[i];
                if (c == null || !c.CanInteract(_playerContext)) continue;
                MonoBehaviour mb = c as MonoBehaviour;
                if (mb == null || !mb.gameObject.activeInHierarchy) continue;

                Vector3 delta = mb.transform.position - playerPos;
                delta.y = 0f;
                float d = delta.magnitude;
                if (d <= c.GetInteractRadius() && d < bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }

            _focusedInteractable = best;
            if (_focusedInteractable != null && _promptCanvas != null)
            {
                _promptCanvas.gameObject.SetActive(true);
                _promptCanvas.transform.position = _focusedInteractable.GetPromptWorldPosition();
                Vector3 toCam = _promptCanvas.transform.position - eyePos;
                float camDist = toCam.magnitude;
                if (camDist > 0.0001f)
                {
                    _promptCanvas.transform.rotation = Quaternion.LookRotation(toCam / camDist, Vector3.up);
                    float scale = Mathf.Clamp(camDist * 0.00055f, 0.0055f, 0.0155f);
                    _promptCanvas.transform.localScale = Vector3.one * scale;
                }
                string label = _focusedInteractable.GetInteractionLabel();
                if (_promptLabelText.text != label) _promptLabelText.text = label;
            }
            else
            {
                SetPromptVisible(false);
            }
        }

        private void CacheSceneInteractables()
        {
            _interactables.Clear();
            InteractableBase[] found = FindObjectsByType<InteractableBase>(FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && found[i].gameObject.scene == gameObject.scene)
                {
                    _interactables.Add(found[i]);
                }
            }
        }

        private void StopMitoWalkAnim()
        {
            if (mitoAnimator != null) mitoAnimator.SetFloat("Speed", 0f);
        }

        private void ShowDialogue(string speaker, string[] pages)
        {
            StopMitoWalkAnim();
            _dialoguePanel?.Open(speaker, pages);
        }

        private void OpenCrystalChallenge(ChallengeDefinitionSO def, Action onSolved)
        {
            StopMitoWalkAnim();
            _crystalChallengePanel?.Open(def, _session, onSolved);
        }

        private void RequestIslandTravel(string sceneName, string assetPath, string spawnId)
        {
            if (mitoAvatarTransform != null && dioramaWorldRoot != null)
            {
                _session?.SaveToDisk(sceneName, dioramaWorldRoot.InverseTransformPoint(mitoAvatarTransform.position));
            }
            _islandLoader?.TravelToIsland(sceneName, assetPath, spawnId);
        }

        private bool SaveCurrentProgressSilent()
        {
            Vector3 localPos = (mitoAvatarTransform != null && dioramaWorldRoot != null)
                ? dioramaWorldRoot.InverseTransformPoint(mitoAvatarTransform.position)
                : Vector3.zero;
            return _session != null && _session.SaveToDisk(gameObject.scene.name, localPos);
        }

        private void SaveCurrentProgressAndNotify()
        {
            bool ok = SaveCurrentProgressSilent();
            string zone = walkableBounds != null ? walkableBounds.IslandDisplayName : gameObject.scene.name;
            ShowDialogue("GUARDADO LOCAL", new[]
            {
                ok ? $"Progreso guardado correctamente en {zone}." : "No se pudo guardar en disco.",
                $"Agentes: {_session?.Agents.AcquiredCount ?? 0}/8  ·  Hitos descubiertos: {_session?.Flags.Count ?? 0}"
            });
        }

        private void BuildPromptBadge()
        {
            GameObject go = new GameObject("Perceptron_InteractPrompt");
            go.transform.SetParent(transform, false);
            _promptCanvas = go.AddComponent<Canvas>();
            _promptCanvas.renderMode = RenderMode.WorldSpace;
            RectTransform rt = _promptCanvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400f, 64f);
            rt.localScale = Vector3.one * 0.008f;

            GameObject bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(go.transform, false);
            Image bg = bgGo.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.13f, 0.19f, 0.94f);
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            GameObject accent = new GameObject("Accent");
            accent.transform.SetParent(bgGo.transform, false);
            Image accImg = accent.AddComponent<Image>();
            accImg.color = new Color(0.20f, 0.76f, 0.86f, 1f);
            accImg.rectTransform.anchorMin = new Vector2(0f, 0f);
            accImg.rectTransform.anchorMax = new Vector2(1f, 0.12f);
            accImg.rectTransform.offsetMin = Vector2.zero;
            accImg.rectTransform.offsetMax = Vector2.zero;

            GameObject lblGo = new GameObject("Label");
            lblGo.transform.SetParent(bgGo.transform, false);
            _promptLabelText = lblGo.AddComponent<Text>();
            _promptLabelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _promptLabelText.fontSize = 26;
            _promptLabelText.fontStyle = FontStyle.Bold;
            _promptLabelText.alignment = TextAnchor.MiddleCenter;
            _promptLabelText.color = Color.white;
            _promptLabelText.rectTransform.anchorMin = Vector2.zero;
            _promptLabelText.rectTransform.anchorMax = Vector2.one;
            _promptLabelText.rectTransform.offsetMin = new Vector2(12f, 4f);
            _promptLabelText.rectTransform.offsetMax = new Vector2(-12f, -4f);

            go.SetActive(false);
        }

        private void SetPromptVisible(bool visible)
        {
            if (_promptCanvas != null && _promptCanvas.gameObject.activeSelf != visible)
            {
                _promptCanvas.gameObject.SetActive(visible);
            }
        }
    }
}
