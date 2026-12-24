using FPSFind.Engine;
using FPSFind.Pure;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>首页（面板分区，uGUI）：标题 / 当前灵敏度 / 五按钮操作 / 底部提示；仅 Idle 且查找非活跃且设置页与历史页关闭时显示。</summary>
    public class HomePage : MonoBehaviour
    {
        private const float ColumnWidth = 640f;
        private const float TitleHeight = 44f;
        private const float TitleLineHeight = 2f;
        private const float SubtitleHeight = 24f;
        private const float SensitivityPanelHeight = 90f;
        private const float HintHeight = 40f;
        private const float TitleGap = 8f;
        private const float ButtonGap = 12f;
        private const float LabelInset = 20f;

        private const string SubtitleText = "找到你的最佳灵敏度 · 一轮 60 秒";
        private const string HintText = "训练：空格也可开局 · 查找：全程自动换灵敏度，只需每轮选更好的一档";

        private TaskRunner _runner;
        private FinderController _finder;
        private SettingsPage _settings;
        private HistoryPage _history;
        private bool _settingsWasOpen;

        private GameObject _canvasRoot;
        private Canvas _canvas;
        private GameObject _ownedEventSystem;
        private bool _visible;
        private TextMeshProUGUI _sensitivityLabel;
        private Button _quickButton;
        private Button _normalButton;
        private Button _trainButton;
        private Button _historyButton;
        private Button _settingsButton;

        private void Awake()
        {
            // 先确保中文字体可用，再一次性构建全部 uGUI 对象（构建期允许分配，热路径零 GC）
            UiTheme.EnsureFont();
            BuildUi();
        }

        private void Start()
        {
            _runner = FindObjectOfType<TaskRunner>();
            _finder = FindObjectOfType<FinderController>();
            _settings = FindObjectOfType<SettingsPage>();
            _history = FindObjectOfType<HistoryPage>();

            // interactable 守卫只在 Start 设一次：依赖组件缺失时禁用对应按钮
            _quickButton.interactable = _finder != null;
            _normalButton.interactable = _finder != null;
            _historyButton.interactable = _history != null;
            _settingsButton.interactable = _settings != null;

            ReloadSensitivity();
        }

        private void Update()
        {
            // 设置页从开到关的下一帧重载灵敏度文案（每次开关仅一次 IO，非热路径；平时仅布尔比较零 GC）
            bool open = _settings != null && _settings.IsOpen;
            if (_settingsWasOpen && !open)
            {
                ReloadSensitivity();
            }
            _settingsWasOpen = open;

            // 守卫结果与上帧不同才切 canvas.enabled（平时仅布尔比较，零 GC）
            bool visible = _runner != null && !_runner.UiSuppressed && _runner.State == TaskState.Idle
                && !(_finder != null && _finder.IsActive)
                && !(_settings != null && _settings.IsOpen)
                && !(_history != null && _history.IsOpen);
            if (visible != _visible)
            {
                _canvas.enabled = visible;
                _visible = visible;
            }
        }

        private void OnDestroy()
        {
            // 只清理自建对象；场景中已有的 EventSystem 不动
            if (_canvasRoot != null)
            {
                Destroy(_canvasRoot);
            }
            if (_ownedEventSystem != null)
            {
                Destroy(_ownedEventSystem);
            }
        }

        private void ReloadSensitivity()
        {
            var s = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);
            double cm = GameProfiles.ToCmPer360(s.gameProfile, s.dpi, s.sensitivity);
            double cs2 = GameProfiles.ToGameSensitivity("cs2", s.dpi, cm);
            double valorant = GameProfiles.ToGameSensitivity("valorant", s.dpi, cm);
            _sensitivityLabel.text = $"当前灵敏度 {cm:F2} cm/360（DPI {s.dpi}）\nCS2 {cs2:F3} ｜ Valorant {valorant:F3}";
        }

        private void BuildUi()
        {
            _canvasRoot = new GameObject("HomeCanvas");
            _canvas = _canvasRoot.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            var scaler = _canvasRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _canvasRoot.AddComponent<GraphicRaycaster>();
            _canvas.enabled = false; // Start 找到依赖后由 Update 守卫首次点亮，避免空引用闪烁

            // activeInputHandler=Both 下 StandaloneInputModule 可用；场景已有 EventSystem 则复用
            if (FindObjectOfType<EventSystem>() == null)
            {
                _ownedEventSystem = new GameObject("EventSystem");
                _ownedEventSystem.AddComponent<EventSystem>();
                _ownedEventSystem.AddComponent<StandaloneInputModule>();
            }

            // 全屏背景（拉伸锚点）
            var background = CreateImage("Background", _canvasRoot.transform, UiTheme.Background);
            Stretch(background.rectTransform);

            // 中央列：固定 anchoredPosition/sizeDelta 布局，不用 LayoutGroup
            var column = CreateRect("Column", _canvasRoot.transform);
            column.anchorMin = new Vector2(0.5f, 0.5f);
            column.anchorMax = new Vector2(0.5f, 0.5f);
            column.pivot = new Vector2(0.5f, 0.5f);
            column.anchoredPosition = Vector2.zero;

            float y = 0f;
            var title = CreateText("Title", column, "FPS 灵敏度查找器", UiTheme.FontTitle, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            PlaceTop(title.rectTransform, y, ColumnWidth, TitleHeight);
            y += TitleHeight + TitleGap;

            var titleLine = CreateImage("TitleLine", column, UiTheme.Accent);
            PlaceTop(titleLine.rectTransform, y, ColumnWidth, TitleLineHeight);
            y += TitleLineHeight + TitleGap;

            var subtitle = CreateText("Subtitle", column, SubtitleText, UiTheme.FontSubtitle, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            PlaceTop(subtitle.rectTransform, y, ColumnWidth, SubtitleHeight);
            y += SubtitleHeight + UiTheme.Spacing;

            // 灵敏度面板：Panel 底 + 左侧琥珀刻度条 + 两行正文（左对齐内缩 20）
            var sensitivityPanel = CreateImage("SensitivityPanel", column, UiTheme.Panel);
            PlaceTop(sensitivityPanel.rectTransform, y, ColumnWidth, SensitivityPanelHeight);
            CreateAccentBar(sensitivityPanel.rectTransform);
            _sensitivityLabel = CreateText("SensitivityText", sensitivityPanel.rectTransform, string.Empty, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            _sensitivityLabel.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _sensitivityLabel.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _sensitivityLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            _sensitivityLabel.rectTransform.anchoredPosition = new Vector2(LabelInset, 0f);
            _sensitivityLabel.rectTransform.sizeDelta = new Vector2(ColumnWidth - LabelInset * 2f, SensitivityPanelHeight - 16f);
            y += SensitivityPanelHeight + UiTheme.Spacing;

            // 五按钮：文案与动作与 OnGUI 版一致；闭包读字段，点击时取最新引用
            _quickButton = CreateButton("QuickFindButton", column, "快速查找灵敏度（约 6 分钟）", y, () => _finder.Start(true));
            y += UiTheme.ButtonHeight + ButtonGap;
            _normalButton = CreateButton("NormalFindButton", column, "正常查找灵敏度（约 14 分钟）", y, () => _finder.Start(false));
            y += UiTheme.ButtonHeight + ButtonGap;
            _trainButton = CreateButton("TrainingButton", column, "自由训练（60 秒一轮）", y, () => _runner.Restart());
            y += UiTheme.ButtonHeight + ButtonGap;
            _historyButton = CreateButton("HistoryButton", column, "历史成绩", y, () => _history.Open());
            y += UiTheme.ButtonHeight + ButtonGap;
            _settingsButton = CreateButton("SettingsButton", column, "设置", y, () => _settings.Open());
            y += UiTheme.ButtonHeight + UiTheme.Spacing;

            var hint = CreateText("Hint", column, HintText, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            PlaceTop(hint.rectTransform, y, ColumnWidth, HintHeight);
            y += HintHeight;

            column.sizeDelta = new Vector2(ColumnWidth, y);
        }

        private Button CreateButton(string name, RectTransform parent, string label, float top, UnityEngine.Events.UnityAction onClick)
        {
            var rect = CreateRect(name, parent);
            PlaceTop(rect, top, ColumnWidth, UiTheme.ButtonHeight);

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
            text.rectTransform.anchoredPosition = new Vector2(LabelInset, 0f);
            text.rectTransform.sizeDelta = new Vector2(ColumnWidth - LabelInset * 2f, UiTheme.ButtonHeight);
            return button;
        }

        private static void CreateAccentBar(RectTransform parent)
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

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment)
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

        private static void PlaceTop(RectTransform rect, float top, float width, float height)
        {
            // 以列顶为基准的固定坐标：各分辨率下布局一致
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}