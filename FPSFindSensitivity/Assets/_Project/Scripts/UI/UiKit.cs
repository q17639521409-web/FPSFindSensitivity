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

        /// <summary>滑块：PanelPressed 轨道 + Accent 填充 + TextPrimary 手柄（16×20）。
        /// 根 anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(width,20)。
        /// 轨道/填充 raycastTarget=false；手柄 raycastTarget=true。调用方自行重定位。</summary>
        public static UnityEngine.UI.Slider CreateSlider(string name, Transform parent, float min, float max, float value, float width, UnityEngine.Events.UnityAction<float> onValueChanged)
        {
            var rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, 20f);

            // 轨道铺满根节点，不接收射线（射线只落在手柄上）
            var background = CreateImage("Background", rect, UiTheme.PanelPressed);
            Stretch(background.rectTransform);

            // 填充区左右各内缩 5，避免填充盖住轨道端点
            var fillArea = CreateRect("Fill Area", rect);
            fillArea.anchorMin = Vector2.zero;
            fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = new Vector2(5f, 0f);
            fillArea.offsetMax = new Vector2(-5f, 0f);

            var fill = CreateImage("Fill", fillArea, UiTheme.Accent);
            var fillRect = fill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.sizeDelta = Vector2.zero; // 宽度由 Slider 驱动

            var handleArea = CreateRect("Handle Slide Area", rect);
            Stretch(handleArea);

            var handle = CreateImage("Handle", handleArea, UiTheme.TextPrimary);
            handle.raycastTarget = true; // 手柄是唯一接收射线的图形
            var handleRect = handle.rectTransform;
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(16f, 20f);

            var slider = rect.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.targetGraphic = handle;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            slider.wholeNumbers = false;
            slider.transition = Selectable.Transition.ColorTint;
            var colors = slider.colors;
            colors.normalColor = UiTheme.TextPrimary;
            colors.highlightedColor = Color.white;
            colors.pressedColor = UiTheme.PanelHover;
            colors.disabledColor = new Color(UiTheme.TextPrimary.r, UiTheme.TextPrimary.g, UiTheme.TextPrimary.b, 0.5f);
            colors.colorMultiplier = 1f;
            slider.colors = colors;

            if (onValueChanged != null)
            {
                slider.onValueChanged.AddListener(onValueChanged);
            }
            return slider;
        }

        /// <summary>分段按钮行：labels.Length 个等宽按钮横排（总宽 width、高 height）。
        /// labels 为 null 或空 → 返回 null。selectedIndex 越界按 0 处理。
        /// 点击第 i 项：先 SetSelected(i) 再回调 onSelect(i)（null 不回调）。
        /// 根 anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(width,height)。</summary>
        public static SegmentedControl CreateSegmented(string name, Transform parent, string[] labels, float width, float height, int selectedIndex, UnityEngine.Events.UnityAction<int> onSelect)
        {
            if (labels == null || labels.Length == 0)
            {
                return null;
            }
            if (selectedIndex < 0 || selectedIndex >= labels.Length)
            {
                selectedIndex = 0;
            }

            var rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);

            float segW = width / labels.Length;
            var backgrounds = new Image[labels.Length];
            var texts = new TextMeshProUGUI[labels.Length];
            var control = new SegmentedControl(backgrounds, texts);

            for (int i = 0; i < labels.Length; i++)
            {
                var segRect = CreateRect("Segment" + i, rect);
                segRect.anchorMin = new Vector2(0f, 0.5f);
                segRect.anchorMax = new Vector2(0f, 0.5f);
                segRect.pivot = new Vector2(0f, 0.5f);
                segRect.anchoredPosition = new Vector2(i * segW, 0f);
                segRect.sizeDelta = new Vector2(segW - 2f, height); // 段间 2px 缝

                var image = segRect.gameObject.AddComponent<Image>();
                image.color = UiTheme.Panel;
                image.raycastTarget = true; // 段根 Image 接收射线
                backgrounds[i] = image;

                var button = segRect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                // 不用 ColorTint：指针离开会把 targetGraphic 重置为 normalColor，覆盖选中琥珀底；选中态全由 SetSelected 驱动
                button.transition = Selectable.Transition.None;

                var text = CreateText("Label", segRect, labels[i], UiTheme.FontBody, UiTheme.TextSecondary, TextAlignmentOptions.Center);
                Stretch(text.rectTransform);
                texts[i] = text;

                int idx = i; // 闭包捕获局部副本，避免共享循环变量
                button.onClick.AddListener(() =>
                {
                    control.SetSelected(idx);
                    if (onSelect != null)
                    {
                        onSelect(idx);
                    }
                });
            }

            control.SetSelected(selectedIndex);
            return control;
        }

        /// <summary>色块行：colors.Length 个 swatchSize×swatchSize 色块横排、间距 gap。
        /// colors 为 null 或空 → 返回 null。selectedIndex 越界按 0 处理。
        /// 每色块预建 Outline（effectColor=Accent、effectDistance=(2,-2)），选中 enabled=true 其余 false。
        /// 点击第 i 项：先 SetSelected(i) 再回调 onSelect(i)。
        /// 根 anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(总宽,swatchSize)。</summary>
        public static SwatchRow CreateSwatchRow(string name, Transform parent, Color[] colors, int selectedIndex, float swatchSize, float gap, UnityEngine.Events.UnityAction<int> onSelect)
        {
            if (colors == null || colors.Length == 0)
            {
                return null;
            }
            if (selectedIndex < 0 || selectedIndex >= colors.Length)
            {
                selectedIndex = 0;
            }

            float totalWidth = colors.Length * swatchSize + (colors.Length - 1) * gap;
            var rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(totalWidth, swatchSize);

            var outlines = new Outline[colors.Length];
            var row = new SwatchRow(outlines);

            for (int i = 0; i < colors.Length; i++)
            {
                var swatchRect = CreateRect("Swatch" + i, rect);
                swatchRect.anchorMin = new Vector2(0f, 0.5f);
                swatchRect.anchorMax = new Vector2(0f, 0.5f);
                swatchRect.pivot = new Vector2(0f, 0.5f);
                swatchRect.anchoredPosition = new Vector2(i * (swatchSize + gap), 0f);
                swatchRect.sizeDelta = new Vector2(swatchSize, swatchSize);

                var image = swatchRect.gameObject.AddComponent<Image>();
                image.color = colors[i];
                image.raycastTarget = true; // 色块根 Image 接收射线

                // 预建描边，选中态只切 enabled，运行期零分配
                var outline = swatchRect.gameObject.AddComponent<Outline>();
                outline.effectColor = UiTheme.Accent;
                outline.effectDistance = new Vector2(2f, -2f);
                outline.enabled = false;
                outlines[i] = outline;

                var button = swatchRect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None; // 选中态全靠 Outline

                int idx = i; // 闭包捕获局部副本
                button.onClick.AddListener(() =>
                {
                    row.SetSelected(idx);
                    if (onSelect != null)
                    {
                        onSelect(idx);
                    }
                });
            }

            row.SetSelected(selectedIndex);
            return row;
        }

        /// <summary>数值/文本输入框：Panel 底 + Border 描边 + 左对齐 TMP 文本（内缩 12）。
        /// 根 Image raycastTarget=true；文本 raycastTarget=false。
        /// 根 anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(width,height)。
        /// characterLimit&lt;=0 表示不限。onEndEdit 为 null 不挂。</summary>
        public static TMPro.TMP_InputField CreateInputField(string name, Transform parent, string text, float width, float height, int characterLimit, TMPro.TMP_InputField.ContentType contentType, UnityEngine.Events.UnityAction<string> onEndEdit)
        {
            var image = CreateImage(name, parent, UiTheme.Panel);
            image.raycastTarget = true; // 输入框根 Image 接收射线
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);

            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = UiTheme.Border;
            outline.effectDistance = new Vector2(1f, -1f);

            var tmp = CreateText("Text", rect, text, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            Stretch(tmp.rectTransform);
            tmp.rectTransform.offsetMin = new Vector2(12f, 0f);
            tmp.rectTransform.offsetMax = new Vector2(-12f, 0f);

            var input = rect.gameObject.AddComponent<TMPro.TMP_InputField>();
            input.textComponent = tmp;
            input.textViewport = tmp.rectTransform; // 无独立 Viewport，直接用文本矩形
            input.text = text;
            input.characterLimit = characterLimit > 0 ? characterLimit : 0; // TMP 用 0 表示不限
            input.contentType = contentType;
            input.caretColor = UiTheme.Accent;
            input.selectionColor = UiTheme.IntervalBand;
            input.caretWidth = 2;

            if (onEndEdit != null)
            {
                input.onEndEdit.AddListener(onEndEdit);
            }
            return input;
        }

        /// <summary>开关：24×24 勾选框（PanelPressed 底+Border 描边，选中显示 Accent 内芯）+ 右侧标签。
        /// 根 anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(220,28)。
        /// 勾选框 raycastTarget=true，其余 false。onValueChanged 为 null 不挂。</summary>
        public static UnityEngine.UI.Toggle CreateToggle(string name, Transform parent, string label, bool value, UnityEngine.Events.UnityAction<bool> onValueChanged)
        {
            var rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(220f, 28f);

            var box = CreateImage("Box", rect, UiTheme.PanelPressed);
            box.raycastTarget = true; // 勾选框是唯一接收射线的图形
            var boxRect = box.rectTransform;
            boxRect.anchorMin = new Vector2(0f, 0.5f);
            boxRect.anchorMax = new Vector2(0f, 0.5f);
            boxRect.pivot = new Vector2(0f, 0.5f);
            boxRect.anchoredPosition = Vector2.zero;
            boxRect.sizeDelta = new Vector2(24f, 24f);

            var boxOutline = box.gameObject.AddComponent<Outline>();
            boxOutline.effectColor = UiTheme.Border;
            boxOutline.effectDistance = new Vector2(1f, -1f);

            // 内芯四边内缩 4，Toggle Fade 控制显隐
            var checkmark = CreateImage("Checkmark", boxRect, UiTheme.Accent);
            Stretch(checkmark.rectTransform);
            checkmark.rectTransform.offsetMin = new Vector2(4f, 4f);
            checkmark.rectTransform.offsetMax = new Vector2(-4f, -4f);

            var text = CreateText("Label", rect, label, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            var textRect = text.rectTransform;
            textRect.anchorMin = new Vector2(0f, 0.5f);
            textRect.anchorMax = new Vector2(0f, 0.5f);
            textRect.pivot = new Vector2(0f, 0.5f);
            textRect.anchoredPosition = new Vector2(36f, 0f);
            textRect.sizeDelta = new Vector2(180f, 28f);

            var toggle = rect.gameObject.AddComponent<UnityEngine.UI.Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = checkmark;
            toggle.toggleTransition = UnityEngine.UI.Toggle.ToggleTransition.Fade;
            toggle.isOn = value; // 先置初值再挂监听，避免构建期误触发回调

            if (onValueChanged != null)
            {
                toggle.onValueChanged.AddListener(onValueChanged);
            }
            return toggle;
        }

        /// <summary>把 CreateButton 产物升级为主按钮：底=Accent、hover=亮琥珀、pressed=暗琥珀、标签=Background 深色。
        /// button 为 null 直接 return。仅构建期/Open 调用。</summary>
        public static void StylePrimary(UnityEngine.UI.Button button)
        {
            if (button == null)
            {
                return;
            }

            var image = button.targetGraphic as Image;
            if (image != null)
            {
                image.color = UiTheme.Accent;
            }

            var colors = button.colors;
            colors.normalColor = UiTheme.Accent;
            colors.highlightedColor = new Color(
                Mathf.Clamp01(UiTheme.Accent.r * 1.15f),
                Mathf.Clamp01(UiTheme.Accent.g * 1.15f),
                Mathf.Clamp01(UiTheme.Accent.b * 1.15f),
                1f);
            colors.pressedColor = UiTheme.Accent * 0.8f;
            colors.disabledColor = new Color(UiTheme.Accent.r, UiTheme.Accent.g, UiTheme.Accent.b, 0.5f);
            colors.colorMultiplier = 1f;
            button.colors = colors;

            // 深色标签衬琥珀底；找不到节点跳过，兼容无标签按钮
            var labelTransform = button.transform.Find("Label");
            if (labelTransform != null)
            {
                var label = labelTransform.GetComponent<TextMeshProUGUI>();
                if (label != null)
                {
                    label.color = UiTheme.Background;
                }
            }

            // 刻度条改深色衬琥珀底
            var barTransform = button.transform.Find("AccentBar");
            if (barTransform != null)
            {
                var bar = barTransform.GetComponent<Image>();
                if (bar != null)
                {
                    bar.color = UiTheme.Background;
                }
            }
        }
    }

    /// <summary>分段选择控件（构建期创建，点击回调驱动 SetSelected）。</summary>
    public sealed class SegmentedControl
    {
        private readonly Image[] _backgrounds;
        private readonly TextMeshProUGUI[] _labels;

        /// <summary>当前选中下标。</summary>
        public int SelectedIndex { get; private set; }

        internal SegmentedControl(Image[] backgrounds, TextMeshProUGUI[] labels)
        {
            _backgrounds = backgrounds;
            _labels = labels;
        }

        /// <summary>切换选中项：仅改颜色（选中=Accent 底+Background 色字，未选=Panel 底+TextSecondary 字），零分配；越界直接 return。</summary>
        public void SetSelected(int index)
        {
            if (index < 0 || index >= _backgrounds.Length)
            {
                return;
            }
            SelectedIndex = index;
            for (int i = 0; i < _backgrounds.Length; i++)
            {
                bool selected = i == index;
                _backgrounds[i].color = selected ? UiTheme.Accent : UiTheme.Panel;
                _labels[i].color = selected ? UiTheme.Background : UiTheme.TextSecondary;
            }
        }
    }

    /// <summary>色块行（构建期创建）。</summary>
    public sealed class SwatchRow
    {
        private readonly Outline[] _outlines;

        /// <summary>当前选中下标。</summary>
        public int SelectedIndex { get; private set; }

        internal SwatchRow(Outline[] outlines)
        {
            _outlines = outlines;
        }

        /// <summary>切换选中项：仅切换各 Outline.enabled（选中=琥珀描边），零分配；越界直接 return。</summary>
        public void SetSelected(int index)
        {
            if (index < 0 || index >= _outlines.Length)
            {
                return;
            }
            SelectedIndex = index;
            for (int i = 0; i < _outlines.Length; i++)
            {
                _outlines[i].enabled = i == index;
            }
        }
    }
}