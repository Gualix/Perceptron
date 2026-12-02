using System;
using System.Collections.Generic;
using Perceptron.Core.Quests;
using Perceptron.Core.State;
using Perceptron.Gameplay.Session;
using Perceptron.XR;
using UnityEngine;
using UnityEngine.UI;

namespace Perceptron.Gameplay.UI
{
    /// <summary>
    /// Focus-navigable World-Space Inventory & Quest Log ([Y] button).
    /// Displays active Act I objective, collected crystals/notes/badges, and a quick local Save button.
    /// Operated with Left Stick Up/Down + [A] Inspect/Save + [B / Y] Close.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldSpaceInventoryPanel : MonoBehaviour
    {
        private const int MaxVisibleRows = 5;
        private const float NavRepeatDelay = 0.20f;

        [SerializeField] private float floatDistanceMeters = 1.65f;
        [SerializeField] private float verticalOffsetMeters = -0.06f;

        private Canvas _canvas;
        private Text _objectiveText;
        private Text _detailText;
        private Text _hintText;

        private readonly Image[] _rowBorders = new Image[MaxVisibleRows];
        private readonly Image[] _rowBgs = new Image[MaxVisibleRows];
        private readonly Text[] _rowNames = new Text[MaxVisibleRows];
        private readonly Text[] _rowQuantities = new Text[MaxVisibleRows];

        private Image _saveBtnBorder;
        private Image _saveBtnBg;
        private Text _saveBtnLabel;

        private readonly List<KeyValuePair<string, int>> _cachedEntries = new List<KeyValuePair<string, int>>(12);
        private PerceptronGameSession _session;
        private Func<bool> _saveAction;
        private int _cursorIndex; // 0..(_cachedEntries.Count - 1) or SaveSlotIndex
        private float _navCooldown;

        private static readonly Color FocusBorder = new Color(0.98f, 0.84f, 0.25f, 1f);
        private static readonly Color IdleBorder = new Color(0.18f, 0.30f, 0.38f, 0.90f);

        public bool IsOpen => _canvas != null && _canvas.gameObject.activeSelf;

        private void Awake()
        {
            BuildUi();
            Close();
        }

        public void Open(PerceptronGameSession session, Func<bool> saveCallback)
        {
            if (_canvas == null) BuildUi();
            _session = session;
            _saveAction = saveCallback;
            _navCooldown = 0.15f;

            RebuildItemList();
            _cursorIndex = 0;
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

            int visibleItems = Mathf.Min(_cachedEntries.Count, MaxVisibleRows);
            int totalSlots = visibleItems + 1; // Last slot = Save button
            int saveSlot = visibleItems;

            if (_navCooldown > 0f) _navCooldown -= dt;
            if (_navCooldown <= 0f && Mathf.Abs(moveAxis.y) > 0.48f)
            {
                int step = moveAxis.y < 0f ? 1 : -1;
                _cursorIndex = (_cursorIndex + step + totalSlots) % totalSlots;
                _navCooldown = NavRepeatDelay;
                RefreshVisuals(null);
            }

            if (confirmPressed)
            {
                if (_cursorIndex == saveSlot)
                {
                    bool ok = _saveAction != null && _saveAction.Invoke();
                    RefreshVisuals(ok
                        ? "✓ Progreso guardado localmente en JSON con copia de seguridad (.bak)."
                        : "No fue posible escribir el archivo de guardado.");
                }
                else
                {
                    RefreshVisuals(null);
                }
            }
        }

        private void RebuildItemList()
        {
            _cachedEntries.Clear();
            if (_session == null) return;
            foreach (KeyValuePair<string, int> kv in _session.Inventory.ExportItems())
            {
                if (kv.Value > 0) _cachedEntries.Add(kv);
            }
            _cachedEntries.Sort((a, b) => string.Compare(a.Key, b.Key, StringComparison.OrdinalIgnoreCase));
        }

        private void RefreshVisuals(string customDetail)
        {
            ActOneStep step = _session != null
                ? ActOneQuestEvaluator.EvaluateStep(_session.Flags, _session.Agents)
                : ActOneStep.CheckBrokenTerminal;
            _objectiveText.text = $"OBJETIVO ACTUAL: {ActOneQuestEvaluator.GetObjectiveSpanish(step)}";

            int visibleItems = Mathf.Min(_cachedEntries.Count, MaxVisibleRows);
            int saveSlot = visibleItems;

            for (int i = 0; i < MaxVisibleRows; i++)
            {
                if (i < visibleItems)
                {
                    _rowBorders[i].gameObject.SetActive(true);
                    bool focused = _cursorIndex == i;
                    ItemCatalogEntry desc = InventoryCatalog.Describe(_cachedEntries[i].Key);

                    _rowBorders[i].color = focused ? FocusBorder : IdleBorder;
                    _rowBgs[i].color = focused ? new Color(0.12f, 0.25f, 0.33f, 0.98f) : new Color(0.08f, 0.16f, 0.22f, 0.94f);
                    _rowNames[i].text = desc.DisplayNameSpanish;
                    _rowQuantities[i].text = $"x{_cachedEntries[i].Value}";
                }
                else
                {
                    _rowBorders[i].gameObject.SetActive(false);
                }
            }

            bool saveFocused = _cursorIndex == saveSlot;
            _saveBtnBorder.color = saveFocused ? FocusBorder : IdleBorder;
            _saveBtnBg.color = saveFocused ? new Color(0.14f, 0.48f, 0.56f, 1f) : new Color(0.10f, 0.32f, 0.40f, 0.95f);
            _saveBtnLabel.text = "GUARDAR PARTIDA LOCALMENTE";

            if (!string.IsNullOrEmpty(customDetail))
            {
                _detailText.text = customDetail;
            }
            else if (visibleItems == 0 && _cursorIndex == saveSlot)
            {
                _detailText.text = "Tu mochila de campo está vacía. Explora Aldea Brisa, escanea con Nimbo o repara terminales para obtener cristales.";
            }
            else if (_cursorIndex >= 0 && _cursorIndex < visibleItems)
            {
                ItemCatalogEntry desc = InventoryCatalog.Describe(_cachedEntries[_cursorIndex].Key);
                _detailText.text = desc.DescriptionSpanish;
            }
            else
            {
                _detailText.text = "Guarda tu posición, Agentes adquiridos, afinidad y banderas del Archipiélago en disco local.";
            }

            _hintText.text = "[Stick Izq.] Subir / Bajar   ·   [A] Confirmar   ·   [B / Y] Cerrar";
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
            GameObject root = new GameObject("Perceptron_InventoryCanvas");
            root.transform.SetParent(transform, false);
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rt = _canvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(820f, 460f);
            rt.localScale = Vector3.one * 0.00142f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GameObject bg = MakeBox("Bg", root.transform, new Color(0.05f, 0.11f, 0.16f, 0.96f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject hdr = MakeBox("Header", bg.transform, new Color(0.24f, 0.62f, 0.46f, 1f), new Vector2(0f, 0.87f), Vector2.one, Vector2.zero, Vector2.zero);

            Text title = MakeText("Title", hdr.transform, font, 25, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
            title.text = "CUADERNO DE CAMPO E INVENTARIO";
            title.rectTransform.offsetMin = new Vector2(22f, 2f);
            title.rectTransform.offsetMax = new Vector2(-22f, -2f);

            GameObject objStrip = MakeBox("ObjectiveBox", bg.transform, new Color(0.09f, 0.21f, 0.27f, 0.98f), new Vector2(0.035f, 0.74f), new Vector2(0.965f, 0.85f), Vector2.zero, Vector2.zero);
            _objectiveText = MakeText("ObjTxt", objStrip.transform, font, 18, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.98f, 0.88f, 0.45f, 1f));
            _objectiveText.rectTransform.offsetMin = new Vector2(16f, 2f);
            _objectiveText.rectTransform.offsetMax = new Vector2(-16f, -2f);

            for (int i = 0; i < MaxVisibleRows; i++)
            {
                float yTop = 0.71f - i * 0.088f;
                float yBot = yTop - 0.076f;
                GameObject rBorder = MakeBox($"Row_{i}", bg.transform, IdleBorder, new Vector2(0.035f, yBot), new Vector2(0.965f, yTop), Vector2.zero, Vector2.zero);
                _rowBorders[i] = rBorder.GetComponent<Image>();

                GameObject rBg = MakeBox("Inner", rBorder.transform, Color.black, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
                _rowBgs[i] = rBg.GetComponent<Image>();

                _rowNames[i] = MakeText("Name", rBg.transform, font, 19, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
                _rowNames[i].rectTransform.anchorMin = new Vector2(0.03f, 0f);
                _rowNames[i].rectTransform.anchorMax = new Vector2(0.80f, 1f);

                _rowQuantities[i] = MakeText("Qty", rBg.transform, font, 19, FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.55f, 0.96f, 0.78f, 1f));
                _rowQuantities[i].rectTransform.anchorMin = new Vector2(0.80f, 0f);
                _rowQuantities[i].rectTransform.anchorMax = new Vector2(0.97f, 1f);
            }

            GameObject svBorder = MakeBox("SaveBtnBorder", bg.transform, IdleBorder, new Vector2(0.25f, 0.175f), new Vector2(0.75f, 0.265f), Vector2.zero, Vector2.zero);
            _saveBtnBorder = svBorder.GetComponent<Image>();
            GameObject svBg = MakeBox("SaveBtnBg", svBorder.transform, Color.cyan, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            _saveBtnBg = svBg.GetComponent<Image>();
            _saveBtnLabel = MakeText("SaveTxt", svBg.transform, font, 19, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            GameObject detBox = MakeBox("DetailStrip", bg.transform, new Color(0.08f, 0.16f, 0.22f, 0.96f), new Vector2(0.035f, 0.075f), new Vector2(0.965f, 0.16f), Vector2.zero, Vector2.zero);
            _detailText = MakeText("DetTxt", detBox.transform, font, 17, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white);
            _detailText.rectTransform.offsetMin = new Vector2(14f, 2f);
            _detailText.rectTransform.offsetMax = new Vector2(-14f, -2f);

            _hintText = MakeText("Hint", bg.transform, font, 17, FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.68f, 0.92f, 0.96f, 1f));
            _hintText.rectTransform.anchorMin = new Vector2(0.035f, 0.012f);
            _hintText.rectTransform.anchorMax = new Vector2(0.965f, 0.068f);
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
