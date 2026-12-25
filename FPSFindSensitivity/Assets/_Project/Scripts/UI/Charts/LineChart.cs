using UnityEngine;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>折线图（历史曲线）：主折线 + 可选区间带 + 可选均值虚线；仅 Setter 时 SetVerticesDirty，OnPopulateMesh 零堆分配。</summary>
    public class LineChart : MaskableGraphic
    {
        public const int Capacity = 30;

        private const float LineWidth = 2f;
        private const float AverageLineWidth = 1f;
        private const float DashSolid = 6f;
        private const float DashGap = 4f;

        // 预分配归一化缓存：Setter 拷贝并归一化（复用 SetSeries 的 min/max），OnPopulateMesh 只读，零堆分配
        private readonly float[] _norm = new float[Capacity];
        private readonly float[] _lowNorm = new float[Capacity];
        private readonly float[] _highNorm = new float[Capacity];
        private int _count;
        private int _bandCount;
        private float _min;
        private float _max;
        private float _averageNorm;
        private bool _hasAverage;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false; // 曲线不参与射线拾取
        }

        /// <summary>主折线数据（原始值 + Y 轴范围）。count&lt;2 不画线；null 清空。内部归一化 clamp 0..1；max&lt;=min 时按 range=1 处理。
        /// 调用顺序约定：先 SetSeries 再 SetBand/SetAverage（后两者复用本次 min/max）。仅此处与下方 Setter SetVerticesDirty。</summary>
        public void SetSeries(float[] values, int count, float min, float max)
        {
            _min = min;
            _max = max;
            if (values == null || count < 2)
            {
                // 清空时连同区间带与均值线一并失效，防止旧数据残留（两者依赖本次 min/max 与 X 布局）
                _count = 0;
                _bandCount = 0;
                _hasAverage = false;
                SetVerticesDirty();
                return;
            }
            int n = count > Capacity ? Capacity : count;
            for (int i = 0; i < n; i++)
            {
                float v = i < values.Length ? values[i] : 0f;
                _norm[i] = Normalize(v);
            }
            _count = n;
            SetVerticesDirty();
        }

        /// <summary>区间带（与主折线同 X 布局）：lows/highs 逐点上下界，半透明琥珀四边形条带。null 或 count&lt;2 清空带。
        /// 训练局无区间：调用方填 low=high=值（零高度带不可见）。</summary>
        public void SetBand(float[] lows, float[] highs, int count)
        {
            if (lows == null || highs == null || count < 2)
            {
                _bandCount = 0;
                SetVerticesDirty();
                return;
            }
            int n = count > Capacity ? Capacity : count;
            for (int i = 0; i < n; i++)
            {
                float lo = i < lows.Length ? lows[i] : 0f;
                float hi = i < highs.Length ? highs[i] : 0f;
                _lowNorm[i] = Normalize(lo);
                _highNorm[i] = Normalize(hi);
            }
            _bandCount = n;
            SetVerticesDirty();
        }

        /// <summary>均值参考线（暖灰虚线，6px 实 4px 空）；float.NaN 隐藏。</summary>
        public void SetAverage(float value)
        {
            if (float.IsNaN(value))
            {
                _hasAverage = false;
            }
            else
            {
                _averageNorm = Normalize(value);
                _hasAverage = true;
            }
            SetVerticesDirty();
        }

        // 归一化：range<=0 按 1 处理；NaN（含非法 min/max）兜底 0，不抛异常
        private float Normalize(float v)
        {
            float range = _max - _min;
            if (range <= 0f) range = 1f;
            float t = (v - _min) / range;
            if (float.IsNaN(t)) return 0f;
            return Mathf.Clamp01(t);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;

            // 区间带（底层）：相邻点上下界四边形；零高度带（训练局）自然不可见
            if (_bandCount >= 2)
            {
                float step = rect.width / (_bandCount - 1);
                for (int i = 0; i < _bandCount - 1; i++)
                {
                    float x0 = rect.xMin + step * i;
                    float x1 = rect.xMin + step * (i + 1);
                    float yLo0 = ToY(rect, _lowNorm[i]);
                    float yHi0 = ToY(rect, _highNorm[i]);
                    float yLo1 = ToY(rect, _lowNorm[i + 1]);
                    float yHi1 = ToY(rect, _highNorm[i + 1]);
                    AddQuadCorners(vh, x0, yLo0, x0, yHi0, x1, yHi1, x1, yLo1, UiTheme.IntervalBand);
                }
            }

            // 主折线：相邻点间 2px 宽四边形条带（法线偏移求垂直方向）
            if (_count >= 2)
            {
                float step = rect.width / (_count - 1);
                for (int i = 0; i < _count - 1; i++)
                {
                    float x0 = rect.xMin + step * i;
                    float x1 = rect.xMin + step * (i + 1);
                    float y0 = ToY(rect, _norm[i]);
                    float y1 = ToY(rect, _norm[i + 1]);
                    AddLine(vh, new Vector2(x0, y0), new Vector2(x1, y1), LineWidth, UiTheme.Accent);
                }
            }

            // 均值虚线（顶层）：水平 1px 分段，6 实 4 空
            if (_hasAverage)
            {
                float y = ToY(rect, _averageNorm);
                float half = AverageLineWidth * 0.5f;
                for (float x = rect.xMin; x < rect.xMax; x += DashSolid + DashGap)
                {
                    float xEnd = x + DashSolid;
                    if (xEnd > rect.xMax) xEnd = rect.xMax;
                    AddQuad(vh, x, y - half, xEnd, y + half, UiTheme.TextSecondary);
                }
            }
        }

        // 归一化值 → uGUI 本地 Y（顶点 Y 向上：1 贴顶、0 贴底，与 BarChart 自顶向下坐标惯例一致）
        private static float ToY(Rect rect, float norm)
        {
            return rect.yMax - rect.height * (1f - norm);
        }

        private static void AddQuad(VertexHelper vh, float xMin, float yMin, float xMax, float yMax, Color color)
        {
            AddQuadCorners(vh, xMin, yMin, xMin, yMax, xMax, yMax, xMax, yMin, color);
        }

        // 任意四边形：顶点序 左下→左上→右上→右下，与 uGUI 正面绕序一致
        // UIVertex 为 struct：四个局部顶点 + AddVert/AddTriangle 组 quad，全程零堆分配
        private static void AddQuadCorners(VertexHelper vh, float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, Color color)
        {
            int start = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = color;
            v.position = new Vector2(ax, ay); vh.AddVert(v);
            v.position = new Vector2(bx, by); vh.AddVert(v);
            v.position = new Vector2(cx, cy); vh.AddVert(v);
            v.position = new Vector2(dx, dy); vh.AddVert(v);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }

        // 细线 quad：两端点沿垂直方向各外扩半宽（纯数学，同 RadarChart 写法）
        private static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 dir = b - a;
            float len = dir.magnitude;
            if (len <= 0.0001f) return;
            dir /= len;
            Vector2 perp = new Vector2(-dir.y, dir.x) * (width * 0.5f);
            AddQuadCorners(vh,
                a.x - perp.x, a.y - perp.y,
                a.x + perp.x, a.y + perp.y,
                b.x + perp.x, b.y + perp.y,
                b.x - perp.x, b.y - perp.y,
                color);
        }
    }
}