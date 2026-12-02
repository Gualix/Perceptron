using Perceptron.Core.Agents;
using Perceptron.Gameplay.Session;
using UnityEngine;

namespace Perceptron.Gameplay.Agents
{
    /// <summary>
    /// Smoothly floats and follows behind Mito whenever the bound Synthetic Agent (e.g. Nimbo) is acquired & following.
    /// Zero GC allocations per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AgentFollowerController : MonoBehaviour
    {
        [SerializeField] private AgentId agentId = AgentId.Nimbo;
        [SerializeField] private Transform followTarget;
        [SerializeField] private float followDistance = 1.25f;
        [SerializeField] private float hoverHeight = 0.85f;
        [SerializeField] private float followSpeed = 5.5f;

        private PerceptronGameSession _session;
        private Renderer[] _renderers;

        public void Configure(AgentId id, Transform target)
        {
            agentId = id;
            followTarget = target;
        }

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        private void Start()
        {
            _session = PerceptronGameSession.EnsureExists();
            RefreshVisibility();
            _session.OnStateChanged += RefreshVisibility;
        }

        private void OnDestroy()
        {
            if (_session != null) _session.OnStateChanged -= RefreshVisibility;
        }

        private void RefreshVisibility()
        {
            if (_session == null || _renderers == null) return;
            AgentInstance inst = _session.Agents.Get(agentId);
            bool visible = inst != null &&
                           (inst.LifecycleState == AgentLifecycleState.Following ||
                            inst.LifecycleState == AgentLifecycleState.SkillActive);
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null) _renderers[i].enabled = visible;
            }
        }

        private void Update()
        {
            if (followTarget == null || _session == null) return;
            AgentInstance inst = _session.Agents.Get(agentId);
            if (inst == null ||
                (inst.LifecycleState != AgentLifecycleState.Following &&
                 inst.LifecycleState != AgentLifecycleState.SkillActive))
            {
                return;
            }

            bool scanning = inst.LifecycleState == AgentLifecycleState.SkillActive;
            float bobFreq = scanning ? 8.5f : 3.2f;
            float bobAmp = scanning ? 0.22f : 0.12f;

            Vector3 desired = followTarget.position - (followTarget.forward * followDistance);
            desired.y = followTarget.position.y + hoverHeight + Mathf.Sin(Time.time * bobFreq) * bobAmp;

            float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);

            if (scanning)
            {
                transform.Rotate(0f, 260f * Time.deltaTime, 0f, Space.World);
                return;
            }

            Vector3 look = followTarget.position - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized, Vector3.up), t);
            }
        }
    }
}
