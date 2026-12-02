using System;
using System.Collections.Generic;

namespace Perceptron.Core.Agents
{
    public enum AgentId
    {
        Nimbo = 0,  // Datos y procesamiento
        Vector = 1, // Física y movimiento
        Lumo = 2,   // Energía y electricidad
        Prisma = 3, // Matemáticas y optimización
        Crono = 4,  // Tiempo y predicción
        Fluxa = 5,  // Fluidos y adaptación
        Pixel = 6,  // Visión artificial
        Nodo = 7    // Programación y lógica
    }

    public enum AgentStage
    {
        Nucleus = 0,
        Specialist = 1,
        Master = 2
    }

    public enum AgentLifecycleState
    {
        Unacquired = 0,
        Stored = 1,
        Available = 2,
        Following = 3,
        SkillActive = 4
    }

    /// <summary>
    /// Pure C# runtime state for a single collectible Synthetic Agent.
    /// Keeps name consistent across Nucleus -> Specialist -> Master stages.
    /// </summary>
    public sealed class AgentInstance
    {
        public const int SpecialistAffinityThreshold = 100;
        public const int MasterAffinityThreshold = 300;

        public AgentId Id { get; }
        public AgentStage Stage { get; private set; }
        public AgentLifecycleState LifecycleState { get; private set; }
        public int Affinity { get; private set; }
        public int Experience { get; private set; }

        public bool IsAcquired => LifecycleState != AgentLifecycleState.Unacquired;

        public AgentInstance(
            AgentId id,
            AgentStage stage = AgentStage.Nucleus,
            AgentLifecycleState state = AgentLifecycleState.Unacquired,
            int affinity = 0,
            int experience = 0)
        {
            Id = id;
            Stage = stage;
            LifecycleState = state;
            Affinity = Math.Max(0, affinity);
            Experience = Math.Max(0, experience);
        }

        public void Acquire(bool startFollowing = true)
        {
            if (LifecycleState == AgentLifecycleState.Unacquired)
            {
                LifecycleState = startFollowing ? AgentLifecycleState.Following : AgentLifecycleState.Available;
            }
        }

        public void SetLifecycleState(AgentLifecycleState state)
        {
            if (!IsAcquired && state != AgentLifecycleState.Unacquired)
            {
                return;
            }
            LifecycleState = state;
        }

        public bool AddProgress(int affinityDelta, int xpDelta)
        {
            if (affinityDelta > 0) Affinity += affinityDelta;
            if (xpDelta > 0) Experience += xpDelta;

            AgentStage nextStage = Stage;
            if (Affinity >= MasterAffinityThreshold) nextStage = AgentStage.Master;
            else if (Affinity >= SpecialistAffinityThreshold) nextStage = AgentStage.Specialist;

            if (nextStage != Stage)
            {
                Stage = nextStage;
                return true; // Evolved!
            }
            return false;
        }
    }

    /// <summary>
    /// Manages Mito's collection of up to 8 Synthetic Agents and tracks the active following companion.
    /// </summary>
    public sealed class AgentCollection
    {
        private readonly Dictionary<AgentId, AgentInstance> _agents = new Dictionary<AgentId, AgentInstance>();

        public AgentCollection()
        {
            foreach (AgentId id in Enum.GetValues(typeof(AgentId)))
            {
                _agents[id] = new AgentInstance(id);
            }
        }

        public AgentInstance Get(AgentId id) => _agents[id];

        public int AcquiredCount
        {
            get
            {
                int count = 0;
                foreach (AgentInstance inst in _agents.Values)
                {
                    if (inst.IsAcquired) count++;
                }
                return count;
            }
        }

        public AgentInstance GetActiveFollower()
        {
            foreach (AgentInstance inst in _agents.Values)
            {
                if (inst.LifecycleState == AgentLifecycleState.Following ||
                    inst.LifecycleState == AgentLifecycleState.SkillActive)
                {
                    return inst;
                }
            }
            return null;
        }

        public bool AcquireAgent(AgentId id, bool setAsFollower = true)
        {
            AgentInstance inst = _agents[id];
            bool wasNew = !inst.IsAcquired;
            if (setAsFollower)
            {
                ClearCurrentFollower();
            }
            inst.Acquire(setAsFollower);
            return wasNew;
        }

        public bool SetFollower(AgentId id)
        {
            AgentInstance target = _agents[id];
            if (!target.IsAcquired) return false;
            ClearCurrentFollower();
            target.SetLifecycleState(AgentLifecycleState.Following);
            return true;
        }

        public IReadOnlyCollection<AgentInstance> All => _agents.Values;

        private void ClearCurrentFollower()
        {
            foreach (AgentInstance inst in _agents.Values)
            {
                if (inst.LifecycleState == AgentLifecycleState.Following ||
                    inst.LifecycleState == AgentLifecycleState.SkillActive)
                {
                    inst.SetLifecycleState(AgentLifecycleState.Available);
                }
            }
        }
    }
}
