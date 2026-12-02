using Perceptron.Core.Agents;
using Perceptron.Core.State;

namespace Perceptron.Core.Quests
{
    public static class ActOneFlags
    {
        public const string CheckedBrokenTerminal = "aldea_checked_terminal";
        public const string TalkedToLuma = "aldea_talked_luma";
        public const string VisitedMitoHouse = "aldea_visited_mito_house";
        public const string VisitedLumaLab = "aldea_visited_luma_lab";
        public const string AgentAcquiredNimbo = "agent_acquired_Nimbo";
        public const string TerminalRestored = "quest_aldea_terminal_restored";
        public const string ObservatoryInspected = "plaza_inspected_observatory";
    }

    public enum ActOneStep
    {
        CheckBrokenTerminal = 0,
        ConsultDraLuma = 1,
        RescueNimbo = 2,
        RestoreAldeaTerminal = 3,
        TravelToPlazaObservatory = 4,
        Completed = 5
    }

    /// <summary>
    /// Pure C# state evaluator for Act I ("The First Signal").
    /// Resilient against out-of-order exploration so Mito can never soft-lock.
    /// </summary>
    public static class ActOneQuestEvaluator
    {
        public static ActOneStep EvaluateStep(StoryFlagStore flags, AgentCollection agents)
        {
            bool terminalRestored = flags != null && flags.HasFlag(ActOneFlags.TerminalRestored);
            bool obsInspected = flags != null && flags.HasFlag(ActOneFlags.ObservatoryInspected);

            if (terminalRestored && obsInspected)
            {
                return ActOneStep.Completed;
            }

            if (terminalRestored)
            {
                return ActOneStep.TravelToPlazaObservatory;
            }

            bool hasNimbo = (agents != null && agents.Get(AgentId.Nimbo).IsAcquired) ||
                            (flags != null && flags.HasFlag(ActOneFlags.AgentAcquiredNimbo));
            if (hasNimbo)
            {
                return ActOneStep.RestoreAldeaTerminal;
            }

            if (flags != null && flags.HasFlag(ActOneFlags.TalkedToLuma))
            {
                return ActOneStep.RescueNimbo;
            }

            if (flags != null && flags.HasFlag(ActOneFlags.CheckedBrokenTerminal))
            {
                return ActOneStep.ConsultDraLuma;
            }

            return ActOneStep.CheckBrokenTerminal;
        }

        public static bool IsAldeaPortalUnlocked(StoryFlagStore flags)
        {
            return flags != null && flags.HasFlag(ActOneFlags.TerminalRestored);
        }

        public static string GetObjectiveSpanish(ActOneStep step)
        {
            switch (step)
            {
                case ActOneStep.CheckBrokenTerminal:
                    return "Revisa la terminal central apagada en la plaza de Aldea Brisa.";
                case ActOneStep.ConsultDraLuma:
                    return "Habla con la Dra. Luma junto a la plaza o en su laboratorio.";
                case ActOneStep.RescueNimbo:
                    return "Busca la señal naranja junto a los árboles del oeste y ayuda a Nimbo.";
                case ActOneStep.RestoreAldeaTerminal:
                    return "Regresa a la terminal de Aldea Brisa con Nimbo y limpia los cristales de datos.";
                case ActOneStep.TravelToPlazaObservatory:
                    return "Cruza el portal norte hacia la Plaza de la Ciencia y consulta el Observatorio.";
                case ActOneStep.Completed:
                    return "¡Primera Señal restaurada! Explora la Plaza de la Ciencia y prepara futuras expediciones.";
                default:
                    return "Explora Aldea Brisa.";
            }
        }
    }
}
