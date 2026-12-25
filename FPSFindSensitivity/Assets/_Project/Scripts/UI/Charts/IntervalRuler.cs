using FPSFind.Pure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>区间标尺（Done 态）：刻度轴 + 琥珀区间带 [low,high] + 中心刻度 + 当前灵敏度三角标记。
    /// SetData 仅状态进入时调用一次；OnPopulateMesh 零堆分配。</summary>
    public class IntervalRuler : MaskableGraphic
    {
        private const int TickCapacity = 9;

        // 预分配缓冲：SetData 算好像素坐标，OnPopulateMesh 只读，零堆分配
        private readonly double[] _ticks = new double[TickCapacity];
        private readonly float[] _tickX = new float[TickCapacity];
        private int _count;
        private bool _valid;
        private float _bandMinX;
        private float _bandMaxX;
        private float _centerX;
        private float _currentX;
        private float _axisY;

        // 标签池：首次 SetData 懒创建，之后复用（9 刻度 + 中心 + 当前）
        private readonly TextMeshProUGUI[] _tickLabels = new TextMeshProUGUI[TickCapacity];
        private TextMeshProUGUI _centerLabel;
        private TextMeshProUGUI _currentLabel;
        private bool _labelsBuilt;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false; // 标尺不参与射线拾取
        }

        /// <summary>设置区间 [low,high]、中心值与当前灵敏度（cm/360）。仅状态进入时调用一次；
        /// 非法数据（NaN/Infinity 等）隐藏全部标签并画空。调用前须 UiTheme.EnsureFont/EnsureNumberFont。</summary>
        public void SetData(double low, double high, double center, double current)
        {
            EnsureLabels();

            _count = ChartMath.IntervalTicks(low, high, _ticks);
            if (_count <= 0)
            {
                _valid = false;
                HideAllLabels();
                SetVerticesDirty();
                return;
            }
            _valid = true;

            double axisMin = _ticks[0];
            double axisMax = _ticks[_count - 1];
            double step = _count > 1 ? _ticks[1] - _ticks[0] : 1.0;
            // 当前值越出刻度轴时外扩一格，保证标记可见
            if (current < axisMin) axisMin = current - step;
            if (current > axisMax) axisMax = current + step;
            // 单刻度退化（low>=high）且当前值恰在轴上：左右各扩一格防除零
            if (axisMax <= axisMin)
            {
                axisMin -= step;
                axisMax += step;
            }

            Rect rect = rectTransform.rect;
            double range = axisMax - axisMin;
            for (int i = 0; i < _count; i++)
            {
                _tickX[i] = rect.xMin + (float)((_ticks[i] - axisMin) / range) * rect.width;
            }
            _bandMinX = rect.xMin + (float)((low - axisMin) / range) * rect.width;
            _bandMaxX = rect.xMin + (float)((high - axisMin) / range) * rect.width;
            _centerX = rect.xMin + (float)((center - axisMin) / range) * rect.width;
            _currentX = rect.xMin + (float)((current - axisMin) / range) * rect.width;
            _axisY = rect.yMin + rect.height * 0.45f;

            // 刻度标签：步长 >=1 用整数，否则一位小数；超出 count 的隐藏
            string format = step >= 1.0 ? "F0" : "F1";
            for (int i = 0; i < TickCapacity; i++)
            {
                if (i >= _count)
                {
                    _tickLabels[i].gameObject.SetActive(false);
                    continue;
                }
                _tickLabels[i].gameObject.SetActive(true);
                _tickLabels[i].text = _ticks[i].ToString(format);
                PlaceLabel(_tickLabels[i].rectTransform, rect, _tickX[i], _axisY - 34f, 60f, 20f);
            }

            _centerLabel.gameObject.SetActive(true);
            _centerLabel.text = $"中心 {center:F1}";
            PlaceLabel(_centerLabel.rectTransform, rect, _centerX, _axisY + 44f, 160f, 24f);

            _currentLabel.gameObject.SetActive(true);
            _currentLabel.text = $"当前 {current:F1}";
            PlaceLabel(_currentLabel.rectTransform, rect, _currentX, _axisY + 22f, 160f, 20f);

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_valid) return;

            Rect rect = rectTransform.rect;

            // 区间带（底层）：[low,high] 半透明琥珀
            AddQuad(vh, _bandMinX, _axisY - 16f, _bandMaxX, _axisY + 16f, UiTheme.IntervalBand);
            // 轴线：高 2，Border 色
            AddQuad(vh, rect.xMin, _axisY - 1f, rect.xMax, _axisY + 1f, UiTheme.Border);
            // 每刻度竖线 2×10（轴线下方）
            for (int i = 0; i < _count; i++)
            {
                AddQuad(vh, _tickX[i] - 1f, _axisY - 10f, _tickX[i] + 1f, _axisY, UiTheme.TextSecondary);
            }
            // 中心标记 3×32 跨轴线，Accent
            AddQuad(vh, _centerX - 1.5f, _axisY - 16f, _centerX + 1.5f, _axisY + 16f, UiTheme.Accent);
            // 当前标记倒三角：顶点 axisY+4、底边 axisY+16、宽 12
            AddTriangle(vh, _currentX, _axisY + 4f, _currentX - 6f, _axisY + 16f, _currentX + 6f, _axisY + 16f, UiTheme.TextSecondary);
        }

        // 标签池懒创建：仅首次 SetData 分配，之后复用
        private void EnsureLabels()
        {
            if (_labelsBuilt) return;
            _labelsBuilt = true;
            for (int i = 0; i < TickCapacity; i++)
            {
                _tickLabels[i] = UiKit.CreateNumber("TickLabel" + i, rectTransform, string.Empty, 14f, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            }
            _centerLabel = UiKit.CreateText("CenterLabel", rectTransform, string.Empty, 16f, UiTheme.Accent, TextAlignmentOptions.Center);
            _currentLabel = UiKit.CreateText("CurrentLabel", rectTransform, string.Empty, 14f, UiTheme.TextSecondary, TextAlignmentOptions.Center);
        }

        private void HideAllLabels()
        {
            for (int i = 0; i < TickCapacity; i++)
            {
                _tickLabels[i].gameObject.SetActive(false);
            }
            _centerLabel.gameObject.SetActive(false);
            _currentLabel.gameObject.SetActive(false);
        }

        // 以父 rect 左下角为锚点基准定位：与 OnPopulateMesh 的 rect 局部坐标同一空间，任意 pivot 下均对齐
        private static void PlaceLabel(RectTransform label, Rect rect, float x, float y, float width, float height)
        {
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.zero;
            label.pivot = new Vector2(0.5f, 0.5f);
            label.anchoredPosition = new Vector2(x - rect.xMin, y - rect.yMin);
            label.sizeDelta = new Vector2(width, height);
        }

        // UIVertex 为 struct：四个局部顶点 + AddVert/AddTriangle 组 quad，全程零堆分配（照 BarChart 模式）
        private static void AddQuad(VertexHelper vh, float xMin, float yMin, float xMax, float yMax, Color color)
        {
            int start = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = color;
            // 顶点序 左下→左上→右上→右下：与 uGUI 正面绕序一致
            v.position = new Vector2(xMin, yMin); vh.AddVert(v);
            v.position = new Vector2(xMin, yMax); vh.AddVert(v);
            v.position = new Vector2(xMax, yMax); vh.AddVert(v);
            v.position = new Vector2(xMax, yMin); vh.AddVert(v);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }

        // 三顶点三角形（当前标记倒三角），零堆分配
        private static void AddTriangle(VertexHelper vh, float ax, float ay, float bx, float by, float cx, float cy, Color color)
        {
            int start = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = color;
            v.position = new Vector2(ax, ay); vh.AddVert(v);
            v.position = new Vector2(bx, by); vh.AddVert(v);
            v.position = new Vector2(cx, cy); vh.AddVert(v);
            vh.AddTriangle(start, start + 1, start + 2);
        }
    }
}