using System;
using System.Collections.Generic;

namespace Perceptron.Core.Challenges
{
    public enum CrystalColor
    {
        Orange = 0,
        Blue = 1,
        Violet = 2
    }

    public readonly struct CrystalSample
    {
        public readonly int Index;
        public readonly CrystalColor Color;

        public CrystalSample(int index, CrystalColor color)
        {
            Index = index;
            Color = color;
        }
    }

    public readonly struct ChallengeEvaluationResult
    {
        public readonly bool Passed;
        public readonly int TruePositives;
        public readonly int FalsePositives;
        public readonly int MissedTargets;
        public readonly int AffinityReward;
        public readonly string FeedbackSpanish;

        public ChallengeEvaluationResult(
            bool passed,
            int truePositives,
            int falsePositives,
            int missedTargets,
            int affinityReward,
            string feedbackSpanish)
        {
            Passed = passed;
            TruePositives = truePositives;
            FalsePositives = falsePositives;
            MissedTargets = missedTargets;
            AffinityReward = affinityReward;
            FeedbackSpanish = feedbackSpanish;
        }
    }

    /// <summary>
    /// Pure C# evaluator for Nimbo's first STEAM challenge ("Restaurar la terminal de datos"):
    /// Teaches clean dataset selection / classification criteria with clear, non-punitive feedback.
    /// </summary>
    public sealed class CrystalClassificationChallenge
    {
        private readonly CrystalSample[] _samples;
        private readonly CrystalColor _targetColor;

        public IReadOnlyList<CrystalSample> Samples => _samples;
        public CrystalColor TargetColor => _targetColor;

        public CrystalClassificationChallenge(CrystalSample[] samples, CrystalColor targetColor = CrystalColor.Orange)
        {
            _samples = samples ?? throw new ArgumentNullException(nameof(samples));
            _targetColor = targetColor;
        }

        public static CrystalClassificationChallenge CreateDefaultNimboChallenge()
        {
            // Exact 6-crystal demo from Perceptron Master Plan p.17:
            // 1: Orange, 2: Blue, 3: Orange, 4: Violet, 5: Orange, 6: Orange
            return new CrystalClassificationChallenge(new[]
            {
                new CrystalSample(1, CrystalColor.Orange),
                new CrystalSample(2, CrystalColor.Blue),
                new CrystalSample(3, CrystalColor.Orange),
                new CrystalSample(4, CrystalColor.Violet),
                new CrystalSample(5, CrystalColor.Orange),
                new CrystalSample(6, CrystalColor.Orange)
            }, CrystalColor.Orange);
        }

        public ChallengeEvaluationResult Evaluate(IEnumerable<int> selectedIndices)
        {
            var selected = new HashSet<int>();
            if (selectedIndices != null)
            {
                foreach (int idx in selectedIndices) selected.Add(idx);
            }

            int tp = 0, fp = 0, missed = 0;
            for (int i = 0; i < _samples.Length; i++)
            {
                CrystalSample s = _samples[i];
                bool isTarget = s.Color == _targetColor;
                bool isPicked = selected.Contains(s.Index);

                if (isTarget && isPicked) tp++;
                else if (!isTarget && isPicked) fp++;
                else if (isTarget && !isPicked) missed++;
            }

            bool passed = fp == 0 && missed == 0 && tp > 0;
            if (passed)
            {
                return new ChallengeEvaluationResult(
                    true, tp, fp, missed, 40,
                    "¡Excelente! Seleccionaste únicamente los cristales válidos. El conjunto de datos está limpio y la terminal responde.");
            }

            if (fp > 0 && missed > 0)
            {
                return new ChallengeEvaluationResult(
                    false, tp, fp, missed, 0,
                    $"Aún hay ruido en los datos: sobran {fp} cristal(es) de otro color y faltan {missed} válidos. Ajusta tu selección.");
            }

            if (fp > 0)
            {
                return new ChallengeEvaluationResult(
                    false, tp, fp, missed, 0,
                    $"Se colaron {fp} cristal(es) que no corresponden al criterio. Retira las muestras de ruido e intenta de nuevo.");
            }

            return new ChallengeEvaluationResult(
                false, tp, fp, missed, 0,
                $"Buen criterio, pero faltan {missed} cristal(es) válidos para completar el conjunto de datos.");
        }
    }
}
