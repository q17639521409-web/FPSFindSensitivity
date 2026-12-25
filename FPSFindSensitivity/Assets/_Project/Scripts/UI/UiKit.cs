using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>GraphiteAmber uGUI 共享构建器（批 H）：仅构建期调用（Awake/Open），逐帧路径禁用。</summary>
    public static class UiKit
    {
        /// <summary>空 RectTransform 节点，SetParent(parent, false)。</summary>
        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Image 节点：指定色、raycastTarget=false。</summary>
        public static Image CreateImage(string name, Transform parent, Color color)
        {
            var rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>中文 TMP 文本：UiTheme.Font、raycastTarget=false、enableWordWrapping=true。调用前须 UiTheme.EnsureFont()。</summary>
        public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment)
        {
            var rect = CreateRect(name, parent);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = UiTheme.Font;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            tmp.text = text;
            return tmp;
        }

        /// <summary>等宽数字 TMP 文本：UiTheme.NumberFont，其余同 CreateText。调用前须 UiTheme.EnsureNumberFont()。</summary>
        public static TextMeshProUGUI CreateNumber(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment)
        {
            var rect = CreateRect(name, parent);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = UiTheme.NumberFont;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            tmp.text = text;
            return tmp;
        }

        /// <summary>以父顶边为基准的固定坐标：anchor/pivot=(0.5,1)，anchoredPosition=(0,-top)，sizeDelta=(width,height)。</summary>
        public static void PlaceTop(RectTransform rect, float top, float width, float height)
        {
            // 以父顶边为基准的固定坐标：各分辨率下布局一致
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        /// <summary>拉伸铺满父级：anchor 0..1，offset 全 0。</summary>
        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>左侧琥珀刻度条：贴左缘、随父高度拉伸、宽 UiTheme.AccentBarWidth、raycastTarget=false。</summary>
        public static void CreateAccentBar(RectTransform parent)
        {
            // 左侧琥珀刻度条：贴左缘、随父高度拉伸
            var bar = CreateImage("AccentBar", parent, UiTheme.Accent);
            var rect = bar.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(UiTheme.AccentBarWidth, 0f);
        }

        /// <summary>面板：Panel 底色 + Outline 细边框（UiTheme.Border，effectDistance=(1,-1)）+ 可选左侧琥珀刻度条。
        /// anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(width,height)；返回根 Image（raycastTarget=false），调用方自行重定位。</summary>
        public static Image CreatePanel(string name, Transform parent, float width, float height, bool accentBar)
        {
            var image = CreateImage(name, parent, UiTheme.Panel);
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);

            // Outline 组件描 1px 细边框，避免额外边框 Image 节点
            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = UiTheme.Border;
            outline.effectDistance = new Vector2(1f, -1f);

            if (accentBar)
            {
                CreateAccentBar(rect);
            }
            return image;
        }

        /// <summary>按钮：Panel 底 + 三态 ColorTint（normal=Panel / highlighted=PanelHover / pressed=PanelPressed / disabled=Panel 半透明 0.5）
        /// + 左侧琥珀刻度条 + 左对齐标签（FontBody、TextPrimary、内缩 20、MidlineLeft）。
        /// 根 Image raycastTarget=true（唯一接收射线的图形）；anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(width,height)。
        /// onClick 经 AddListener 挂接。返回 Button。</summary>
        public static Button CreateButton(string name, Transform parent, string label, float width, float height, UnityEngine.Events.UnityAction onClick)
        {
            var rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);

            var image = rect.gameObject.AddComponent<Image>();
            image.color = UiTheme.Panel;
            image.raycastTarget = true; // 按钮根 Image 是唯一接收射线的图形

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = UiTheme.Panel;
            colors.highlightedColor = UiTheme.PanelHover;
            colors.pressedColor = UiTheme.PanelPressed;
            colors.disabledColor = new Color(UiTheme.Panel.r, UiTheme.Panel.g, UiTheme.Panel.b, 0.5f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            CreateAccentBar(rect);

            var text = CreateText("Label", rect, label, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            text.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            text.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            text.rectTransform.pivot = new Vector2(0f, 0.5f);
            text.rectTransform.anchoredPosition = new Vector2(20f, 0f);
            text.rectTransform.sizeDelta = new Vector2(width - 40f, height);
            return button;
        }

        /// <summary>根 Canvas：ScreenSpaceOverlay + 指定 sortingOrder + CanvasScaler（ScaleWithScreenSize，1920×1080，matchWidthOrHeight=0.5）+ GraphicRaycaster。
        /// 根 GameObject 名=name，无父级。enabled 初始 false（调用方守卫点亮）。返回 Canvas。</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var root = new GameObject(name);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            canvas.enabled = false; // 调用方守卫首次点亮，避免空引用闪烁；EventSystem 由调用方按需 EnsureEventSystem
            return canvas;
        }

        /// <summary>EventSystem 复用：场景已有则返回 null；否则新建 EventSystem+StandaloneInputModule 并返回该 GameObject（调用方 OnDestroy 负责 Destroy）。</summary>
        public static GameObject EnsureEventSystem()
        {
            // activeInputHandler=Both 下 StandaloneInputModule 可用；场景已有 EventSystem 则复用
            // 静态类不继承 Object，经 Object 静态入口查找
            if (Object.FindObjectOfType<EventSystem>() != null)
            {
                return null;
            }
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
            return go;
        }
    }
}