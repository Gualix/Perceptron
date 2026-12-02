using Perceptron.Core.Agents;
using UnityEngine;

namespace Perceptron.Data.Agents
{
    [CreateAssetMenu(menuName = "Perceptron/Agent Definition", fileName = "Agent_New")]
    public sealed class AgentDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public AgentId agentId = AgentId.Nimbo;
        public string displayName = "Nimbo";
        public string specialtySpanish = "Datos y procesamiento";
        [TextArea(2, 4)] public string descriptionSpanish = "Pequeño Agente naranja experto en observar y limpiar conjuntos de datos.";
        public Color signatureColor = new Color(0.95f, 0.52f, 0.19f, 1f);

        [Header("Visual Prefabs (3 Evolution Stages)")]
        public GameObject nucleusPrefab;
        public GameObject specialistPrefab;
        public GameObject masterPrefab;

        [Header("Contextual Skill")]
        public string skillNameSpanish = "Escaneo de Datos";
        public string firstChallengeSummary = "Clasificar y limpiar un conjunto de cristales.";

        public GameObject GetPrefabForStage(AgentStage stage)
        {
            switch (stage)
            {
                case AgentStage.Master: return masterPrefab != null ? masterPrefab : (specialistPrefab != null ? specialistPrefab : nucleusPrefab);
                case AgentStage.Specialist: return specialistPrefab != null ? specialistPrefab : nucleusPrefab;
                default: return nucleusPrefab;
            }
        }
    }
}
