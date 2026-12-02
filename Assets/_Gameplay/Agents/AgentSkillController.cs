using System;
using System.Collections.Generic;
using Perceptron.Core.Agents;
using Perceptron.Core.Quests;
using Perceptron.Gameplay.Session;
using UnityEngine;

namespace Perceptron.Gameplay.Agents
{
    /// <summary>
    /// Executes the active Synthetic Agent's contextual diorama skill ([Right Trigger] / [F] key).
    /// For Nimbo: emits a zero-GC expanding orange pulse ring, transitions Nimbo to SkillActive -> Following,
    /// scans nearby ScannableDataNodes within range, and guides Mito toward active data anomalies.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AgentSkillController : MonoBehaviour
    {
        private const float PulseDurationSec = 1.15f;
        private const float SkillCooldownSec = 1.40f;
        private const float ScanRadiusMeters = 5.2f;

        private readonly List<ScannableDataNode> _sceneNodes = new List<ScannableDataNode>(8);
        private Transform _scanRingTransform;
        private MeshRenderer _scanRingRenderer;
        private Material _scanRingMaterial;

        private PerceptronGameSession _session;
        private Transform _mitoTransform;
        private float _pulseTimer;
        private float _cooldownTimer;
        private AgentId _pulsingAgentId;
        private bool _isPulsing;

        public bool IsSkillActive => _isPulsing;

        public void Initialize(Transform mitoTransform, PerceptronGameSession session)
        {
            _mitoTransform = mitoTransform;
            _session = session;
            CacheScannableNodes();
            EnsureScanRingVisual();
        }

        private void OnDestroy()
        {
            if (_scanRingMaterial != null) Destroy(_scanRingMaterial);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_cooldownTimer > 0f) _cooldownTimer -= dt;

            if (!_isPulsing) return;

            _pulseTimer += dt;
            float t = Mathf.Clamp01(_pulseTimer / PulseDurationSec);

            if (_scanRingTransform != null && _mitoTransform != null)
            {
                float diameter = Mathf.Lerp(0.8f, ScanRadiusMeters * 2f, t);
                _scanRingTransform.position = _mitoTransform.position + Vector3.up * 0.08f;
                _scanRingTransform.localScale = new Vector3(diameter, 0.025f, diameter);
            }

            if (t >= 1f)
            {
                EndPulse();
            }
        }

        public bool TryTriggerActiveSkill(Action<string, string[]> showDialogue)
        {
            if (_cooldownTimer > 0f || _session == null) return false;

            AgentInstance follower = _session.Agents.GetActiveFollower();
            if (follower == null)
            {
                showDialogue?.Invoke("HABILIDAD DE AGENTE", new[]
                {
                    "Aún no tienes ningún Agente Sintético acompañándote.",
                    "Busca la señal naranja junto a los árboles del oeste en Aldea Brisa para ayudar a Nimbo."
                });
                return false;
            }

            _cooldownTimer = SkillCooldownSec;
            _pulsingAgentId = follower.Id;
            _pulseTimer = 0f;
            _isPulsing = true;

            follower.SetLifecycleState(AgentLifecycleState.SkillActive);
            _session.NotifyChanged();

            if (_scanRingTransform != null && _mitoTransform != null)
            {
                _scanRingTransform.position = _mitoTransform.position + Vector3.up * 0.08f;
                _scanRingTransform.localScale = new Vector3(0.8f, 0.025f, 0.8f);
                _scanRingTransform.gameObject.SetActive(true);
            }

            if (_mitoTransform != null)
            {
                EvaluateNimboScanAt(_mitoTransform.position, showDialogue);
            }
            return true;
        }

        private void EvaluateNimboScanAt(Vector3 origin, Action<string, string[]> showDialogue)
        {
            ScannableDataNode nearestUnscanned = null;
            float nearestDist = float.MaxValue;

            for (int i = 0; i < _sceneNodes.Count; i++)
            {
                ScannableDataNode node = _sceneNodes[i];
                if (node == null || !node.gameObject.activeInHierarchy || node.IsAlreadyScanned(_session)) continue;

                Vector3 delta = node.transform.position - origin;
                delta.y = 0f;
                float d = delta.magnitude;
                if (d < nearestDist)
                {
                    nearestDist = d;
                    nearestUnscanned = node;
                }
            }

            if (nearestUnscanned != null && nearestDist <= ScanRadiusMeters)
            {
                if (nearestUnscanned.TryScanAndCollect(_session))
                {
                    showDialogue?.Invoke("NIMBO · ESCANEO DE DATOS", new[]
                    {
                        nearestUnscanned.DiscoveryMessageSpanish
                    });
                }
                return;
            }

            if (nearestUnscanned != null)
            {
                showDialogue?.Invoke("NIMBO · ESCANEO DE DATOS", new[]
                {
                    $"¡Bip-bup! Detecto una resonancia de cristal oculto a unos {Mathf.RoundToInt(nearestDist)} metros. ¡Acerquémonos más!"
                });
                return;
            }

            ActOneStep step = ActOneQuestEvaluator.EvaluateStep(_session.Flags, _session.Agents);
            if (step == ActOneStep.RestoreAldeaTerminal)
            {
                showDialogue?.Invoke("NIMBO · ESCANEO DE DATOS", new[]
                {
                    "¡Bip! La terminal central de Aldea Brisa emite ruido en sus muestras. ¡Vamos a clasificar los cristales naranjas!"
                });
            }
        }

        private void EndPulse()
        {
            _isPulsing = false;
            if (_scanRingTransform != null) _scanRingTransform.gameObject.SetActive(false);

            if (_session != null)
            {
                AgentInstance inst = _session.Agents.Get(_pulsingAgentId);
                if (inst != null && inst.LifecycleState == AgentLifecycleState.SkillActive)
                {
                    inst.SetLifecycleState(AgentLifecycleState.Following);
                    _session.NotifyChanged();
                }
            }
        }

        private void CacheScannableNodes()
        {
            _sceneNodes.Clear();
            ScannableDataNode[] found = FindObjectsByType<ScannableDataNode>(FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && found[i].gameObject.scene == gameObject.scene)
                {
                    _sceneNodes.Add(found[i]);
                }
            }
        }

        private void EnsureScanRingVisual()
        {
            if (_scanRingTransform != null) return;

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Nimbo_DataScanPulse";
            ring.transform.SetParent(transform, false);
            Collider col = ring.GetComponent<Collider>();
            if (col != null) Destroy(col);

            _scanRingRenderer = ring.GetComponent<MeshRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _scanRingMaterial = new Material(sh) { enableInstancing = true };
            Color pulseCol = new Color(0.96f, 0.54f, 0.20f, 0.45f);
            if (_scanRingMaterial.HasProperty("_BaseColor")) _scanRingMaterial.SetColor("_BaseColor", pulseCol);
            if (_scanRingMaterial.HasProperty("_Color")) _scanRingMaterial.SetColor("_Color", pulseCol);
            if (_scanRingMaterial.HasProperty("_EmissionColor"))
            {
                _scanRingMaterial.EnableKeyword("_EMISSION");
                _scanRingMaterial.SetColor("_EmissionColor", new Color(0.95f, 0.45f, 0.12f, 1f));
            }
            _scanRingRenderer.sharedMaterial = _scanRingMaterial;
            _scanRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _scanRingRenderer.receiveShadows = false;

            _scanRingTransform = ring.transform;
            ring.SetActive(false);
        }
    }
}
