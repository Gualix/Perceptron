using Perceptron.Core.Agents;
using Perceptron.Gameplay.Session;
using Perceptron.XR;
using UnityEngine;
using UnityEngine.UI;

namespace Perceptron.Gameplay.UI
{
    /// <summary>
    /// Focus-navigable World-Space Agents Menu ([X] button) displaying all 8 Synthetic Agent slots (2x4 grid).
    /// Operated with Left Stick + [A] Select Companion + [B / X] Close.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldSpaceAgentsMenuPanel : MonoBehaviour
    {
        private const int AgentSlotCount = 8;
        private const int Columns = 4;
        private const float NavRepeatDelay = 0.20f;

        [SerializeField] private float floatDistanceMeters = 1.65f;
        [SerializeField] private float verticalOffsetMeters = -0.06f;

        private Canvas _canvas;
        private Text _headerCountText;
        private Text _detailTitleText;
        private Text _detailBodyText;
        private Text _hintText;

        private readonly Image[] _slotBorders = new Image[AgentSlotCount];
        private readonly Image[] _slotBgs = new Image[AgentSlotCount];
        private readonly Image[] _slotColorBadges = new Image[AgentSlotCount];
        private readonly Text[] _slotNames = new Text[AgentSlotCount];
        private readonly Text[] _slotSubtitles = new Text[AgentSlotCount];

        private PerceptronGameSession _session;
        private int _cursorIndex;
        private float _navCooldown;

        private static readonly Color FocusBorder = new Color(0.98f, 0.84f, 0.25f, 1f);
        private static readonly Color ActiveBorder = new Color(0.24f, 0.88f, 0.62f, 1f);
        private static readonly Color IdleBorder = new Color(0.18f, 0.30f, 0.38f, 0.90f);

        public bool IsOpen => _canvas != null && _canvas.gameObject.activeSelf;
        public int CursorIndex => _cursorIndex;

        private void Awake()
        {
            BuildUi();
            Close();
        }

        public void Open(PerceptronGameSession session)
        {
            if (_canvas == null) BuildUi();
            _session = session;
            _cursorIndex = 0;
            _navCooldown = 0.15f;

            AgentInstance follower = _session?.Agents.GetActiveFollower();
            if (follower != null) _cursorIndex = (int)follower.Id;

            RefreshVisuals(null);
            PositionInFrontOfViewer();
            _canvas.gameObject.SetActive(true);
        }

        public void Close()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        public void HandleInput(Vector2 moveAxis, bool confirmPressed, bool cancelOrTogglePressed, float dt)
        {
            if (!IsOpen) return;

            if (cancelOrTogglePressed)
            {
                Close();
                return;
            }

            if (_navCooldown > 0f) _navCooldown -= dt;
            if (_navCooldown <= 0f)
            {
                int col = _cursorIndex % Columns;
                int row = _cursorIndex / Columns;
                bool moved = false;

                if (Mathf.Abs(moveAxis.x) > 0.48f && Mathf.Abs(moveAxis.x) >= Mathf.Abs(moveAxis.y))
                {
                    col = (col + (moveAxis.x > 0f ? 1 : -1) + Columns) % Columns;
                    moved = true;
                }
                else if (Mathf.Abs(moveAxis.y) > 0.48f)
                {
                    row = (row + 1) % 2;
                    moved = true;
                }

                if (moved)
                {
                    _cursorIndex = row * Columns + col;
                    _navCooldown = NavRepeatDelay;
                    RefreshVisuals(null);
                }
            }

            if (confirmPressed && _session != null)
            {
                AgentId focusedId = (AgentId)_cursorIndex;
                AgentInstance inst = _session.Agents.Get(focusedId);
                if (inst != null && inst.IsAcquired)
                {
                    _session.Agents.SetFollower(focusedId);
                    _session.NotifyChanged();
                    RefreshVisuals($"¡{AgentCatalog.GetInfo(focusedId).Name} es ahora tu compañero activo!");
                }
                else
                {
                    RefreshVisuals("Este Agente Sintético aún no ha sido localizado en el Archipiélago.");
                }
            }
        }

        private void RefreshVisuals(string statusOverride)
        {
            int acquiredTotal = _session != null ? _session.Agents.AcquiredCount : 0;
            _headerCountText.text = $"AGENTES SINTÉTICOS  ·  {acquiredTotal}/8 ADQUIRIDOS";

            for (int i = 0; i < AgentSlotCount; i++)
            {
                AgentId id = (AgentId)i;
                AgentCatalogEntry meta = AgentCatalog.GetInfo(id);
                AgentInstance inst = _session?.Agents.Get(id);
                bool acquired = inst != null && inst.IsAcquired;
                bool following = inst != null &&
                                 (inst.LifecycleState == AgentLifecycleState.Following ||
                                  inst.LifecycleState == AgentLifecycleState.SkillActive);
                bool focused = i == _cursorIndex;

                _slotBorders[i].color = focused ? FocusBorder : (following ? ActiveBorder : IdleBorder);
                _slotBgs[i].color = acquired
                    ? new Color(0.09f, 0.19f, 0.26f, 0.96f)
                    : new Color(0.06f, 0.10f, 0.14f, 0.92f);

                ColorUtility.TryParseHtmlString(meta.HexColor, out Color sigColor);
                _slotColorBadges[i].color = acquired ? sigColor : new Color(0.22f, 0.28f, 0.34f, 0.8f);
                _slotNames[i].text = acquired ? meta.Name.ToUpperInvariant() : "???";
                _slotSubtitles[i].text = acquired
                    ? (following ? $"★ Siguiendo · {AgentCatalog.GetStageSpanish(inst.Stage)}" : AgentCatalog.GetStageSpanish(inst.Stage))
                    : "Sin señal";
                _slotSubtitles[i].color = following
                    ? new Color(0.45f, 0.98f, 0.72f, 1f)
                    : new Color(0.72f, 0.82f, 0.88f, 0.9f);
            }

            AgentId selId = (AgentId)_cursorIndex;
            AgentCatalogEntry selMeta = AgentCatalog.GetInfo(selId);
            AgentInstance selInst = _session?.Agents.Get(selId);

            if (selInst != null && selInst.IsAcquired)
            {
                int nextTarget = selInst.Stage == AgentStage.Nucleus
                    ? AgentInstance.SpecialistAffinityThreshold
                    : AgentInstance.MasterAffinityThreshold;
                _detailTitleText.text = $"{selMeta.Name.ToUpperInvariant()}  ·  Etapa: {AgentCatalog.GetStageSpanish(selInst.Stage)}  ·  Especialidad: {selMeta.SpecialtySpanish}";
                _detailBodyText.text = string.IsNullOrEmpty(statusOverride)
                    ? $"Afinidad: {selInst.Affinity}/{nextTarget}   ·   XP: {selInst.Experience}   ·   Habilidad [Gatillo Der.]: {selMeta.SkillSpanish}"
                    : statusOverride;
            }
            else
            {
                _detailTitleText.text = $"NÚCLEO NO DESCUBIERTO  ·  Especialidad: {selMeta.SpecialtySpanish}";
                _detailBodyText.text = string.IsNullOrEmpty(statusOverride)
                    ? "Explora nuevas islas del Archipiélago Sintético para rescatar y sincronizar este Agente."
                    : statusOverride;
            }

            _hintText.text = "[Stick Izq.] Mover foco   ·   [A] Elegir Compañero   ·   [B / X] Cerrar";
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
            GameObject root = new GameObject("Perceptron_AgentsMenuCanvas");
            root.transform.SetParent(transform, false);
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rt = _canvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(860f, 460f);
            rt.localScale = Vector3.one * 0.00142f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GameObject bg = MakeBox("Bg", root.transform, new Color(0.05f, 0.11f, 0.16f, 0.96f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject hdr = MakeBox("Header", bg.transform, new Color(0.14f, 0.65f, 0.76f, 1f), new Vector2(0f, 0.87f), Vector2.one, Vector2.zero, Vector2.zero);

            _headerCountText = MakeText("HeaderTxt", hdr.transform, font, 25, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
            _headerCountText.rectTransform.offsetMin = new Vector2(22f, 2f);
            _headerCountText.rectTransform.offsetMax = new Vector2(-22f, -2f);

            float marginX = 0.035f, gapX = 0.018f;
            float cardW = (1f - marginX * 2f - gapX * (Columns - 1)) / Columns;

            for (int i = 0; i < AgentSlotCount; i++)
            {
                int col = i % Columns;
                int row = i / Columns;
                float x0 = marginX + col * (cardW + gapX);
                float x1 = x0 + cardW;
                float y1 = row == 0 ? 0.83f : 0.54f;
                float y0 = row == 0 ? 0.57f : 0.28f;

                GameObject bGo = MakeBox($"Slot_{i}", bg.transform, IdleBorder, new Vector2(x0, y0), new Vector2(x1, y1), Vector2.zero, Vector2.zero);
                _slotBorders[i] = bGo.GetComponent<Image>();

                GameObject inGo = MakeBox("Inner", bGo.transform, Color.black, Vector2.zero, Vector2.one, new Vector2(3.5f, 3.5f), new Vector2(-3.5f, -3.5f));
                _slotBgs[i] = inGo.GetComponent<Image>();

                GameObject badgeGo = MakeBox("Badge", inGo.transform, Color.white, new Vector2(0.08f, 0.56f), new Vector2(0.28f, 0.88f), Vector2.zero, Vector2.zero);
                _slotColorBadges[i] = badgeGo.GetComponent<Image>();

                _slotNames[i] = MakeText("Name", inGo.transform, font, 20, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
                _slotNames[i].rectTransform.anchorMin = new Vector2(0.33f, 0.52f);
                _slotNames[i].rectTransform.anchorMax = new Vector2(0.95f, 0.90f);

                _slotSubtitles[i] = MakeText("Sub", inGo.transform, font, 15, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
                _slotSubtitles[i].rectTransform.anchorMin = new Vector2(0.08f, 0.10f);
                _slotSubtitles[i].rectTransform.anchorMax = new Vector2(0.95f, 0.46f);
            }

            GameObject detailBox = MakeBox("DetailBox", bg.transform, new Color(0.08f, 0.16f, 0.23f, 0.98f), new Vector2(0.035f, 0.085f), new Vector2(0.965f, 0.245f), Vector2.zero, Vector2.zero);
            _detailTitleText = MakeText("DetailTitle", detailBox.transform, font, 19, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.98f, 0.86f, 0.38f, 1f));
            _detailTitleText.rectTransform.anchorMin = new Vector2(0.025f, 0.52f);
            _detailTitleText.rectTransform.anchorMax = new Vector2(0.975f, 0.94f);

            _detailBodyText = MakeText("DetailBody", detailBox.transform, font, 17, FontStyle.Normal, TextAnchor.MiddleLeft, Color.white);
            _detailBodyText.rectTransform.anchorMin = new Vector2(0.025f, 0.06f);
            _detailBodyText.rectTransform.anchorMax = new Vector2(0.975f, 0.50f);

            _hintText = MakeText("Hint", bg.transform, font, 17, FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.68f, 0.92f, 0.96f, 1f));
            _hintText.rectTransform.anchorMin = new Vector2(0.035f, 0.015f);
            _hintText.rectTransform.anchorMax = new Vector2(0.965f, 0.075f);
        }

        private static GameObject MakeBox(string name, Transform parent, Color color, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.rectTransform.anchorMin = min;
            img.rectTransform.anchorMax = max;
            img.rectTransform.offsetMin = offMin;
            img.rectTransform.offsetMax = offMax;
            return go;
        }

        private static Text MakeText(string name, Transform parent, Font font, int size, FontStyle style, TextAnchor align, Color color)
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
