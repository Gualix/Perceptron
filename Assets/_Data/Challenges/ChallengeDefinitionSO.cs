using Perceptron.Core.Agents;
using UnityEngine;

namespace Perceptron.Data.Challenges
{
    [CreateAssetMenu(menuName = "Perceptron/STEAM Challenge Definition", fileName = "Challenge_New")]
    public sealed class ChallengeDefinitionSO : ScriptableObject
    {
        public string challengeId = "nimbo_crystals_01";
        public string titleSpanish = "Restaurar la terminal de datos";
        [TextArea(2, 4)] public string instructionSpanish = "Selecciona únicamente los cristales naranjas para construir un conjunto de datos limpio.";
        public AgentId recommendedAgent = AgentId.Nimbo;
        public int affinityReward = 40;
        public int experienceReward = 25;
        public string completionFlagId = "quest_aldea_terminal_restored";
    }
}
