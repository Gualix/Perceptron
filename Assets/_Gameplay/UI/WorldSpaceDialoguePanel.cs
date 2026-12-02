using Perceptron.XR;
using UnityEngine;
using UnityEngine.UI;

namespace Perceptron.Gameplay.UI
{
    /// <summary>
    /// Crisp, comfortable World-Space dialogue box floating in open air at 1.65m in front of the VR viewer
    /// (never glued to the lens and never clipping behind island buildings).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldSpaceDialoguePanel : MonoBehaviour
    {
        [SerializeField] private float floatDistanceMeters = 1.65f;
        [SerializeField] private float verticalOffsetMeters = -0.15f;

        private Canvas _canvas;
        private Text _speakerText;
        private Text _bodyText;
        private Text _hintText;

        private string[] _pages;
        private int _pageIndex;

        public bool IsOpen => _canvas != null && _canvas.gameObject.activeSelf;

        private void Awake()
        {
            BuildUi();
            Close();
        }

        public void Open(string speaker, string[] pages)
        {
            if (_canvas == null) BuildUi();
            _pages = (pages != null && pages.Length > 0) ? pages : new[] { "..." };
            _pageIndex = 0;

            _speakerText.text = string.IsNullOrWhiteSpace(speaker) ? "PERCEPTRON" : speaker.ToUpperInvariant();
            RefreshCurrentPage();
            PositionInFrontOfViewer();
            _canvas.gameObject.SetActive(true);
        }

        /// <summary>
        /// Advances to the next page; returns true if still open, false when dialogue completed and closed.
        /// </summary>
        public bool AdvanceOrClose()
        {
            if (!IsOpen) return false;
            _pageIndex++;
            if (_pages != null && _pageIndex < _pages.Length)
            {
                RefreshCurrentPage();
                return true;
            }

            Close();
            return false;
        }

        public void Close()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        private void RefreshCurrentPage()
        {
            _bodyText.text = _pages[_pageIndex];
            bool hasMore = _pageIndex + 1 < _pages.Length;
            _hintText.text = hasMore ? "[A] Siguiente  ·  [B] Cerrar" : "[A / B] Cerrar";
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
            GameObject root = new GameObject("Perceptron_WorldDialogueCanvas");
            root.transform.SetParent(transform, false);
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rt = _canvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(760f, 230f);
            rt.localScale = Vector3.one * 0.00145f;

            // Deep slate backdrop
            GameObject bgGo = new GameObject("PanelBg");
            bgGo.transform.SetParent(root.transform, false);
            Image bg = bgGo.AddComponent<Image>();
            bg.color = new Color(0.055f, 0.115f, 0.165f, 0.94f);
            Stretch(bg.rectTransform);

            // Top turquoise accent strip
            GameObject barGo = new GameObject("HeaderBar");
            barGo.transform.SetParent(bgGo.transform, false);
            Image bar = barGo.AddComponent<Image>();
            bar.color = new Color(0.15f, 0.68f, 0.78f, 1f);
            bar.rectTransform.anchorMin = new Vector2(0f, 0.78f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.offsetMin = Vector2.zero;
            bar.rectTransform.offsetMax = Vector2.zero;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _speakerText = CreateText("Speaker", barGo.transform, font, 28, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
            _speakerText.rectTransform.offsetMin = new Vector2(22f, 2f);
            _speakerText.rectTransform.offsetMax = new Vector2(-22f, -2f);

            _bodyText = CreateText("Body", bgGo.transform, font, 26, FontStyle.Normal, TextAnchor.UpperLeft, new Color(0.96f, 0.98f, 0.97f, 1f));
            _bodyText.rectTransform.anchorMin = new Vector2(0f, 0.22f);
            _bodyText.rectTransform.anchorMax = new Vector2(1f, 0.74f);
            _bodyText.rectTransform.offsetMin = new Vector2(24f, 6f);
            _bodyText.rectTransform.offsetMax = new Vector2(-24f, -6f);

            _hintText = CreateText("Hint", bgGo.transform, font, 20, FontStyle.Bold, TextAnchor.LowerRight, new Color(0.68f, 0.92f, 0.96f, 1f));
            _hintText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _hintText.rectTransform.anchorMax = new Vector2(1f, 0.22f);
            _hintText.rectTransform.offsetMin = new Vector2(20f, 10f);
            _hintText.rectTransform.offsetMax = new Vector2(-24f, -4f);
        }

        private static Text CreateText(string name, Transform parent, Font font, int size, FontStyle style, TextAnchor align, Color color)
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
            Stretch(txt.rectTransform);
            return txt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
