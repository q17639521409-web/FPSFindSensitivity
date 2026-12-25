using FPSFind.Engine;
using FPSFind.Pure;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>设置页（uGUI，GraphiteAmber，2×2 面板）：游戏与灵敏度 / 准心 / 靶子颜色 / 画面；
    /// 分段/滑块/色块/输入框+步进/开关 + 准心实时预览 + 靶色预览球 + 每面板恢复默认与差异琥珀点；
    /// 保存走 PersistenceService，ApplyAll 链路与首帧 Update 应用时序与 OnGUI 版一致。</summary>
    public class SettingsPage : MonoBehaviour
    {
        // 布局常量（spec §6，1920×1080 参考分辨率，内容列 960 居中）
        private const float ColumnWidth = 960f;
        private const float PanelWidth = 472f;
        private const float PanelHeight = 320f;
        private const float PanelGap = 16f;
        private const float Pad = 20f;
        private const float PanelTitleFont = 20f;
        private const float TitleHeight = 44f;
        private const float TitleLineHeight = 2f;
        private const float TitleGap = 8f;
        private const float Gap = 16f;
        private const float ResetWidth = 110f;
        private const float ResetHeight = 28f;
        private const float BottomButtonWidth = 220f;
        private const float BottomButtonHeight = 48f;
        private const float BottomButtonGap = 24f;
        private const float ColumnHeight = TitleHeight + TitleGap + TitleLineHeight + Gap
            + PanelHeight * 2f + PanelGap + Gap + BottomButtonHeight;

        // 6 色 swatch：HTML 串写回设置，Color 静态解析一次供色块与靶色应用（与 OnGUI 版逐字一致）
        private static readonly string[] SwatchHex =
            { "#00FF00FF", "#FF4444FF", "#00FFFFFF", "#FFFF00FF", "#FFFFFFFF", "#FF00FFFF" };
        private static readonly Color[] SwatchColors = ParseSwatches();

        private static readonly string[] GameLabels = { "CS2", "Valorant" };
        private static readonly string[] StyleLabels = { "十字", "点", "圆环" };
        private static readonly string[] FpsLabels = { "不限", "240", "360", "600" };
        // 值集合与现版 NextFpsCap 循环一致（0→240→360→600），呈现改分段
        private static readonly int[] FpsCaps = { 0, 240, 360, 600 };

        // 默认实例构建期缓存一次：恢复默认与差异琥珀点判定共用
        private static readonly AppSettings Defaults = new AppSettings();
        // 靶色预览球圆形 Sprite：构建期一次性生成，静态缓存
        private static Sprite _circleSprite;

        private PlayerLook _look;
        private TargetSpawner _spawner;
        private Crosshair _crosshair;
        private PerformanceSettings _perf;
        private AppSettings _settings;
        // 文本缓冲与派生文案只在 Open/变更事件时重建，逐帧路径零拼接
        private string _dpiText = string.Empty;
        private string _sensText = string.Empty;
        private string _cmText = string.Empty;
        private string _fovText = string.Empty;
        private bool _startupApplied;

        private GameObject _canvasRoot;
        private Canvas _canvas;
        private GameObject _ownedEventSystem;
        private bool _visible;

        // 面板 A：游戏与灵敏度
        private SegmentedControl _gameSeg;
        private TMP_InputField _dpiInput;
        private TMP_InputField _sensInput;
        private TextMeshProUGUI _cmLabel;
        // 面板 B：准心
        private SegmentedControl _styleSeg;
        private SwatchRow _crossSwatch;
        private Slider _sizeSlider;
        private TextMeshProUGUI _sizeLabel;
        private CrosshairPreview _preview;
        // 面板 C：靶子颜色
        private SwatchRow _targetSwatch;
        private Image _targetBall;
        // 面板 D：画面
        private Slider _fovSlider;
        private TextMeshProUGUI _fovLabel;
        private Toggle _vsyncToggle;
        private SegmentedControl _fpsSeg;
        // 差异琥珀点：A/B/C/D 各一，enabled=该面板与默认值有差异
        private readonly Image[] _diffDots = new Image[4];

        /// <summary>设置页是否打开。</summary>
        public bool IsOpen { get; private set; }

        /// <summary>打开设置页：重载持久化设置、初始化文本缓冲、立即应用并同步全部控件到加载值。</summary>
        public void Open()
        {
            IsOpen = true;
            _settings = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);
            InitBuffers();
            ApplyAll();
            SyncControls();
        }

        /// <summary>关闭设置页。</summary>
        public void Close()
        {
            IsOpen = false;
        }

        private void Awake()
        {
            // 先确保中文/数字字体可用，再一次性构建全部 uGUI 对象（构建期允许分配，热路径零 GC）
            UiTheme.EnsureFont();
            UiTheme.EnsureNumberFont();
            BuildUi();
        }

        private void Start()
        {
            _look = FindObjectOfType<PlayerLook>();
            _spawner = FindObjectOfType<TargetSpawner>();
            _crosshair = FindObjectOfType<Crosshair>();
            _perf = FindObjectOfType<PerformanceSettings>();
            // 启动只加载不应用：延迟到首帧 Update，避免被其他组件 Start 的默认值覆盖
            _settings = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);
            InitBuffers();
        }

        private void Update()
        {
            // 首帧 Update 晚于所有组件 Start，确保持久化设置不被 PlayerLook.Start 的默认值覆盖
            if (!_startupApplied)
            {
                _startupApplied = true;
                ApplyAll();
            }

            // 守卫结果与上帧不同才切 canvas.enabled（平时仅布尔比较，零 GC）
            if (IsOpen != _visible)
            {
                _canvas.enabled = IsOpen;
                _visible = IsOpen;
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

        private void InitBuffers()
        {
            _dpiText = _settings.dpi.ToString();
            _sensText = _settings.sensitivity.ToString();
            UpdateCmText();
            _fovText = $"FOV {_settings.fov:F0}";
        }

        // 组件引用为 null 时跳过对应项，不抛异常
        private void ApplyAll()
        {
            float cm = (float)GameProfiles.ToCmPer360(_settings.gameProfile, _settings.dpi, _settings.sensitivity);
            if (_look != null)
            {
                _look.SetSensitivity(_settings.dpi, cm);
                _look.SetHorizontalFov(_settings.fov);
            }
            if (_crosshair != null)
            {
                _crosshair.ApplySettings(_settings.crosshair);
            }
            if (_spawner != null && ColorUtility.TryParseHtmlString(_settings.target.color, out var tc))
            {
                _spawner.SetTargetColor(tc);
            }
            if (_perf != null)
            {
                _perf.SetVSync(_settings.video.vSync);
                _perf.SetFpsCap(_settings.video.fpsCap);
            }
            // 预览是自建子对象（Awake 已构建），随整体应用同帧刷新
            _preview.SetSettings(_settings.crosshair);
        }

        // Open/取消/恢复默认后同步全部控件到当前设置；WithoutNotify/SetSelected 防回调风暴
        private void SyncControls()
        {
            _gameSeg.SetSelected(_settings.gameProfile == "valorant" ? 1 : 0);
            _dpiInput.SetTextWithoutNotify(_dpiText);
            _sensInput.SetTextWithoutNotify(_sensText);
            _cmLabel.text = _cmText;

            _styleSeg.SetSelected(StyleIndex(_settings.crosshair.style));
            _crossSwatch.SetSelected(SwatchIndex(_settings.crosshair.color));
            _sizeSlider.SetValueWithoutNotify(_settings.crosshair.size);
            _sizeLabel.text = $"臂长 {_settings.crosshair.size}";
            _preview.SetSettings(_settings.crosshair);

            _targetSwatch.SetSelected(SwatchIndex(_settings.target.color));
            if (ColorUtility.TryParseHtmlString(_settings.target.color, out var tc))
            {
                _targetBall.color = tc;
            }

            _fovSlider.SetValueWithoutNotify(_settings.fov);
            _fovLabel.text = _fovText;
            _vsyncToggle.SetIsOnWithoutNotify(_settings.video.vSync);
            _fpsSeg.SetSelected(FpsIndex(_settings.video.fpsCap));

            RefreshDiffDots();
        }

        // 琥珀点判定：面板内任一字段 != 默认值 → enabled；只在变更事件回调里重算（布尔比较，不进 Update）
        private void RefreshDiffDots()
        {
            var s = _settings;
            var d = Defaults;
            _diffDots[0].enabled = s.dpi != d.dpi || s.sensitivity != d.sensitivity || s.gameProfile != d.gameProfile;
            _diffDots[1].enabled = s.crosshair.style != d.crosshair.style || s.crosshair.color != d.crosshair.color
                || s.crosshair.size != d.crosshair.size || s.crosshair.gap != d.crosshair.gap
                || s.crosshair.outline != d.crosshair.outline || s.crosshair.centerDot != d.crosshair.centerDot;
            _diffDots[2].enabled = s.target.color != d.target.color;
            _diffDots[3].enabled = !Mathf.Approximately(s.fov, d.fov)
                || s.video.fpsCap != d.video.fpsCap || s.video.vSync != d.video.vSync;
        }

        private void SelectGame(string game)
        {
            if (_settings.gameProfile == game) return;
            _settings.gameProfile = game;
            _settings.fov = GameProfiles.GetRecommendedHorizontalFov(game);
            _fovText = $"FOV {_settings.fov:F0}";
            UpdateCmText();
            // 推荐 FOV 同步到画面面板控件（WithoutNotify 防回调风暴）+ cm 预览刷新
            _fovSlider.SetValueWithoutNotify(_settings.fov);
            _fovLabel.text = _fovText;
            _cmLabel.text = _cmText;
            RefreshDiffDots();
        }

        private void UpdateCmText()
        {
            if (int.TryParse(_dpiText, out int dpi) && dpi > 0 &&
                float.TryParse(_sensText, out float sens) && sens > 0)
            {
                _cmText = $"{GameProfiles.ToCmPer360(_settings.gameProfile, dpi, sens):F2} cm/360";
            }
            else
            {
                _cmText = "输入无效";
            }
        }

        private void SetCrosshairStyle(string style)
        {
            if (_settings.crosshair.style == style) return;
            _settings.crosshair.style = style;
            ApplyCrosshair();
        }

        private void ApplyCrosshair()
        {
            if (_crosshair != null)
            {
                _crosshair.ApplySettings(_settings.crosshair);
            }
            // 任何准心变更同帧刷新预览
            _preview.SetSettings(_settings.crosshair);
            RefreshDiffDots();
        }

        // ---------- 变更事件回调（字符串只在值实际变化时构建） ----------

        private void OnGameSelected(int index)
        {
            if (_settings == null) return;
            SelectGame(index == 1 ? "valorant" : "cs2");
        }

        private void OnDpiEndEdit(string text)
        {
            if (_settings == null || text == _dpiText) return;
            _dpiText = text;
            UpdateCmText();
            _cmLabel.text = _cmText;
        }

        private void OnSensEndEdit(string text)
        {
            if (_settings == null || text == _sensText) return;
            _sensText = text;
            UpdateCmText();
            _cmLabel.text = _cmText;
        }

        // 步进只改输入缓冲与 cm 预览，不自动提交（提交仍走应用按钮，保持现版语义）
        private void StepDpi(int delta)
        {
            if (_settings == null) return;
            int basis = int.TryParse(_dpiText, out int parsed) && parsed > 0 ? parsed : _settings.dpi;
            int next = Mathf.Max(100, basis + delta);
            _dpiText = next.ToString();
            _dpiInput.SetTextWithoutNotify(_dpiText);
            UpdateCmText();
            _cmLabel.text = _cmText;
        }

        private void StepSensitivity(float delta)
        {
            if (_settings == null) return;
            float basis = float.TryParse(_sensText, out float parsed) && parsed > 0 ? parsed : _settings.sensitivity;
            float next = Mathf.Max(0.05f, basis + delta);
            _sensText = next.ToString("0.####");
            _sensInput.SetTextWithoutNotify(_sensText);
            UpdateCmText();
            _cmLabel.text = _cmText;
        }

        private void ApplySensitivity()
        {
            if (_settings == null) return;
            // 双解析均成功才写回，失败不动数据
            if (int.TryParse(_dpiText, out int dpi) && dpi > 0 &&
                float.TryParse(_sensText, out float sens) && sens > 0)
            {
                _settings.dpi = dpi;
                _settings.sensitivity = sens;
                if (_look != null)
                {
                    _look.SetSensitivity(dpi, GameProfiles.ToCmPer360(_settings.gameProfile, dpi, sens));
                }
                RefreshDiffDots();
            }
        }

        private void OnStyleSelected(int index)
        {
            if (_settings == null) return;
            SetCrosshairStyle(index == 1 ? "dot" : index == 2 ? "circle" : "cross");
        }

        private void OnCrossColorSelected(int index)
        {
            if (_settings == null) return;
            _settings.crosshair.color = SwatchHex[index];
            ApplyCrosshair();
        }

        private void OnSizeChanged(float value)
        {
            if (_settings == null) return;
            // 四舍五入后与现值不同才应用（同现版）；标签字符串也只在此时构建
            int rounded = Mathf.RoundToInt(value);
            if (rounded != _settings.crosshair.size)
            {
                _settings.crosshair.size = rounded;
                _sizeLabel.text = $"臂长 {rounded}";
                ApplyCrosshair();
            }
        }

        private void OnTargetColorSelected(int index)
        {
            if (_settings == null) return;
            _settings.target.color = SwatchHex[index];
            if (_spawner != null)
            {
                _spawner.SetTargetColor(SwatchColors[index]);
            }
            _targetBall.color = SwatchColors[index];
            RefreshDiffDots();
        }

        private void OnFovChanged(float fov)
        {
            if (_settings == null) return;
            if (!Mathf.Approximately(fov, _settings.fov))
            {
                _settings.fov = fov;
                _fovText = $"FOV {fov:F0}";
                _fovLabel.text = _fovText;
                if (_look != null)
                {
                    _look.SetHorizontalFov(fov);
                }
                RefreshDiffDots();
            }
        }

        private void OnVSyncChanged(bool value)
        {
            if (_settings == null) return;
            if (value != _settings.video.vSync)
            {
                _settings.video.vSync = value;
                if (_perf != null)
                {
                    _perf.SetVSync(value);
                }
                RefreshDiffDots();
            }
        }

        private void OnFpsCapSelected(int index)
        {
            if (_settings == null) return;
            int cap = FpsCaps[index];
            if (cap != _settings.video.fpsCap)
            {
                _settings.video.fpsCap = cap;
                if (_perf != null)
                {
                    _perf.SetFpsCap(cap);
                }
                RefreshDiffDots();
            }
        }

        // ---------- 恢复默认（每面板）：以 new AppSettings() 对应字段为默认值 ----------

        private void ResetGamePanel()
        {
            _settings.dpi = Defaults.dpi;
            _settings.sensitivity = Defaults.sensitivity;
            _settings.gameProfile = Defaults.gameProfile;
            // 恢复默认游戏按 SelectGame 语义同步推荐 FOV
            _settings.fov = GameProfiles.GetRecommendedHorizontalFov(Defaults.gameProfile);
            FinishReset();
        }

        private void ResetCrosshairPanel()
        {
            var d = Defaults.crosshair;
            var c = _settings.crosshair;
            c.style = d.style;
            c.color = d.color;
            c.size = d.size;
            c.gap = d.gap;
            c.outline = d.outline;
            c.centerDot = d.centerDot;
            FinishReset();
        }

        private void ResetTargetPanel()
        {
            _settings.target.color = Defaults.target.color;
            FinishReset();
        }

        private void ResetVideoPanel()
        {
            _settings.fov = Defaults.fov;
            _settings.video.fpsCap = Defaults.video.fpsCap;
            _settings.video.vSync = Defaults.video.vSync;
            FinishReset();
        }

        // 恢复后：立即 ApplyAll + 同步全部控件状态 + 刷新琥珀点（事件路径，允许字符串构建）
        private void FinishReset()
        {
            InitBuffers();
            ApplyAll();
            SyncControls();
        }

        // ---------- 底部按钮：保存/取消语义与现版逐字一致 ----------

        private void SaveAndClose()
        {
            PersistenceService.Save(_settings, PersistenceService.SettingsPath);
            Close();
        }

        private void CancelAndClose()
        {
            // 放弃未保存修改：回读磁盘并整体重新应用
            _settings = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);
            InitBuffers();
            ApplyAll();
            SyncControls();
            Close();
        }

        // ---------- 构建期（Awake 一次性） ----------

        private void BuildUi()
        {
            _canvas = UiKit.CreateCanvas("SettingsCanvas", 10);
            _canvasRoot = _canvas.gameObject;
            _canvas.enabled = false; // Update 守卫首次点亮，避免空引用闪烁
            // 场景已有 EventSystem 则复用（返回 null）；自建才在 OnDestroy 清理
            _ownedEventSystem = UiKit.EnsureEventSystem();

            // 全屏背景（拉伸锚点）
            var background = UiKit.CreateImage("Background", _canvasRoot.transform, UiTheme.Background);
            UiKit.Stretch(background.rectTransform);

            // 中央列：固定 anchoredPosition/sizeDelta 布局，不用 LayoutGroup
            var column = UiKit.CreateRect("Column", _canvasRoot.transform);
            column.anchorMin = new Vector2(0.5f, 0.5f);
            column.anchorMax = new Vector2(0.5f, 0.5f);
            column.pivot = new Vector2(0.5f, 0.5f);
            column.anchoredPosition = Vector2.zero;
            column.sizeDelta = new Vector2(ColumnWidth, ColumnHeight);

            float y = 0f;
            var title = UiKit.CreateText("Title", column, "设置", UiTheme.FontTitle, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(title.rectTransform, y, ColumnWidth, TitleHeight);
            y += TitleHeight + TitleGap;
            var titleLine = UiKit.CreateImage("TitleLine", column, UiTheme.Accent);
            UiKit.PlaceTop(titleLine.rectTransform, y, ColumnWidth, TitleLineHeight);
            y += TitleLineHeight + Gap;

            // 2×2 网格（CreatePanel，accentBar=true）
            float row2Y = y + PanelHeight + PanelGap;
            var panelA = CreateSettingsPanel("GamePanel", column, 0f, y, "游戏与灵敏度", ResetGamePanel, 0);
            var panelB = CreateSettingsPanel("CrosshairPanel", column, PanelWidth + PanelGap, y, "准心", ResetCrosshairPanel, 1);
            var panelC = CreateSettingsPanel("TargetPanel", column, 0f, row2Y, "靶子颜色", ResetTargetPanel, 2);
            var panelD = CreateSettingsPanel("VideoPanel", column, PanelWidth + PanelGap, row2Y, "画面", ResetVideoPanel, 3);

            BuildGamePanel(panelA.rectTransform);
            BuildCrosshairPanel(panelB.rectTransform);
            BuildTargetPanel(panelC.rectTransform);
            BuildVideoPanel(panelD.rectTransform);

            // 底部按钮：保存并返回（StylePrimary）/ 取消，水平居中，间距 24
            float buttonsTop = row2Y + PanelHeight + Gap;
            float buttonsLeft = (ColumnWidth - BottomButtonWidth * 2f - BottomButtonGap) * 0.5f;
            var save = UiKit.CreateButton("SaveButton", column, "保存并返回", BottomButtonWidth, BottomButtonHeight, SaveAndClose);
            UiKit.StylePrimary(save);
            PlaceTopLeft((RectTransform)save.transform, buttonsLeft, buttonsTop, BottomButtonWidth, BottomButtonHeight);
            var cancel = UiKit.CreateButton("CancelButton", column, "取消", BottomButtonWidth, BottomButtonHeight, CancelAndClose);
            PlaceTopLeft((RectTransform)cancel.transform, buttonsLeft + BottomButtonWidth + BottomButtonGap, buttonsTop, BottomButtonWidth, BottomButtonHeight);
        }

        // 面板骨架：底 + 标题（fontSize 20 加粗感）+ 差异琥珀点（标题右侧 8×8）+ 右上角恢复默认 110×28
        private Image CreateSettingsPanel(string name, RectTransform column, float left, float top,
            string titleText, UnityAction onReset, int dotIndex)
        {
            var panel = UiKit.CreatePanel(name, column, PanelWidth, PanelHeight, true);
            PlaceTopLeft(panel.rectTransform, left, top, PanelWidth, PanelHeight);

            var title = UiKit.CreateText("Title", panel.rectTransform, titleText, PanelTitleFont, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            title.fontStyle = FontStyles.Bold;
            float titleWidth = titleText.Length * PanelTitleFont;
            PlaceTopLeft(title.rectTransform, Pad, 10f, titleWidth, 24f);

            var dot = UiKit.CreateImage("DiffDot", panel.rectTransform, UiTheme.Accent);
            PlaceTopLeft(dot.rectTransform, Pad + titleWidth + 8f, 18f, 8f, 8f);
            dot.enabled = false;
            _diffDots[dotIndex] = dot;

            CreateSmallButton("Reset", panel.rectTransform, "恢复默认", PanelWidth - ResetWidth - 10f, 10f, ResetWidth, ResetHeight, onReset);
            return panel;
        }

        // 面板 A：游戏与灵敏度（分段 + 输入框/步进 + cm/360 大数字 + 应用按钮）
        private void BuildGamePanel(RectTransform panel)
        {
            _gameSeg = UiKit.CreateSegmented("GameSeg", panel, GameLabels, 240f, 36f, 0, OnGameSelected);
            // SegmentedControl/SwatchRow 是纯包装类（无 transform），经构建期命名的根节点重定位
            PlaceTopLeft((RectTransform)panel.Find("GameSeg"), Pad, 48f, 240f, 36f);

            var dpiLabel = UiKit.CreateText("DpiLabel", panel, "DPI", UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(dpiLabel.rectTransform, Pad, 100f, 110f, 32f);
            _dpiInput = UiKit.CreateInputField("DpiInput", panel, Defaults.dpi.ToString(), 120f, 32f, 8, TMP_InputField.ContentType.IntegerNumber, OnDpiEndEdit);
            PlaceTopLeft((RectTransform)_dpiInput.transform, Pad + 120f, 100f, 120f, 32f);
            CreateSmallButton("DpiMinus", panel, "−", Pad + 248f, 100f, 36f, 32f, () => StepDpi(-100));
            CreateSmallButton("DpiPlus", panel, "＋", Pad + 292f, 100f, 36f, 32f, () => StepDpi(100));

            var sensLabel = UiKit.CreateText("SensLabel", panel, "游戏灵敏度", UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(sensLabel.rectTransform, Pad, 144f, 110f, 32f);
            _sensInput = UiKit.CreateInputField("SensInput", panel, Defaults.sensitivity.ToString(), 120f, 32f, 12, TMP_InputField.ContentType.DecimalNumber, OnSensEndEdit);
            PlaceTopLeft((RectTransform)_sensInput.transform, Pad + 120f, 144f, 120f, 32f);
            CreateSmallButton("SensMinus", panel, "−", Pad + 248f, 144f, 36f, 32f, () => StepSensitivity(-0.05f));
            CreateSmallButton("SensPlus", panel, "＋", Pad + 292f, 144f, 36f, 32f, () => StepSensitivity(0.05f));

            _cmLabel = UiKit.CreateNumber("CmText", panel, string.Empty, UiTheme.FontBigNumber, UiTheme.Accent, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(_cmLabel.rectTransform, Pad, 192f, PanelWidth - Pad * 2f, 48f);

            var apply = UiKit.CreateButton("ApplySensitivity", panel, "应用灵敏度", 200f, 40f, ApplySensitivity);
            PlaceTopLeft((RectTransform)apply.transform, Pad, 252f, 200f, 40f);
        }

        // 面板 B：准心（样式分段 + 色块 + 臂长滑块 + 右侧 140×140 实时预览）
        private void BuildCrosshairPanel(RectTransform panel)
        {
            _styleSeg = UiKit.CreateSegmented("StyleSeg", panel, StyleLabels, 260f, 36f, 0, OnStyleSelected);
            PlaceTopLeft((RectTransform)panel.Find("StyleSeg"), Pad, 48f, 260f, 36f);

            _crossSwatch = UiKit.CreateSwatchRow("CrossSwatch", panel, SwatchColors, SwatchIndex(Defaults.crosshair.color), 32f, 12f, OnCrossColorSelected);
            PlaceTopLeft((RectTransform)panel.Find("CrossSwatch"), Pad, 100f, 252f, 32f);

            _sizeLabel = UiKit.CreateText("SizeLabel", panel, $"臂长 {Defaults.crosshair.size}", UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(_sizeLabel.rectTransform, Pad, 148f, 220f, 24f);
            _sizeSlider = UiKit.CreateSlider("SizeSlider", panel, 2f, 12f, Defaults.crosshair.size, 220f, OnSizeChanged);
            PlaceTopLeft((RectTransform)_sizeSlider.transform, Pad, 178f, 220f, 20f);

            // 预览子面板（accentBar=false），内部 CrosshairPreview 拉伸内缩 10
            var previewPanel = UiKit.CreatePanel("PreviewPanel", panel, 140f, 140f, false);
            PlaceTopLeft(previewPanel.rectTransform, PanelWidth - 140f - Pad, 48f, 140f, 140f);
            _preview = UiKit.CreateRect("Preview", previewPanel.rectTransform).gameObject.AddComponent<CrosshairPreview>();
            var rect = _preview.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(10f, 10f);
            rect.offsetMax = new Vector2(-10f, -10f);
            _preview.SetSettings(Defaults.crosshair);
        }

        // 面板 C：靶子颜色（色块 + 80×80 预览球 + 提示）
        private void BuildTargetPanel(RectTransform panel)
        {
            int defaultIndex = SwatchIndex(Defaults.target.color);
            _targetSwatch = UiKit.CreateSwatchRow("TargetSwatch", panel, SwatchColors, defaultIndex, 32f, 12f, OnTargetColorSelected);
            PlaceTopLeft((RectTransform)panel.Find("TargetSwatch"), Pad, 60f, 252f, 32f);

            _targetBall = UiKit.CreateImage("TargetBall", panel, SwatchColors[defaultIndex]);
            _targetBall.sprite = EnsureCircleSprite();
            PlaceTopLeft(_targetBall.rectTransform, Pad, 116f, 80f, 80f);

            var hint = UiKit.CreateText("Hint", panel, "对局中靶子颜色即时生效", UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(hint.rectTransform, Pad, 216f, PanelWidth - Pad * 2f, 24f);
        }

        // 面板 D：画面（FOV 滑块 + 垂直同步开关 + 帧率上限分段）
        private void BuildVideoPanel(RectTransform panel)
        {
            _fovLabel = UiKit.CreateText("FovLabel", panel, $"FOV {Defaults.fov:F0}", UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(_fovLabel.rectTransform, Pad, 48f, 280f, 24f);
            _fovSlider = UiKit.CreateSlider("FovSlider", panel, 70f, 130f, Defaults.fov, 280f, OnFovChanged);
            PlaceTopLeft((RectTransform)_fovSlider.transform, Pad, 80f, 280f, 20f);

            _vsyncToggle = UiKit.CreateToggle("VSyncToggle", panel, "垂直同步", Defaults.video.vSync, OnVSyncChanged);
            PlaceTopLeft((RectTransform)_vsyncToggle.transform, Pad, 120f, 200f, 28f);

            var fpsLabel = UiKit.CreateText("FpsLabel", panel, "帧率上限", UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(fpsLabel.rectTransform, Pad, 164f, 280f, 20f);
            _fpsSeg = UiKit.CreateSegmented("FpsSeg", panel, FpsLabels, 320f, 36f, FpsIndex(Defaults.video.fpsCap), OnFpsCapSelected);
            PlaceTopLeft((RectTransform)panel.Find("FpsSeg"), Pad, 188f, 320f, 36f);
        }

        // 小按钮（步进/恢复默认）：CreateButton 默认内缩 20 左对齐标签放不下，改为居中 + 提示字号
        private Button CreateSmallButton(string name, Transform parent, string label, float left, float top,
            float width, float height, UnityAction onClick)
        {
            var button = UiKit.CreateButton(name, parent, label, width, height, onClick);
            PlaceTopLeft((RectTransform)button.transform, left, top, width, height);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.fontSize = UiTheme.FontHint;
            text.alignment = TextAlignmentOptions.Center;
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return button;
        }

        // 靶色预览球圆形 Sprite：64×64 逐像素判距 ≤32 白色否则透明，一次性生成静态缓存
        private static Sprite EnsureCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var pixels = new Color[64 * 64];
            for (int py = 0; py < 64; py++)
            {
                for (int px = 0; px < 64; px++)
                {
                    float dx = px + 0.5f - 32f;
                    float dy = py + 0.5f - 32f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    pixels[py * 64 + px] = dist <= 32f ? Color.white : Color.clear;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            _circleSprite = Sprite.Create(texture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f));
            return _circleSprite;
        }

        private static int StyleIndex(string style)
        {
            switch (style)
            {
                case "dot": return 1;
                case "circle": return 2;
                default: return 0;
            }
        }

        private static int FpsIndex(int cap)
        {
            switch (cap)
            {
                case 240: return 1;
                case 360: return 2;
                case 600: return 3;
                default: return 0;
            }
        }

        private static int SwatchIndex(string hex)
        {
            for (int i = 0; i < SwatchHex.Length; i++)
            {
                if (SwatchHex[i] == hex) return i;
            }
            return 0;
        }

        private static Color[] ParseSwatches()
        {
            var colors = new Color[SwatchHex.Length];
            for (int i = 0; i < SwatchHex.Length; i++)
            {
                ColorUtility.TryParseHtmlString(SwatchHex[i], out colors[i]);
            }
            return colors;
        }

        private static void PlaceTopLeft(RectTransform rect, float left, float top, float width, float height)
        {
            // 以父左上为基准的固定坐标（HistoryPage 同款）：各分辨率下布局一致
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}