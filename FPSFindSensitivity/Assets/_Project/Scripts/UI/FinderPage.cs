using FPSFind.Engine;
using FPSFind.Pure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>PSA 查找页（uGUI 四态）：Testing 顶部横幅（轮次圆点）/ WaitingContinue 全屏暂停（点击继续）/
    /// Compare 双面板 + 中央差值条 / Done 区间标尺 + 游戏换算。字符串只在状态键变化时构建，Update 零 GC。</summary>
    public class FinderPage : MonoBehaviour
    {
        // 全屏暂停背景：主题底色 + 0.92 透明度（静态只读，避免逐帧构造）
        private static readonly Color OverlayColor = new Color(UiTheme.Background.r, UiTheme.Background.g, UiTheme.Background.b, 0.92f);

        private const string DoneTitleText = "查找完成";
        private const string UnitText = "cm/360";
        private const int MaxRounds = 7;
        private const int MetricCount = 5;

        // Testing 横幅（spec §6.1）
        private const float BannerWidth = 760f;
        private const float BannerHeight = 56f;
        private const float BannerTop = 12f;
        private const float DotSize = 12f;
        private const float DotGap = 8f;
        private const float DotInset = 20f;

        // WaitingContinue 内容列（spec §6.2）
        private const float WaitingColumnWidth = 620f;
        private const float WaitingTitleHeight = 48f;
        private const float WaitingCaptionHeight = 26f;
        private const float WaitingNumberHeight = 72f;
        private const float WaitingUnitHeight = 20f;
        private const float WaitingBaselineHeight = 26f;
        private const float WaitingHintHeight = 32f;

        // Compare（spec §6.3）
        private const float ComparePanelWidth = 380f;
        private const float ComparePanelHeight = 340f;
        private const float ComparePanelX = 290f;
        private const float ComparePanelY = 20f;
        private const float CompareHeaderHeight = 48f;
        private const float CompareRowHeight = 52f;
        private const float DiffTrackWidth = 140f;
        private const float DiffTrackHeight = 8f;
        private const float DiffHalfWidth = 70f;

        // Done（spec §6.4）
        private const float RulerPanelWidth = 960f;
        private const float RulerPanelHeight = 190f;
        private const float RulerInset = 30f;
        private const float DoneColumnWidth = 960f;

        private FinderController _finder;

        private GameObject _canvasRoot;
        private Canvas _canvas;
        private GameObject _ownedEventSystem;
        private bool _active;

        // 文案缓存键：(State, RoundIndex, TestingHighPhase) 任一变化才重建，其余帧零拼接零分配
        private bool _built;
        private FinderState _lastState;
        private int _lastRoundIndex;
        private bool _lastHighPhase;

        private GameObject _testingRoot;
        private GameObject _waitingRoot;
        private GameObject _compareRoot;
        private GameObject _doneRoot;

        // Testing
        private readonly Image[] _roundDots = new Image[MaxRounds];
        private TextMeshProUGUI _bannerText;

        // WaitingContinue
        private TextMeshProUGUI _waitingTitle;
        private TextMeshProUGUI _waitingCaption;
        private TextMeshProUGUI _waitingNumber;
        private TextMeshProUGUI _waitingBaseline;
        private TextMeshProUGUI _continueHint;

        // Compare
        private TextMeshProUGUI _compareTitle;
        private TextMeshProUGUI _lowHeader;
        private TextMeshProUGUI _highHeader;
        private readonly TextMeshProUGUI[] _lowValues = new TextMeshProUGUI[MetricCount];
        private readonly TextMeshProUGUI[] _highValues = new TextMeshProUGUI[MetricCount];
        private readonly Image[] _diffFills = new Image[MetricCount];
        private readonly TextMeshProUGUI[] _diffTexts = new TextMeshProUGUI[MetricCount];
        private readonly float[] _diffs = new float[MetricCount];

        // Done
        private IntervalRuler _ruler;
        private TextMeshProUGUI _doneNumber;
        private TextMeshProUGUI _doneRange;
        private TextMeshProUGUI _doneCenter;
        private TextMeshProUGUI _cs2Text;
        private TextMeshProUGUI _valorantText;

        private void Awake()
        {
            // 先确保中文/数字字体可用，再一次性构建全部 uGUI 对象（构建期允许分配，热路径零 GC）
            UiTheme.EnsureFont();
            UiTheme.EnsureNumberFont();
            BuildUi();
        }

        private void Start()
        {
            _finder = FindObjectOfType<FinderController>();
        }

        private void Update()
        {
            // 守卫结果与上帧不同才切 canvas.enabled（平时仅布尔/枚举/整数比较，零 GC）
            bool active = _finder != null && _finder.IsActive;
            if (active != _active)
            {
                _canvas.enabled = active;
                _active = active;
                if (!active) _built = false;
            }
            if (!active) return;

            var state = _finder.State;
            if (!_built || state != _lastState ||
                _finder.RoundIndex != _lastRoundIndex ||
                _finder.TestingHighPhase != _lastHighPhase)
            {
                Rebuild(state);
                _lastState = state;
                _lastRoundIndex = _finder.RoundIndex;
                _lastHighPhase = _finder.TestingHighPhase;
                _built = true;
            }

            // 仅 WaitingContinue 态执行提示脉冲：Color struct 赋值零分配，0.75Hz 光敏安全
            if (state == FinderState.WaitingContinue)
            {
                Color c = _continueHint.color;
                c.a = 0.55f + 0.45f * Mathf.PingPong(Time.time * 1.5f, 1f);
                _continueHint.color = c;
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

        // 状态键变化时一次性构建该态文案/控件（字符串分配只在此处）
        private void Rebuild(FinderState state)
        {
            _testingRoot.SetActive(state == FinderState.Testing);
            _waitingRoot.SetActive(state == FinderState.WaitingContinue);
            _compareRoot.SetActive(state == FinderState.Compare);
            _doneRoot.SetActive(state == FinderState.Done);

            switch (state)
            {
                case FinderState.Testing:
                    RebuildTesting();
                    break;
                case FinderState.WaitingContinue:
                    RebuildWaiting();
                    break;
                case FinderState.Compare:
                    RebuildCompare();
                    break;
                case FinderState.Done:
                    RebuildDone();
                    break;
            }
        }

        private void RebuildTesting()
        {
            int roundIndex = _finder.RoundIndex;
            int roundCount = _finder.RoundCount;
            for (int i = 0; i < MaxRounds; i++)
            {
                if (i >= roundCount)
                {
                    _roundDots[i].gameObject.SetActive(false);
                    continue;
                }
                _roundDots[i].gameObject.SetActive(true);
                // 已完成暖灰 / 当前琥珀 / 未到深灰
                _roundDots[i].color = i < roundIndex ? UiTheme.TextSecondary
                    : (i == roundIndex ? UiTheme.Accent : UiTheme.PanelPressed);
            }
            bool high = _finder.TestingHighPhase;
            _bannerText.text = FinderPrompts.TestingBanner(roundIndex, roundCount, high, high ? _finder.CurrentHigh : _finder.CurrentLow);
        }

        private void RebuildWaiting()
        {
            _waitingTitle.text = FinderPrompts.WaitingTitle(_finder.RoundIndex, _finder.RoundCount, _finder.TestingHighPhase);
            _waitingCaption.text = FinderPrompts.WaitingCaption(_finder.TestingHighPhase);
            _waitingNumber.text = $"{_finder.NextRoundCmPer360:F1}";
            _waitingBaseline.text = FinderPrompts.WaitingBaseline(_finder.BaseCmPer360);
        }

        private void RebuildCompare()
        {
            _compareTitle.text = FinderPrompts.CompareTitle(_finder.RoundIndex, _finder.RoundCount);
            _lowHeader.text = FinderPrompts.TierHeader(false, _finder.CurrentLow);
            _highHeader.text = FinderPrompts.TierHeader(true, _finder.CurrentHigh);

            SessionResult low = _finder.ResultLow;
            SessionResult high = _finder.ResultHigh;
            FinderPrompts.CompareDiffs(low, high, _diffs);
            for (int i = 0; i < MetricCount; i++)
            {
                _lowValues[i].text = FinderPrompts.MetricValue(low, i);
                _highValues[i].text = FinderPrompts.MetricValue(high, i);
                _diffTexts[i].text = FinderPrompts.CompareDiffText(low, high, i);

                // 优的一侧琥珀着色：frac>0 高档优、frac<0 低档优、==0 双方默认
                float frac = _diffs[i];
                _lowValues[i].color = frac < 0f ? UiTheme.Accent : UiTheme.TextPrimary;
                _highValues[i].color = frac > 0f ? UiTheme.Accent : UiTheme.TextPrimary;

                // 琥珀填充：宽=|frac|*70，frac>0 向右、<0 向左（轨道中心为锚）
                float width = Mathf.Abs(frac) * DiffHalfWidth;
                var fillRect = _diffFills[i].rectTransform;
                fillRect.sizeDelta = new Vector2(width, DiffTrackHeight);
                fillRect.anchoredPosition = new Vector2(frac >= 0f ? width * 0.5f : -width * 0.5f, 0f);
            }
        }

        private void RebuildDone()
        {
            // 当前=中心：保存前尚未应用新灵敏度
            _ruler.SetData(_finder.FinalLow, _finder.FinalHigh, _finder.BaseCmPer360, _finder.BaseCmPer360);
            _doneNumber.text = $"{_finder.BaseCmPer360:F1}";
            _doneRange.text = FinderPrompts.DoneRange(_finder.FinalLow, _finder.FinalHigh);
            _doneCenter.text = FinderPrompts.DoneCenter(_finder.BaseCmPer360);
            _cs2Text.text = FinderPrompts.GameSensitivityText("cs2", _finder.Dpi, _finder.BaseCmPer360);
            _valorantText.text = FinderPrompts.GameSensitivityText("valorant", _finder.Dpi, _finder.BaseCmPer360);
        }

        private void BuildUi()
        {
            _canvas = UiKit.CreateCanvas("FinderCanvas", 15);
            _canvasRoot = _canvas.gameObject;
            _ownedEventSystem = UiKit.EnsureEventSystem();

            BuildTesting();
            BuildWaiting();
            BuildCompare();
            BuildDone();

            // 初始全隐藏，由 Update 守卫按状态点亮
            _testingRoot.SetActive(false);
            _waitingRoot.SetActive(false);
            _compareRoot.SetActive(false);
            _doneRoot.SetActive(false);
        }

        // Testing：顶部横幅，无全屏背景、全部 raycastTarget=false（不影响射击输入）
        private void BuildTesting()
        {
            _testingRoot = UiKit.CreateRect("TestingRoot", _canvasRoot.transform).gameObject;
            UiKit.Stretch(_testingRoot.GetComponent<RectTransform>());

            var banner = UiKit.CreatePanel("Banner", _testingRoot.transform, BannerWidth, BannerHeight, true);
            var bannerRect = banner.rectTransform;
            bannerRect.anchorMin = new Vector2(0.5f, 1f);
            bannerRect.anchorMax = new Vector2(0.5f, 1f);
            bannerRect.pivot = new Vector2(0.5f, 1f);
            bannerRect.anchoredPosition = new Vector2(0f, -BannerTop);

            // 轮次圆点：左内缩 20、gap 8、垂直居中
            for (int i = 0; i < MaxRounds; i++)
            {
                var dot = UiKit.CreateImage("RoundDot" + i, bannerRect, UiTheme.PanelPressed);
                var dotRect = dot.rectTransform;
                dotRect.anchorMin = new Vector2(0f, 0.5f);
                dotRect.anchorMax = new Vector2(0f, 0.5f);
                dotRect.pivot = new Vector2(0.5f, 0.5f);
                dotRect.anchoredPosition = new Vector2(DotInset + i * (DotSize + DotGap) + DotSize * 0.5f, 0f);
                dotRect.sizeDelta = new Vector2(DotSize, DotSize);
                _roundDots[i] = dot;
            }

            // 横幅文本：圆点右侧（7 圆点占 20+7*12+6*8=152，再留 16 间隙）
            float textLeft = DotInset + MaxRounds * (DotSize + DotGap) - DotGap + 16f;
            _bannerText = UiKit.CreateText("BannerText", bannerRect, string.Empty, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            var textRect = _bannerText.rectTransform;
            textRect.anchorMin = new Vector2(0f, 0.5f);
            textRect.anchorMax = new Vector2(0f, 0.5f);
            textRect.pivot = new Vector2(0f, 0.5f);
            textRect.anchoredPosition = new Vector2(textLeft, 0f);
            textRect.sizeDelta = new Vector2(BannerWidth - textLeft - 20f, BannerHeight);
        }

        // WaitingContinue：全屏暂停；全屏透明按钮继续，放弃按钮兄弟序最后（射线优先命中）
        private void BuildWaiting()
        {
            _waitingRoot = UiKit.CreateRect("WaitingRoot", _canvasRoot.transform).gameObject;
            var rootRect = _waitingRoot.GetComponent<RectTransform>();
            UiKit.Stretch(rootRect);

            var background = UiKit.CreateImage("Background", rootRect, OverlayColor);
            UiKit.Stretch(background.rectTransform);

            // 全屏继续按钮：alpha=0、transition=None，点击任意处继续（0.3s 防误触由 Engine 守卫）
            var continueRect = UiKit.CreateRect("ContinueButton", rootRect);
            UiKit.Stretch(continueRect);
            var continueImage = continueRect.gameObject.AddComponent<Image>();
            continueImage.color = new Color(0f, 0f, 0f, 0f);
            continueImage.raycastTarget = true;
            var continueButton = continueRect.gameObject.AddComponent<Button>();
            continueButton.targetGraphic = continueImage;
            continueButton.transition = Selectable.Transition.None;
            continueButton.onClick.AddListener(() => _finder.ContinueNextRound());

            // 内容列 620 居中（全 raycastTarget=false，射线穿透到继续按钮）
            var column = UiKit.CreateRect("Column", rootRect);
            column.anchorMin = new Vector2(0.5f, 0.5f);
            column.anchorMax = new Vector2(0.5f, 0.5f);
            column.pivot = new Vector2(0.5f, 0.5f);
            column.anchoredPosition = Vector2.zero;

            float y = 0f;
            _waitingTitle = UiKit.CreateText("Title", column, string.Empty, UiTheme.FontTitle, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(_waitingTitle.rectTransform, y, WaitingColumnWidth, WaitingTitleHeight);
            y += WaitingTitleHeight + 8f;

            _waitingCaption = UiKit.CreateText("Caption", column, string.Empty, UiTheme.FontBody, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(_waitingCaption.rectTransform, y, WaitingColumnWidth, WaitingCaptionHeight);
            y += WaitingCaptionHeight + 16f;

            _waitingNumber = UiKit.CreateNumber("NextNumber", column, string.Empty, UiTheme.FontBig, UiTheme.Accent, TextAlignmentOptions.Center);
            UiKit.PlaceTop(_waitingNumber.rectTransform, y, WaitingColumnWidth, WaitingNumberHeight);
            y += WaitingNumberHeight + 4f;

            var unit = UiKit.CreateText("Unit", column, UnitText, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(unit.rectTransform, y, WaitingColumnWidth, WaitingUnitHeight);
            y += WaitingUnitHeight + 16f;

            _waitingBaseline = UiKit.CreateText("Baseline", column, string.Empty, UiTheme.FontBody, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(_waitingBaseline.rectTransform, y, WaitingColumnWidth, WaitingBaselineHeight);
            y += WaitingBaselineHeight + 24f;

            _continueHint = UiKit.CreateText("ContinueHint", column, FinderPrompts.ContinueHint, UiTheme.FontBody, UiTheme.Accent, TextAlignmentOptions.Center);
            UiKit.PlaceTop(_continueHint.rectTransform, y, WaitingColumnWidth, WaitingHintHeight);
            y += WaitingHintHeight;

            column.sizeDelta = new Vector2(WaitingColumnWidth, y);

            // 放弃按钮：兄弟序最后，压在继续按钮之上（射线优先命中）
            var cancel = UiKit.CreateButton("CancelButton", rootRect, "放弃查找", 200f, 40f, () => _finder.Cancel());
            ((RectTransform)cancel.transform).anchoredPosition = new Vector2(0f, -(y * 0.5f + 24f + 20f));
        }

        // Compare：左右双面板 + 中央逐指标差值条 + 选档大按钮
        private void BuildCompare()
        {
            _compareRoot = UiKit.CreateRect("CompareRoot", _canvasRoot.transform).gameObject;
            var rootRect = _compareRoot.GetComponent<RectTransform>();
            UiKit.Stretch(rootRect);

            var background = UiKit.CreateImage("Background", rootRect, OverlayColor);
            UiKit.Stretch(background.rectTransform);

            _compareTitle = UiKit.CreateText("Title", rootRect, string.Empty, UiTheme.FontTitle, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(_compareTitle.rectTransform, 60f, 960f, 48f);

            var lowPanel = UiKit.CreatePanel("LowPanel", rootRect, ComparePanelWidth, ComparePanelHeight, false);
            ((RectTransform)lowPanel.transform).anchoredPosition = new Vector2(-ComparePanelX, ComparePanelY);
            var highPanel = UiKit.CreatePanel("HighPanel", rootRect, ComparePanelWidth, ComparePanelHeight, false);
            ((RectTransform)highPanel.transform).anchoredPosition = new Vector2(ComparePanelX, ComparePanelY);

            _lowHeader = BuildMetricPanel(lowPanel.rectTransform, false);
            _highHeader = BuildMetricPanel(highPanel.rectTransform, true);

            // 中央差值列：5 行与面板行对齐（面板顶边 +170，头 48，行高 52）
            float panelTop = ComparePanelY + ComparePanelHeight * 0.5f;
            for (int i = 0; i < MetricCount; i++)
            {
                float rowCenterY = panelTop - CompareHeaderHeight - i * CompareRowHeight - CompareRowHeight * 0.5f;
                var row = UiKit.CreateRect("DiffRow" + i, rootRect);
                row.anchorMin = new Vector2(0.5f, 0.5f);
                row.anchorMax = new Vector2(0.5f, 0.5f);
                row.pivot = new Vector2(0.5f, 0.5f);
                row.anchoredPosition = new Vector2(0f, rowCenterY);
                row.sizeDelta = new Vector2(160f, CompareRowHeight);

                var track = UiKit.CreateImage("Track", row, UiTheme.PanelPressed);
                var trackRect = track.rectTransform;
                trackRect.anchorMin = new Vector2(0.5f, 0.5f);
                trackRect.anchorMax = new Vector2(0.5f, 0.5f);
                trackRect.pivot = new Vector2(0.5f, 0.5f);
                trackRect.anchoredPosition = new Vector2(0f, 8f);
                trackRect.sizeDelta = new Vector2(DiffTrackWidth, DiffTrackHeight);

                var notch = UiKit.CreateImage("Notch", trackRect, UiTheme.Border);
                var notchRect = notch.rectTransform;
                notchRect.anchorMin = new Vector2(0.5f, 0.5f);
                notchRect.anchorMax = new Vector2(0.5f, 0.5f);
                notchRect.pivot = new Vector2(0.5f, 0.5f);
                notchRect.anchoredPosition = Vector2.zero;
                notchRect.sizeDelta = new Vector2(2f, 12f);

                var fill = UiKit.CreateImage("Fill", trackRect, UiTheme.Accent);
                var fillRect = fill.rectTransform;
                fillRect.anchorMin = new Vector2(0.5f, 0.5f);
                fillRect.anchorMax = new Vector2(0.5f, 0.5f);
                fillRect.pivot = new Vector2(0.5f, 0.5f);
                fillRect.anchoredPosition = Vector2.zero;
                fillRect.sizeDelta = new Vector2(0f, DiffTrackHeight);
                _diffFills[i] = fill;

                _diffTexts[i] = UiKit.CreateNumber("DiffText", row, string.Empty, 14f, UiTheme.TextSecondary, TextAlignmentOptions.Center);
                var diffRect = _diffTexts[i].rectTransform;
                diffRect.anchorMin = new Vector2(0.5f, 0.5f);
                diffRect.anchorMax = new Vector2(0.5f, 0.5f);
                diffRect.pivot = new Vector2(0.5f, 0.5f);
                diffRect.anchoredPosition = new Vector2(0f, -14f);
                diffRect.sizeDelta = new Vector2(160f, 20f);
            }

            var hint = UiKit.CreateText("Hint", rootRect, FinderPrompts.CompareHint, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            PlaceCenter(hint.rectTransform, 0f, -200f, 960f, 24f);

            // 按钮动作与 OnGUI 版逐字一致：低档更好→Choose(true)、高档更好→Choose(false)
            var lowButton = UiKit.CreateButton("LowButton", rootRect, "低档更好", 220f, 48f, () => _finder.Choose(true));
            ((RectTransform)lowButton.transform).anchoredPosition = new Vector2(-120f, -250f);
            var highButton = UiKit.CreateButton("HighButton", rootRect, "高档更好", 220f, 48f, () => _finder.Choose(false));
            ((RectTransform)highButton.transform).anchoredPosition = new Vector2(120f, -250f);
        }

        // 面板头 + 5 指标行（标签左 / 值右）；返回值文本数组由调用方字段持有
        private TextMeshProUGUI BuildMetricPanel(RectTransform panel, bool isHigh)
        {
            var header = UiKit.CreateText("Header", panel, string.Empty, 20f, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(header.rectTransform, 0f, ComparePanelWidth, CompareHeaderHeight);

            var values = isHigh ? _highValues : _lowValues;
            for (int i = 0; i < MetricCount; i++)
            {
                float top = CompareHeaderHeight + i * CompareRowHeight;
                var label = UiKit.CreateText("Label" + i, panel, FinderPrompts.MetricLabels[i], UiTheme.FontBody, UiTheme.TextSecondary, TextAlignmentOptions.MidlineLeft);
                var labelRect = label.rectTransform;
                labelRect.anchorMin = new Vector2(0f, 1f);
                labelRect.anchorMax = new Vector2(0f, 1f);
                labelRect.pivot = new Vector2(0f, 1f);
                labelRect.anchoredPosition = new Vector2(20f, -top);
                labelRect.sizeDelta = new Vector2(150f, CompareRowHeight);

                values[i] = UiKit.CreateNumber("Value" + i, panel, string.Empty, 22f, UiTheme.TextPrimary, TextAlignmentOptions.MidlineRight);
                var valueRect = values[i].rectTransform;
                valueRect.anchorMin = new Vector2(1f, 1f);
                valueRect.anchorMax = new Vector2(1f, 1f);
                valueRect.pivot = new Vector2(1f, 1f);
                valueRect.anchoredPosition = new Vector2(-20f, -top);
                valueRect.sizeDelta = new Vector2(170f, CompareRowHeight);
            }
            return header;
        }

        // Done：区间标尺 + 中心大数字 + 换算面板 + 保存（主按钮）/放弃
        private void BuildDone()
        {
            _doneRoot = UiKit.CreateRect("DoneRoot", _canvasRoot.transform).gameObject;
            var rootRect = _doneRoot.GetComponent<RectTransform>();
            UiKit.Stretch(rootRect);

            var background = UiKit.CreateImage("Background", rootRect, OverlayColor);
            UiKit.Stretch(background.rectTransform);

            var title = UiKit.CreateText("Title", rootRect, DoneTitleText, UiTheme.FontTitle, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(title.rectTransform, 60f, 960f, 48f);

            var column = UiKit.CreateRect("Column", rootRect);
            column.anchorMin = new Vector2(0.5f, 0.5f);
            column.anchorMax = new Vector2(0.5f, 0.5f);
            column.pivot = new Vector2(0.5f, 0.5f);
            column.anchoredPosition = new Vector2(0f, -20f);

            float y = 0f;
            var rulerPanel = UiKit.CreatePanel("RulerPanel", column, RulerPanelWidth, RulerPanelHeight, true);
            UiKit.PlaceTop(rulerPanel.rectTransform, y, RulerPanelWidth, RulerPanelHeight);
            y += RulerPanelHeight + 16f;

            // 标尺：Stretch 内缩 30
            var rulerRect = UiKit.CreateRect("Ruler", rulerPanel.rectTransform);
            rulerRect.anchorMin = Vector2.zero;
            rulerRect.anchorMax = Vector2.one;
            rulerRect.offsetMin = new Vector2(RulerInset, RulerInset);
            rulerRect.offsetMax = new Vector2(-RulerInset, -RulerInset);
            _ruler = rulerRect.gameObject.AddComponent<IntervalRuler>();

            _doneNumber = UiKit.CreateNumber("CenterNumber", column, string.Empty, UiTheme.FontBig, UiTheme.Accent, TextAlignmentOptions.Center);
            UiKit.PlaceTop(_doneNumber.rectTransform, y, DoneColumnWidth, 72f);
            y += 72f + 8f;

            _doneRange = UiKit.CreateText("Range", column, string.Empty, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(_doneRange.rectTransform, y, DoneColumnWidth, 28f);
            y += 28f + 8f;

            _doneCenter = UiKit.CreateText("CenterHint", column, string.Empty, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(_doneCenter.rectTransform, y, DoneColumnWidth, 24f);
            y += 24f + 16f;

            // 换算行：两迷你面板 300×70
            var gamesRow = UiKit.CreateRect("GamesRow", column);
            UiKit.PlaceTop(gamesRow, y, DoneColumnWidth, 70f);
            var cs2Panel = UiKit.CreatePanel("Cs2Panel", gamesRow, 300f, 70f, false);
            ((RectTransform)cs2Panel.transform).anchoredPosition = new Vector2(-160f, 0f);
            var valorantPanel = UiKit.CreatePanel("ValorantPanel", gamesRow, 300f, 70f, false);
            ((RectTransform)valorantPanel.transform).anchoredPosition = new Vector2(160f, 0f);
            _cs2Text = UiKit.CreateText("Cs2Text", cs2Panel.rectTransform, string.Empty, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            UiKit.Stretch(_cs2Text.rectTransform);
            _valorantText = UiKit.CreateText("ValorantText", valorantPanel.rectTransform, string.Empty, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            UiKit.Stretch(_valorantText.rectTransform);
            y += 70f + 24f;

            // 按钮动作与 OnGUI 版逐字一致：保存→SaveAndExit、放弃→Cancel
            var buttonsRow = UiKit.CreateRect("ButtonsRow", column);
            UiKit.PlaceTop(buttonsRow, y, DoneColumnWidth, 48f);
            var saveButton = UiKit.CreateButton("SaveButton", buttonsRow, "保存为我的灵敏度", 260f, 48f, () => _finder.SaveAndExit());
            ((RectTransform)saveButton.transform).anchoredPosition = new Vector2(-110f, 0f);
            UiKit.StylePrimary(saveButton); // 主按钮琥珀底深色字（M2-01d1 契约）
            var cancelButton = UiKit.CreateButton("CancelButton", buttonsRow, "放弃结果", 200f, 48f, () => _finder.Cancel());
            ((RectTransform)cancelButton.transform).anchoredPosition = new Vector2(140f, 0f);
            y += 48f;

            column.sizeDelta = new Vector2(DoneColumnWidth, y);
        }

        // 居中固定坐标：anchor/pivot=(0.5,0.5)
        private static void PlaceCenter(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}