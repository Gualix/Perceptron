using System;
using Perceptron.Core.Agents;
using Perceptron.Core.Challenges;
using Perceptron.Data.Challenges;
using Perceptron.Gameplay.Session;
using Perceptron.XR;
using UnityEngine;
using UnityEngine.UI;

namespace Perceptron.Gameplay.UI
{
    /// <summary>
    /// Focus-navigable World-Space STEAM challenge UI for Nimbo's crystal dataset classification.
    /// Operated 100% with Left Stick + [A] Confirm / Toggle + [B] Cancel (zero laser fatigue, full PC/Quest parity).
    /// Zero per-frame GC allocations while exploring or navigating slots unless state changes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldSpaceCrystalChallengePanel : MonoBehaviour
    {
        private const int CrystalCount = 6;
        private const float NavRepeatDelay = 0.21f;

        [SerializeField] private float floatDistanceMeters = 1.65f;
        [SerializeField] private float verticalOffsetMeters = -0.08f;

        private Canvas _canvas;
        private Text _titleText;
        private Text _instructionText;
        private Text _feedbackText;
        private Image _feedbackBg;
        private Text _hintText;

        private readonly Image[] _cardBorders = new Image[CrystalCount];
        private readonly Image[] _cardBgs = new Image[CrystalCount];
        private readonly Image[] _gemIcons = new Image[CrystalCount];
        private readonly Text[] _cardLabels = new Text[CrystalCount];
        private readonly Text[] _cardStateLabels = new Text[CrystalCount];

        private Image _evalBtnBorder;
        private Image _evalBtnBg;
        private Text _evalBtnLabel;

        private Image _clearBtnBorder;
        private Image _clearBtnBg;
        private Text _clearBtnLabel;

        private CrystalChallengeSession _challengeSession;
        private ChallengeDefinitionSO _activeDef;
        private PerceptronGameSession _gameSession;
        private Action _onSolvedCallback;
        private float _navCooldown;
        private bool _solvedReadyToClose;

        private static readonly Color FocusBorderColor = new Color(0.98f, 0.84f, 0.25f, 1f);
        private static readonly Color SelectedBorderColor = new Color(0.24f, 0.88f, 0.62f, 1f);
        private static readonly Color IdleBorderColor = new Color(0.18f, 0.30f, 0.38f, 0.90f);
        private static readonly Color CardSelectedBg = new Color(0.11f, 0.26f, 0.24f, 0.96f);
        private static readonly Color CardIdleBg = new Color(0.08f, 0.15f, 0.21f, 0.96f);

        public bool IsOpen => _canvas != null && _canvas.gameObject.activeSelf;
        public CrystalChallengeSession ActiveChallengeSession => _challengeSession;

        private void Awake()
        {
            BuildUi();
            Close();
        }

        public void Open(ChallengeDefinitionSO def, PerceptronGameSession session, Action onSolved)
        {
            if (_canvas == null) BuildUi();

            _activeDef = def;
            _gameSession = session;
            _onSolvedCallback = onSolved;
            _solvedReadyToClose = false;
            _navCooldown = 0.15f;

            if (_challengeSession == null)
            {
                _challengeSession = new CrystalChallengeSession(CrystalClassificationChallenge.CreateDefaultNimboChallenge());
            }
            _challengeSession.ResetForOpen();

            _titleText.text = def != null && !string.IsNullOrWhiteSpace(def.titleSpanish)
                ? $"DESAFÍO STEAM · {def.titleSpanish.ToUpperInvariant()}"
                : "DESAFÍO STEAM · RESTAURAR LA TERMINAL DE DATOS";

            _instructionText.text = def != null && !string.IsNullOrWhiteSpace(def.instructionSpanish)
                ? def.instructionSpanish
                : "Selecciona únicamente los cristales NARANJAS para construir un conjunto de datos limpio junto a Nimbo.";

            _feedbackBg.color = new Color(0.08f, 0.18f, 0.25f, 0.95f);
            _feedbackText.text = "Observa las 6 muestras: marca las válidas con [A] y pulsa EVALUAR CONJUNTO.";

            RefreshAllVisuals();
            PositionInFrontOfViewer();
            _canvas.gameObject.SetActive(true);
        }

        public void Close()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        public void HandleInput(Vector2 moveAxis, bool confirmPressed, bool cancelPressed, float dt)
        {
            if (!IsOpen || _challengeSession == null) return;

            if (cancelPressed)
            {
                Close();
                return;
            }

            if (_solvedReadyToClose)
            {
                if (confirmPressed)
                {
                    Close();
                }
                return;
            }

            if (_navCooldown > 0f) _navCooldown -= dt;
            if (_navCooldown <= 0f)
            {
                int dx = 0, dy = 0;
                if (Mathf.Abs(moveAxis.x) > 0.48f && Mathf.Abs(moveAxis.x) >= Mathf.Abs(moveAxis.y))
                {
                    dx = moveAxis.x > 0f ? 1 : -1;
                }
                else if (Mathf.Abs(moveAxis.y) > 0.48f)
                {
                    dy = moveAxis.y > 0f ? 1 : -1;
                }

                if (dx != 0 || dy != 0)
                {
                    _challengeSession.MoveCursor(dx, dy);
                    _navCooldown = NavRepeatDelay;
                    RefreshAllVisuals();
                }
            }

            if (confirmPressed)
            {
                int slot = _challengeSession.CursorSlot;
                if (slot >= 0 && slot < CrystalCount)
                {
                    _challengeSession.ToggleCrystalSlot(slot);
                    RefreshAllVisuals();
                }
                else if (slot == CrystalChallengeSession.ClearActionSlot)
                {
                    _challengeSession.ClearSelection();
                    _feedbackBg.color = new Color(0.08f, 0.18f, 0.25f, 0.95f);
                    _feedbackText.text = "Selección reiniciada. Elige únicamente los cristales naranjas.";
                    RefreshAllVisuals();
                }
                else if (slot == CrystalChallengeSession.EvaluateActionSlot)
                {
                    ExecuteEvaluation();
                }
            }
        }

        private void ExecuteEvaluation()
        {
            AgentId targetAgent = _activeDef != null ? _activeDef.recommendedAgent : AgentId.Nimbo;
            string flagId = _activeDef != null && !string.IsNullOrWhiteSpace(_activeDef.completionFlagId)
                ? _activeDef.completionFlagId
                : "quest_aldea_terminal_restored";
            int aff = _activeDef != null ? _activeDef.affinityReward : 40;
            int xp = _activeDef != null ? _activeDef.experienceReward : 25;

            ChallengeEvaluationResult res = _challengeSession.SubmitAndApplyRewards(
                _gameSession?.Flags,
                _gameSession?.Inventory,
                _gameSession?.Agents,
                targetAgent,
                flagId,
                aff,
                xp,
                out bool firstTime,
                out bool evolved);

            if (res.Passed)
            {
                _solvedReadyToClose = true;
                _feedbackBg.color = new Color(0.09f, 0.34f, 0.23f, 0.98f);

                if (firstTime)
                {
                    string evoMsg = evolved ? " ¡Nimbo evolucionó de etapa!" : string.Empty;
                    _feedbackText.text = $"{res.FeedbackSpanish} (+{aff} Afinidad Nimbo · +{xp} XP · +4 Cristales){evoMsg}";
                }
                else
                {
                    _feedbackText.text = $"{res.FeedbackSpanish} (Práctica completada sin errores).";
                }

                _gameSession?.NotifyChanged();
                _onSolvedCallback?.Invoke();
            }
            else
            {
                _feedbackBg.color = new Color(0.38f, 0.21f, 0.07f, 0.98f);
                _feedbackText.text = res.FeedbackSpanish;
            }

            RefreshAllVisuals();
        }

        private void RefreshAllVisuals()
        {
            int cursor = _challengeSession.CursorSlot;
            var samples = _challengeSession.Challenge.Samples;

            for (int i = 0; i < CrystalCount && i < samples.Count; i++)
            {
                bool focused = !_solvedReadyToClose && cursor == i;
                bool picked = _challengeSession.IsCrystalSlotSelected(i);

                _cardBorders[i].color = focused ? FocusBorderColor : (picked ? SelectedBorderColor : IdleBorderColor);
                _cardBgs[i].color = picked ? CardSelectedBg : CardIdleBg;
                _gemIcons[i].color = GetCrystalVisualColor(samples[i].Color);
                _cardLabels[i].text = $"Muestra #{samples[i].Index}\n{GetCrystalNameSpanish(samples[i].Color)}";
                _cardStateLabels[i].text = picked ? "[✓] INCLUIDO" : "[  ] Omitido";
                _cardStateLabels[i].color = picked
                    ? new Color(0.45f, 0.98f, 0.72f, 1f)
                    : new Color(0.68f, 0.78f, 0.84f, 0.9f);
            }

            bool evalFocused = !_solvedReadyToClose && cursor == CrystalChallengeSession.EvaluateActionSlot;
            _evalBtnBorder.color = evalFocused ? FocusBorderColor : IdleBorderColor;
            _evalBtnBg.color = evalFocused ? new Color(0.14f, 0.48f, 0.56f, 1f) : new Color(0.10f, 0.34f, 0.42f, 0.95f);
            _evalBtnLabel.text = $"EVALUAR CONJUNTO ({_challengeSession.SelectedCount}/6)";

            bool clearFocused = !_solvedReadyToClose && cursor == CrystalChallengeSession.ClearActionSlot;
            _clearBtnBorder.color = clearFocused ? FocusBorderColor : IdleBorderColor;
            _clearBtnBg.color = clearFocused ? new Color(0.28f, 0.32f, 0.38f, 1f) : new Color(0.14f, 0.19f, 0.24f, 0.95f);
            _clearBtnLabel.text = "LIMPIAR SELECCIÓN";

            _hintText.text = _solvedReadyToClose
                ? "[A / B] Cerrar panel y continuar"
                : "[Stick Izq.] Mover foco   ·   [A] Marcar / Confirmar   ·   [B] Cancelar";
        }

        private static Color GetCrystalVisualColor(CrystalColor c)
        {
            switch (c)
            {
                case CrystalColor.Orange: return new Color(0.95f, 0.52f, 0.19f, 1f);
                case CrystalColor.Blue: return new Color(0.23f, 0.51f, 0.96f, 1f);
                default: return new Color(0.66f, 0.33f, 0.97f, 1f);
            }
        }

        private static string GetCrystalNameSpanish(CrystalColor c)
        {
            switch (c)
            {
                case CrystalColor.Orange: return "Naranja";
                case CrystalColor.Blue: return "Azul";
                default: return "Violeta";
            }
        }

        private void PositionInFrontOfViewer()
        {
            DioramaCameraRig.TryGetCenterEyePose(out Vector3 eyePos, out Quaternion eyeRot);
            Vector3 flatForward = eyeRot * Vector3.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.0001f) flatForward = Vector3.forward;
            flatForward.Normalize();

            Transform t = _canvas.transform;
            t.position = eyePos + flatForward * floatDistanceMeters + Vector3.up * verticalOffsetMeters;
            t.rotation = Quaternion.LookRotation(flatForward, Vector3.up);
        }

