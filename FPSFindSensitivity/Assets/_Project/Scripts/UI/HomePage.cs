using FPSFind.Engine;
using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.UI
{
    /// <summary>首页（面板分区）：标题 / 当前灵敏度 / 五按钮操作 / 底部提示；仅 Idle 且查找非活跃且设置页与历史页关闭时显示。</summary>
    public class HomePage : MonoBehaviour
    {
        private static readonly Color BackgroundColor = new Color(0.04f, 0.05f, 0.08f, 0.96f);
        private static readonly Color SubtitleColor = new Color(0.75f, 0.78f, 0.82f, 1f);

        private const float ColumnWidth = 640f;
        private const float TitlePanelHeight = 100f;
        private const float SensitivityPanelHeight = 90f;
        private const float ActionsPanelHeight = 272f;
        private const float HintPanelHeight = 56f;
        private const float PanelGap = 16f;
        private const float ActionButtonWidth = 560f;
        private const float ActionButtonHeight = 40f;
        private const float ActionButtonGap = 12f;
        private const float ActionButtonTop = 12f;

        private const string SubtitleText = "找到你的最佳灵敏度 · 一轮 60 秒";
        private const string HintText = "训练：空格也可开局 · 查找：全程自动换灵敏度，只需每轮选更好的一档";

        private TaskRunner _runner;
        private FinderController _finder;
        private SettingsPage _settings;
        private HistoryPage _history;
        private bool _settingsWasOpen;
        // 灵敏度文案只在 Start 与设置页关闭后的下一帧构建一次（含 DPI 与双游戏换算）
        private string _sensitivityText = string.Empty;
        private GUIStyle _titleStyle;
        private GUIStyle _subtitleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _hintStyle;

        private void Start()
        {
            _runner = FindObjectOfType<TaskRunner>();
            _finder = FindObjectOfType<FinderController>();
            _settings = FindObjectOfType<SettingsPage>();
            _history = FindObjectOfType<HistoryPage>();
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
        }

        private void ReloadSensitivity()
        {
            var s = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);
            double cm = GameProfiles.ToCmPer360(s.gameProfile, s.dpi, s.sensitivity);
            double cs2 = GameProfiles.ToGameSensitivity("cs2", s.dpi, cm);
            double valorant = GameProfiles.ToGameSensitivity("valorant", s.dpi, cm);
            _sensitivityText = $"当前灵敏度 {cm:F2} cm/360（DPI {s.dpi}）\nCS2 {cs2:F3} ｜ Valorant {valorant:F3}";
        }

        private void OnGUI()
        {
            if (_runner == null || _runner.UiSuppressed || _runner.State != TaskState.Idle) return;
            if (_finder != null && _finder.IsActive) return;
            if (_settings != null && _settings.IsOpen) return;
            if (_history != null && _history.IsOpen) return;

            EnsureStyles();

            // 固定 Rect 布局：各 EventType 下坐标一致，按钮点击不漂移
            float x = (Screen.width - ColumnWidth) * 0.5f;
            float contentHeight = TitlePanelHeight + SensitivityPanelHeight + ActionsPanelHeight + HintPanelHeight + PanelGap * 3f;
            float y = Mathf.Max(16f, (Screen.height - contentHeight) * 0.5f);

            var titleRect = new Rect(x, y, ColumnWidth, TitlePanelHeight);
            var sensitivityRect = new Rect(x, titleRect.yMax + PanelGap, ColumnWidth, SensitivityPanelHeight);
            var actionsRect = new Rect(x, sensitivityRect.yMax + PanelGap, ColumnWidth, ActionsPanelHeight);
            var hintRect = new Rect(x, actionsRect.yMax + PanelGap, ColumnWidth, HintPanelHeight);

            float buttonX = x + (ColumnWidth - ActionButtonWidth) * 0.5f;
            float buttonY = actionsRect.y + ActionButtonTop;
            var quickRect = new Rect(buttonX, buttonY, ActionButtonWidth, ActionButtonHeight);
            var normalRect = new Rect(buttonX, buttonY + ActionButtonHeight + ActionButtonGap, ActionButtonWidth, ActionButtonHeight);
            var trainRect = new Rect(buttonX, buttonY + (ActionButtonHeight + ActionButtonGap) * 2f, ActionButtonWidth, ActionButtonHeight);
            var historyRect = new Rect(buttonX, buttonY + (ActionButtonHeight + ActionButtonGap) * 3f, ActionButtonWidth, ActionButtonHeight);
            var settingsRect = new Rect(buttonX, buttonY + (ActionButtonHeight + ActionButtonGap) * 4f, ActionButtonWidth, ActionButtonHeight);

            if (Event.current.type == EventType.Repaint)
            {
                var prevColor = GUI.color;
                GUI.color = BackgroundColor;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevColor;

                GUI.Box(titleRect, string.Empty);
                GUI.Label(new Rect(titleRect.x, titleRect.y + 12f, titleRect.width, 44f), "FPS 灵敏度查找器", _titleStyle);
                GUI.Label(new Rect(titleRect.x, titleRect.y + 58f, titleRect.width, 28f), SubtitleText, _subtitleStyle);

                GUI.Box(sensitivityRect, string.Empty);
                GUI.Label(new Rect(sensitivityRect.x + 16f, sensitivityRect.y, sensitivityRect.width - 32f, sensitivityRect.height),
                    _sensitivityText, _bodyStyle);

                GUI.Box(actionsRect, string.Empty);
                GUI.Box(hintRect, string.Empty);
                GUI.Label(new Rect(hintRect.x + 16f, hintRect.y, hintRect.width - 32f, hintRect.height), HintText, _hintStyle);
            }

            // 按钮在所有 EventType 都执行；查找组件未就位时禁用两个查找按钮
            bool prevEnabled = GUI.enabled;
            GUI.enabled = _finder != null;
            if (GUI.Button(quickRect, "快速查找灵敏度（约 6 分钟）"))
            {
                _finder.Start(true);
            }
            if (GUI.Button(normalRect, "正常查找灵敏度（约 14 分钟）"))
            {
                _finder.Start(false);
            }
            GUI.enabled = prevEnabled;

            if (GUI.Button(trainRect, "自由训练（60 秒一轮）"))
            {
                _runner.Restart();
            }

            GUI.enabled = _history != null;
            if (GUI.Button(historyRect, "历史成绩"))
            {
                _history.Open();
            }
            GUI.enabled = prevEnabled;

            GUI.enabled = _settings != null;
            if (GUI.Button(settingsRect, "设置"))
            {
                _settings.Open();
            }
            GUI.enabled = prevEnabled;
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                alignment = TextAnchor.MiddleCenter
            };
            _titleStyle.normal.textColor = Color.white;

            _subtitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter
            };
            _subtitleStyle.normal.textColor = SubtitleColor;

            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true
            };
            _bodyStyle.normal.textColor = Color.white;

            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _hintStyle.normal.textColor = SubtitleColor;
        }
    }
}