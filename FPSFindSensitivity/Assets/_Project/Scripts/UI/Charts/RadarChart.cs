using UnityEngine;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>六维雷达图：网格环 + 辐条 + 半透明琥珀数据多边形 + 琥珀描边。</summary>
    public class RadarChart : MaskableGraphic
    {
        private const int AxisCount = 6;
        private const float LineWidth = 1.5f;

        // 预分配缓冲：六轴值与数据多边形顶点，OnPopulateMesh 只读，零堆分配
        private readonly float[] _values = new float[AxisCount];
        private readonly Vector2[] _points = new Vector2[AxisCount];

        /// <summary>设置六轴归一化值（0..1）；null/长度不足按 0；仅此处 SetVerticesDirty。</summary>
        public void SetData(float[] values)
        {
            for (int i = 0; i < AxisCount; i++)
            {
                float v = values != null && i < values.Length ? values[i] : 0f;
                _values[i] = Mathf.Clamp01(v);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
            if (radius <= 0f) return;

            // 轴 i 角度 = (90 − 60×i)°，自顶部顺时针；先算单位方向再复用
            for (int i = 0; i < AxisCount; i++)
            {
                float rad = (90f - 60f * i) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                _points[i] = center + dir * (radius * _values[i]);

                // 辐条：中心 → 外环顶点
                AddLine(vh, center, center + dir * radius, LineWidth, UiTheme.Border);
            }

            // 网格：0.33 / 0.66 / 1.0 三层六边形环
            for (int ring = 0; ring < 3; ring++)
            {
                float scale = ring == 0 ? 0.33f : (ring == 1 ? 0.66f : 1f);
                for (int i = 0; i < AxisCount; i++)
                {
                    float a0 = (90f - 60f * i) * Mathf.Deg2Rad;
                    float a1 = (90f - 60f * ((i + 1) % AxisCount)) * Mathf.Deg2Rad;
                    Vector2 p0 = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * (radius * scale);
                    Vector2 p1 = center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * (radius * scale);
                    AddLine(vh, p0, p1, LineWidth, UiTheme.Border);
                }
            }

            // 数据：6 三角形扇（半透明琥珀）+ 边缘描边（琥珀）
            for (int i = 0; i < AxisCount; i++)
            {
                Vector2 p0 = _points[i];
                Vector2 p1 = _points[(i + 1) % AxisCount];
                AddTriangle(vh, center, p0, p1, UiTheme.IntervalBand);
                AddLine(vh, p0, p1, LineWidth, UiTheme.Accent);
            }
        }

        // 细线 quad：两端点沿垂直方向各外扩半宽；顶点序与 uGUI 正面绕序一致
        private static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 dir = b - a;
            float len = dir.magnitude;
            if (len <= 0.0001f) return;
            dir /= len;
            Vector2 perp = new Vector2(-dir.y, dir.x) * (width * 0.5f);

            int start = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = color;
            v.position = a - perp; vh.AddVert(v);
            v.position = a + perp; vh.AddVert(v);
            v.position = b + perp; vh.AddVert(v);
            v.position = b - perp; vh.AddVert(v);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }

        // 数据扇三角形：中心→p0→p1 为顺时针（轴序自顶顺时针），与 uGUI 正面绕序一致
        private static void AddTriangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int start = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = color;
            v.position = a; vh.AddVert(v);
            v.position = b; vh.AddVert(v);
            v.position = c; vh.AddVert(v);
            vh.AddTriangle(start, start + 1, start + 2);
        }
    }
}