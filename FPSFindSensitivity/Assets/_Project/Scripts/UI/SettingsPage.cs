using FPSFind.Engine;
using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.UI
{
    /// <summary>设置页（2×2 面板）：游戏与灵敏度 / 准心 / 靶子颜色 / 画面；保存走 PersistenceService。</summary>
    public class SettingsPage : MonoBehaviour
    {
        private static readonly Color BackgroundColor = new Color(0.04f, 0.05f, 0.08f, 0.96f);
        private static readonly Color UnselectedColor = new Color(0.55f, 0.55f, 0.55f, 1f);
        private static readonly Color LabelColor = new Color(0.85f, 0.85f, 0.85f, 1f);

        // 6 色 swatch：HTML 串写回设置，Color 静态解析一次供绘制与靶色应用
        private static readonly string[] SwatchHex =
            { "#00FF00FF", "#FF4444FF", "#00FFFFFF", "#FFFF00FF", "#FFFFFFFF", "#FF00FFFF" };
        private static readonly Color[] SwatchColors = ParseSwatches();

        private const float PanelWidth = 460f;
        private const float PanelHeight = 260f;
        private const float PanelGap = 16f;
        private const float TitleHeight = 48f;
        private const float ButtonWidth = 160f;
        private const float ButtonHeight = 40f;
        private const float ButtonGap = 24f;
        private const float Pad = 16f;

        private PlayerLook _look;
        private TargetSpawner _spawner;
        private Crosshair _crosshair;
        private PerformanceSettings _perf;
        private AppSettings _settings;
        // 文本缓冲与派生文案只在 Open/变更时重建，OnGUI 内零拼接
        private string _dpiText = string.Empty;
        private string _sensText = string.Empty;
        private string _cmText = string.Empty;
        private string _fovText = string.Empty;
        private string _fpsCapText = string.Empty;
        private GUIStyle _titleStyle;
        private GUIStyle _panelTitleStyle;
        private GUIStyle _labelStyle;
        private bool _startupApplied;

        /// <summary>设置页是否打开。</summary>
        public bool IsOpen { get; private set; }

        /// <summary>打开设置页：重载持久化设置、初始化文本缓冲并立即应用。</summary>
        public void Open()
        {
            IsOpen = true;
            _settings = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);
            InitBuffers();
            ApplyAll();
        }

        /// <summary>关闭设置页。</summary>
        public void Close()
        {
            IsOpen = false;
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
        }

        private void InitBuffers()
        {
            _dpiText = _settings.dpi.ToString();
            _sensText = _settings.sensitivity.ToString();
            UpdateCmText();
            _fovText = $"FOV {_settings.fov:F0}";
            _fpsCapText = FpsCapLabel(_settings.video.fpsCap);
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
        }

        private void OnGUI()
        {
            if (!IsOpen) return;

            EnsureStyles();

            // 固定 Rect 布局：各 EventType 下坐标一致，控件点击不漂移
            float gridWidth = PanelWidth * 2f + PanelGap;
            float gridHeight = PanelHeight * 2f + PanelGap;
            float x = (Screen.width - gridWidth) * 0.5f;
            float contentHeight = TitleHeight + PanelGap + gridHeight + PanelGap + ButtonHeight;
            float y = Mathf.Max(16f, (Screen.height - contentHeight) * 0.5f);

            var titleRect = new Rect(x, y, gridWidth, TitleHeight);
            y += TitleHeight + PanelGap;
            var panelA = new Rect(x, y, PanelWidth, PanelHeight);
            var panelB = new Rect(x + PanelWidth + PanelGap, y, PanelWidth, PanelHeight);
            var panelC = new Rect(x, y + PanelHeight + PanelGap, PanelWidth, PanelHeight);
            var panelD = new Rect(x + PanelWidth + PanelGap, y + PanelHeight + PanelGap, PanelWidth, PanelHeight);
            float buttonsY = y + gridHeight + PanelGap;
            float buttonsX = (Screen.width - (ButtonWidth * 2f + ButtonGap)) * 0.5f;
            var saveRect = new Rect(buttonsX, buttonsY, ButtonWidth, ButtonHeight);
            var cancelRect = new Rect(buttonsX + ButtonWidth + ButtonGap, buttonsY, ButtonWidth, ButtonHeight);

            if (Event.current.type == EventType.Repaint)
            {
                var prevColor = GUI.color;
                GUI.color = BackgroundColor;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevColor;

                GUI.Label(titleRect, "设置", _titleStyle);
                GUI.Box(panelA, string.Empty);
                GUI.Box(panelB, string.Empty);
                GUI.Box(panelC, string.Empty);
                GUI.Box(panelD, string.Empty);
                GUI.Label(new Rect(panelA.x + Pad, panelA.y + 10f, PanelWidth - Pad * 2f, 24f), "游戏与灵敏度", _panelTitleStyle);
                GUI.Label(new Rect(panelB.x + Pad, panelB.y + 10f, PanelWidth - Pad * 2f, 24f), "准心", _panelTitleStyle);
                GUI.Label(new Rect(panelC.x + Pad, panelC.y + 10f, PanelWidth - Pad * 2f, 24f), "靶子颜色", _panelTitleStyle);
                GUI.Label(new Rect(panelD.x + Pad, panelD.y + 10f, PanelWidth - Pad * 2f, 24f), "画面", _panelTitleStyle);

                // 面板 A 静态标签与实时 cm/360
                GUI.Label(new Rect(panelA.x + Pad, panelA.y + 88f, 110f, 26f), "DPI", _labelStyle);
                GUI.Label(new Rect(panelA.x + Pad, panelA.y + 122f, 110f, 26f), "游戏灵敏度", _labelStyle);
                GUI.Label(new Rect(panelA.x + Pad, panelA.y + 158f, PanelWidth - Pad * 2f, 24f), _cmText, _labelStyle);
                // 面板 B 臂长标签
                GUI.Label(new Rect(panelB.x + Pad, panelB.y + 146f, 110f, 24f), "臂长（2~12）", _labelStyle);
                // 面板 D FOV 当前值
                GUI.Label(new Rect(panelD.x + Pad, panelD.y + 52f, 110f, 24f), _fovText, _labelStyle);
            }

            // 控件在所有 EventType 执行，保证文本框输入与按钮 MouseDown/Up 成对
            HandleGamePanel(panelA);
            HandleCrosshairPanel(panelB);
            HandleTargetPanel(panelC);
            HandleVideoPanel(panelD);

            if (GUI.Button(saveRect, "保存并返回"))
            {
                PersistenceService.Save(_settings, PersistenceService.SettingsPath);
                Close();
            }
            if (GUI.Button(cancelRect, "取消"))
            {
                // 放弃未保存修改：回读磁盘并整体重新应用
                _settings = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);
                InitBuffers();
                ApplyAll();
                Close();
            }
        }

        private void HandleGamePanel(Rect p)
        {
            float px = p.x + Pad;
            var prevColor = GUI.color;
            GUI.color = _settings.gameProfile == "cs2" ? Color.white : UnselectedColor;
            if (GUI.Button(new Rect(px, p.y + 44f, 100f, 30f), "CS2"))
            {
                SelectGame("cs2");
            }
            GUI.color = _settings.gameProfile == "valorant" ? Color.white : UnselectedColor;
            if (GUI.Button(new Rect(px + 116f, p.y + 44f, 100f, 30f), "Valorant"))
            {
                SelectGame("valorant");
            }
            GUI.color = prevColor;

            string newDpi = GUI.TextField(new Rect(px + 120f, p.y + 88f, 160f, 26f), _dpiText, 8);
            string newSens = GUI.TextField(new Rect(px + 120f, p.y + 122f, 160f, 26f), _sensText, 12);
            if (newDpi != _dpiText || newSens != _sensText)
            {
                _dpiText = newDpi;
                _sensText = newSens;
                UpdateCmText();
            }

            if (GUI.Button(new Rect(px, p.y + 196f, 160f, 32f), "应用灵敏度"))
            {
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
                }
            }
        }

        private void SelectGame(string game)
        {
            if (_settings.gameProfile == game) return;
            _settings.gameProfile = game;
            _settings.fov = GameProfiles.GetRecommendedHorizontalFov(game);
            _fovText = $"FOV {_settings.fov:F0}";
            UpdateCmText();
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

        private void HandleCrosshairPanel(Rect p)
        {
            float px = p.x + Pad;
            var prevColor = GUI.color;
            GUI.color = _settings.crosshair.style == "cross" ? Color.white : UnselectedColor;
            if (GUI.Button(new Rect(px, p.y + 44f, 90f, 30f), "十字"))
            {
                SetCrosshairStyle("cross");
            }
            GUI.color = _settings.crosshair.style == "dot" ? Color.white : UnselectedColor;
            if (GUI.Button(new Rect(px + 106f, p.y + 44f, 90f, 30f), "点"))
            {
                SetCrosshairStyle("dot");
            }
            GUI.color = _settings.crosshair.style == "circle" ? Color.white : UnselectedColor;
            if (GUI.Button(new Rect(px + 212f, p.y + 44f, 90f, 30f), "圆环"))
            {
                SetCrosshairStyle("circle");
            }
            GUI.color = prevColor;

            for (int i = 0; i < SwatchColors.Length; i++)
            {
                GUI.color = SwatchColors[i];
                if (GUI.Button(new Rect(px + i * 44f, p.y + 90f, 32f, 32f), string.Empty))
                {
                    _settings.crosshair.color = SwatchHex[i];
                    ApplyCrosshair();
                }
            }
            GUI.color = prevColor;

            float size = GUI.HorizontalSlider(new Rect(px + 120f, p.y + 150f, 280f, 20f),
                _settings.crosshair.size, 2f, 12f);
            int rounded = Mathf.RoundToInt(size);
            if (rounded != _settings.crosshair.size)
            {
                _settings.crosshair.size = rounded;
                ApplyCrosshair();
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
        }

        private void HandleTargetPanel(Rect p)
        {
            float px = p.x + Pad;
            var prevColor = GUI.color;
            for (int i = 0; i < SwatchColors.Length; i++)
            {
                GUI.color = SwatchColors[i];
                if (GUI.Button(new Rect(px + i * 44f, p.y + 60f, 32f, 32f), string.Empty))
                {
                    _settings.target.color = SwatchHex[i];
                    if (_spawner != null)
                    {
                        _spawner.SetTargetColor(SwatchColors[i]);
                    }
                }
            }
            GUI.color = prevColor;
        }

        private void HandleVideoPanel(Rect p)
        {
            float px = p.x + Pad;
            float fov = GUI.HorizontalSlider(new Rect(px + 120f, p.y + 56f, 280f, 20f), _settings.fov, 70f, 130f);
            if (!Mathf.Approximately(fov, _settings.fov))
            {
                _settings.fov = fov;
                _fovText = $"FOV {fov:F0}";
                if (_look != null)
                {
                    _look.SetHorizontalFov(fov);
                }
            }

            bool vSync = GUI.Toggle(new Rect(px, p.y + 100f, 200f, 24f), _settings.video.vSync, "垂直同步");
            if (vSync != _settings.video.vSync)
            {
                _settings.video.vSync = vSync;
                if (_perf != null)
                {
                    _perf.SetVSync(vSync);
                }
            }

            if (GUI.Button(new Rect(px, p.y + 140f, 220f, 32f), _fpsCapText))
            {
                int next = NextFpsCap(_settings.video.fpsCap);
                _settings.video.fpsCap = next;
                _fpsCapText = FpsCapLabel(next);
                if (_perf != null)
                {
                    _perf.SetFpsCap(next);
                }
            }
        }

        // 帧率上限循环：0→240→360→600→0
        private static int NextFpsCap(int current)
        {
            switch (current)
            {
                case 0: return 240;
                case 240: return 360;
                case 360: return 600;
                default: return 0;
            }
        }

        private static string FpsCapLabel(int cap)
        {
            return cap <= 0 ? "帧率上限：不限" : $"帧率上限：{cap}";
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

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                alignment = TextAnchor.MiddleCenter
            };
            _titleStyle.normal.textColor = Color.white;

            _panelTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft
            };
            _panelTitleStyle.normal.textColor = Color.white;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true
            };
            _labelStyle.normal.textColor = LabelColor;
        }
    }
}