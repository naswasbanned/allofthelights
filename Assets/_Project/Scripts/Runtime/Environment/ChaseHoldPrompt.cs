using UnityEngine;
using UnityEngine.UI;

namespace AllOfTheLights
{
    /// <summary>Key for the door button in the lift (LobbyChase): faint until the player looks at the panel. Same colours as the other key hints.</summary>
    public class ChaseHoldPrompt : MonoBehaviour
    {
        private static readonly Color Plaster = new Color(0.925f, 0.910f, 0.875f, 1f), Ink = new Color(0.102f, 0.133f, 0.149f, 1f);

        private CanvasGroup _group; private RectTransform _key; private Text _label, _title;
        private float _press, _alpha; private bool _on, _aim;

        public static ChaseHoldPrompt Create(Transform parent, Font font)
        {
            var go = new GameObject("ChaseHoldPrompt");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<ChaseHoldPrompt>();
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            var scaler = go.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            p._group = go.AddComponent<CanvasGroup>(); p._group.alpha = 0f; p._group.interactable = p._group.blocksRaycasts = false;
            var round = Rounded();
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            p._key = Box("Key", go.transform, round, Plaster, new Vector2(0f, 250f), new Vector2(92f, 92f)).rectTransform;
            p._label = Label("Label", p._key, font, 46, Ink, Vector2.zero, new Vector2(150f, 92f));
            p._title = Label("Title", go.transform, font, 30, Plaster, new Vector2(0f, 174f), new Vector2(700f, 44f)); p._title.text = "CLOSE THE DOORS";
            return p;
        }

        public void Show(bool on) { _on = on; if (on) _label.text = GameSettingsManager.GetActionPromptLabel(ControlAction.Interact); }
        /// <summary>Looking at the panel: the key can be used now.</summary>
        public void Aim(bool on) => _aim = on;
        public void Pressed() => _press = 1f;

        private void Update()
        {
            float dt = Time.deltaTime;
            _alpha = Mathf.MoveTowards(_alpha, _on && !GameSettingsManager.IsGamePaused ? (_aim ? 1f : 0.30f) : 0f, dt * 7f); _group.alpha = _alpha;
            _press = Mathf.MoveTowards(_press, 0f, dt * 9f);
            float beat = _aim ? 1f + 0.05f * Mathf.Sin(Time.time * 14f) : 0.9f;
            _key.localScale = Vector3.one * (beat - 0.16f * _press);
            _key.anchoredPosition = new Vector2(0f, 250f - 7f * _press);
        }

        private static Image Box(string name, Transform parent, Sprite sprite, Color color, Vector2 at, Vector2 size)
        {
            var i = new GameObject(name).AddComponent<Image>(); i.transform.SetParent(parent, false); i.sprite = sprite; i.type = Image.Type.Sliced; i.color = color; i.raycastTarget = false; i.pixelsPerUnitMultiplier = size.y < 30f ? 3.4f : 1f;
            Place(i.rectTransform, parent, at, size); return i;
        }

        private static Text Label(string name, Transform parent, Font font, int size, Color color, Vector2 at, Vector2 box)
        {
            var t = new GameObject(name).AddComponent<Text>(); t.transform.SetParent(parent, false); t.font = font; t.fontSize = size; t.color = color; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            Place(t.rectTransform, parent, at, box); return t;
        }

        private static void Place(RectTransform r, Transform parent, Vector2 at, Vector2 size)
        {
            bool root = parent.GetComponent<Canvas>() != null;
            r.anchorMin = r.anchorMax = root ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f); r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = at; r.sizeDelta = size;
        }

        private static Sprite Rounded()
        {
            const int N = 48; const float R = 14f;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(R - x - 0.5f, x + 0.5f - (N - R))), dy = Mathf.Max(0f, Mathf.Max(R - y - 0.5f, y + 0.5f - (N - R)));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(R - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * (R + 1f));
        }
    }
}
