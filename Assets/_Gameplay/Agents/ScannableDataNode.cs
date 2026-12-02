using Perceptron.Core.Agents;
using Perceptron.Gameplay.Session;
using UnityEngine;

namespace Perceptron.Gameplay.Agents
{
    /// <summary>
    /// Resonant data crystal / anomaly node on an island that responds to Nimbo's Right-Trigger Data Scan.
    /// Awards clean crystal items and bond affinity once per unique nodeFlagId.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScannableDataNode : MonoBehaviour
    {
        [SerializeField] private string nodeFlagId = "scan_node_aldea_01";
        [SerializeField] private string rewardItemId = "cristal_brisa";
        [SerializeField] private int rewardQuantity = 2;
        [SerializeField] private int affinityBonus = 15;
        [SerializeField] private string discoveryMessageSpanish = "¡Nimbo detectó un Cristal Resonante oculto entre las raíces! (+2 Cristales, +15 Afinidad)";
        [SerializeField] private Renderer crystalRenderer;
        [SerializeField] private Material dormantMaterial;
        [SerializeField] private Material scannedMaterial;

        private PerceptronGameSession _session;

        public string NodeFlagId => nodeFlagId;
        public string DiscoveryMessageSpanish => discoveryMessageSpanish;

        public void Configure(
            string flagId,
            string itemId,
            int qty,
            int affinity,
            string messageSpanish,
            Renderer targetRenderer = null,
            Material dormantMat = null,
            Material activeMat = null)
        {
            nodeFlagId = flagId;
            rewardItemId = itemId;
            rewardQuantity = qty;
            affinityBonus = affinity;
            discoveryMessageSpanish = messageSpanish;
            crystalRenderer = targetRenderer;
            dormantMaterial = dormantMat;
            scannedMaterial = activeMat;
        }

        private void Start()
        {
            _session = PerceptronGameSession.EnsureExists();
            RefreshVisual();
            if (_session != null) _session.OnStateChanged += RefreshVisual;
        }

        private void OnDestroy()
        {
            if (_session != null) _session.OnStateChanged -= RefreshVisual;
        }

        public bool IsAlreadyScanned(PerceptronGameSession session)
        {
            return session != null && !string.IsNullOrWhiteSpace(nodeFlagId) && session.Flags.HasFlag(nodeFlagId);
        }

        public bool TryScanAndCollect(PerceptronGameSession session)
        {
            if (session == null || IsAlreadyScanned(session)) return false;

            session.Flags.SetFlag(nodeFlagId);
            if (!string.IsNullOrWhiteSpace(rewardItemId) && rewardQuantity > 0)
            {
                session.Inventory.AddItem(rewardItemId, rewardQuantity);
            }

            AgentInstance nimbo = session.Agents.Get(AgentId.Nimbo);
            if (nimbo != null && nimbo.IsAcquired && affinityBonus > 0)
            {
                nimbo.AddProgress(affinityBonus, 10);
            }

            session.NotifyChanged();
            RefreshVisual();
            return true;
        }

        private void RefreshVisual()
        {
            if (crystalRenderer == null) return;
            bool scanned = IsAlreadyScanned(_session);
            Material m = scanned ? scannedMaterial : dormantMaterial;
            if (m != null) crystalRenderer.sharedMaterial = m;
        }
    }
}
