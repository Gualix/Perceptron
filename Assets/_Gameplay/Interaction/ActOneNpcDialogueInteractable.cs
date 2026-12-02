using Perceptron.Core.Quests;
using UnityEngine;

namespace Perceptron.Gameplay.Interaction
{
    public enum ActOneSpeakerRole
    {
        DraLuma = 0,
        PlazaObservatory = 1
    }

    /// <summary>
    /// Context-sensitive narrative NPC / landmark for Act I ("The First Signal"),
    /// driven by pure-C# ActOneQuestEvaluator so dialogue always reflects Mito's real progress.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActOneNpcDialogueInteractable : InteractableBase
    {
        [SerializeField] private ActOneSpeakerRole speakerRole = ActOneSpeakerRole.DraLuma;

        private static readonly string[] LumaBeforeNimboPages =
        {
            "¡Mito, qué bueno verte! La Tormenta de Ruido desestabilizó la terminal central de Aldea Brisa.",
            "Detecté una señal naranja junto a los árboles del oeste. ¡Es Nimbo, un Agente Sintético de Datos! Ve a ayudarlo.",
            "También puedes entrar a mi laboratorio al sureste si quieres consultar las muestras de calibración."
        };

        private static readonly string[] LumaWithNimboBeforeTerminalPages =
        {
            "¡Lograste estabilizar a Nimbo! Hacen un gran equipo.",
            "Acérquense juntos a la terminal central y seleccionen únicamente los cristales naranjas sin ruido.",
            "Consejo: pulsa [Gatillo Derecho] (o [F] en teclado) para que Nimbo escanee datos ocultos en la isla."
        };

        private static readonly string[] LumaAfterTerminalPages =
        {
            "¡Excelente trabajo científico, Mito! Con un conjunto de datos limpio, la terminal recuperó su señal.",
            "El portal norte hacia la Plaza de la Ciencia ya está encendido. ¡Cruza el puente y revisa el Observatorio de Datos!"
        };

        private static readonly string[] LumaActCompletedPages =
        {
            "Recibí tu reporte desde el Observatorio de la Plaza de la Ciencia.",
            "Recuperar a NEXO requerirá datos diversos de todas las islas y supervisión humana. ¡Estoy orgullosa de ti y de Nimbo!"
        };

        private static readonly string[] ObservatoryFirstSignalPages =
        {
            "¡CONEXIÓN ESTABLECIDA! El nodo limpio de Aldea Brisa se ha sincronizado con la Plaza de la Ciencia.",
            "El telescopio detecta siete núcleos más dispersos tras la Tormenta de Ruido, comenzando por el Bosque de Datos.",
            "FIN DEL ACTO I — 'LA PRIMERA SEÑAL'. Explora el Taller, el Laboratorio-Invernadero o pulsa [X] / [Y] para ver tu progreso."
        };

        private static readonly string[] ObservatoryDefaultPages =
        {
            "Desde el Observatorio se monitorean las ocho regiones del Archipiélago Sintético.",
            "Restaura la terminal de Aldea Brisa junto a Nimbo para sincronizar la primera ruta de la Red Raíz."
        };

        public void Configure(ActOneSpeakerRole role, string promptText, float radius = 2.7f, float promptHeight = 2.15f)
        {
            speakerRole = role;
            interactionLabel = promptText;
            interactRadius = radius;
            promptHeightOffset = promptHeight;
        }

        public override void Interact(PlayerContext player)
        {
            if (player?.Session == null) return;

            if (speakerRole == ActOneSpeakerRole.DraLuma)
            {
                ActOneStep step = ActOneQuestEvaluator.EvaluateStep(player.Session.Flags, player.Session.Agents);
                player.Session.Flags.SetFlag(ActOneFlags.TalkedToLuma);
                player.Session.NotifyChanged();

                string[] pages;
                switch (step)
                {
                    case ActOneStep.Completed:
                        pages = LumaActCompletedPages;
                        break;
                    case ActOneStep.TravelToPlazaObservatory:
                        pages = LumaAfterTerminalPages;
                        break;
                    case ActOneStep.RestoreAldeaTerminal:
                        pages = LumaWithNimboBeforeTerminalPages;
                        break;
                    default:
                        pages = LumaBeforeNimboPages;
                        break;
                }

                player.ShowDialogue?.Invoke("DRA. LUMA", pages);
                return;
            }

            // Plaza Observatory
            player.Session.Flags.SetFlag(ActOneFlags.ObservatoryInspected);
            player.Session.NotifyChanged();

            bool terminalRestored = player.Session.Flags.HasFlag(ActOneFlags.TerminalRestored);
            player.ShowDialogue?.Invoke(
                "OBSERVATORIO DE DATOS",
                terminalRestored ? ObservatoryFirstSignalPages : ObservatoryDefaultPages);
        }
    }
}