        private void BuildUi()
        {
            GameObject root = new GameObject("Perceptron_CrystalChallengeCanvas");
            root.transform.SetParent(transform, false);
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rt = _canvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(880f, 470f);
            rt.localScale = Vector3.one * 0.00142f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject bgGo = CreatePanel("Backdrop", root.transform, new Color(0.05f, 0.10f, 0.15f, 0.96f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject header = CreatePanel("Header", bgGo.transform, new Color(0.95f, 0.52f, 0.19f, 1f), new Vector2(0f, 0.87f), Vector2.one, Vector2.zero, Vector2.zero);

            _titleText = CreateLabel("Title", header.transform, font, 25, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
            _titleText.rectTransform.offsetMin = new Vector2(22f, 2f);
            _titleText.rectTransform.offsetMax = new Vector2(-22f, -2f);

            _instructionText = CreateLabel("Instruction", bgGo.transform, font, 21, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.92f, 0.96f, 0.98f, 1f));
            _instructionText.rectTransform.anchorMin = new Vector2(0f, 0.74f);
            _instructionText.rectTransform.anchorMax = new Vector2(1f, 0.86f);
            _instructionText.rectTransform.offsetMin = new Vector2(24f, 2f);
            _instructionText.rectTransform.offsetMax = new Vector2(-24f, -2f);

            // 6 Crystal cards across the center row
            float marginX = 0.03f;
            float gapX = 0.012f;
            float cardW = (1f - marginX * 2f - gapX * (CrystalCount - 1)) / CrystalCount;

            for (int i = 0; i < CrystalCount; i++)
            {
                float x0 = marginX + i * (cardW + gapX);
                float x1 = x0 + cardW;

                GameObject borderGo = CreatePanel($"CardBorder_{i}", bgGo.transform, IdleBorderColor, new Vector2(x0, 0.35f), new Vector2(x1, 0.72f), Vector2.zero, Vector2.zero);
                _cardBorders[i] = borderGo.GetComponent<Image>();

                GameObject innerGo = CreatePanel("CardInner", borderGo.transform, CardIdleBg, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
                _cardBgs[i] = innerGo.GetComponent<Image>();

                GameObject gemGo = CreatePanel("GemIcon", innerGo.transform, Color.white, new Vector2(0.26f, 0.52f), new Vector2(0.74f, 0.88f), Vector2.zero, Vector2.zero);
                gemGo.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                _gemIcons[i] = gemGo.GetComponent<Image>();

                _cardLabels[i] = CreateLabel("SampleLabel", innerGo.transform, font, 17, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
                _cardLabels[i].rectTransform.anchorMin = new Vector2(0.04f, 0.22f);
                _cardLabels[i].rectTransform.anchorMax = new Vector2(0.96f, 0.48f);

                _cardStateLabels[i] = CreateLabel("StateLabel", innerGo.transform, font, 15, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
                _cardStateLabels[i].rectTransform.anchorMin = new Vector2(0.04f, 0.04f);
                _cardStateLabels[i].rectTransform.anchorMax = new Vector2(0.96f, 0.22f);
            }

            // Action Buttons row (Evaluate & Clear)
            GameObject evalBorder = CreatePanel("EvalBorder", bgGo.transform, IdleBorderColor, new Vector2(0.06f, 0.21f), new Vector2(0.56f, 0.32f), Vector2.zero, Vector2.zero);
            _evalBtnBorder = evalBorder.GetComponent<Image>();
            GameObject evalBg = CreatePanel("EvalBg", evalBorder.transform, Color.cyan, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            _evalBtnBg = evalBg.GetComponent<Image>();
            _evalBtnLabel = CreateLabel("EvalTxt", evalBg.transform, font, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            GameObject clrBorder = CreatePanel("ClearBorder", bgGo.transform, IdleBorderColor, new Vector2(0.60f, 0.21f), new Vector2(0.94f, 0.32f), Vector2.zero, Vector2.zero);
            _clearBtnBorder = clrBorder.GetComponent<Image>();
            GameObject clrBg = CreatePanel("ClearBg", clrBorder.transform, Color.gray, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            _clearBtnBg = clrBg.GetComponent<Image>();
            _clearBtnLabel = CreateLabel("ClearTxt", clrBg.transform, font, 19, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            // Feedback strip
            GameObject fbGo = CreatePanel("FeedbackStrip", bgGo.transform, new Color(0.08f, 0.18f, 0.25f, 0.95f), new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.19f), Vector2.zero, Vector2.zero);
            _feedbackBg = fbGo.GetComponent<Image>();
            _feedbackText = CreateLabel("FeedbackTxt", fbGo.transform, font, 18, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white);
            _feedbackText.rectTransform.offsetMin = new Vector2(14f, 2f);
            _feedbackText.rectTransform.offsetMax = new Vector2(-14f, -2f);

            // Hint footer
            _hintText = CreateLabel("HintFooter", bgGo.transform, font, 17, FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.68f, 0.92f, 0.96f, 1f));
            _hintText.rectTransform.anchorMin = new Vector2(0.03f, 0.01f);
            _hintText.rectTransform.anchorMax = new Vector2(0.97f, 0.075f);
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.rectTransform.anchorMin = anchorMin;
            img.rectTransform.anchorMax = anchorMax;
            img.rectTransform.offsetMin = offsetMin;
            img.rectTransform.offsetMax = offsetMax;
            return go;
        }

        private static Text CreateLabel(string name, Transform parent, Font font, int size, FontStyle style, TextAnchor align, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
            return txt;
        }
    }
}
