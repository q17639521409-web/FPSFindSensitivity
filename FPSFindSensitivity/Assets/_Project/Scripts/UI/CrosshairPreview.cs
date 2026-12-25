using FPSFind.Pure;
using UnityEngine;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>准心实时预览（设置页）：按 CrosshairSettings 画放大 3 倍的准心样例，所见即所得。</summary>
    public class CrosshairPreview : MaskableGraphic
    {
        private const float Scale = 3f;
        private const int RingSegments = 32;

        // 圆环 cos/sin 静态预计算（构建期一次）：OnPopulateMesh 零三角函数调用零分配
        private static readonly float[] RingCos = new float[RingSegments + 1];
        private static readonly float[] RingSin = new float[RingSegments + 1];

        // 设置字段缓存：SetSettings 写入，OnPopulateMesh 只读
        private string _style = "cross";
        private Color _color = Color.green;
        private int _size = 4;
        private int _gap = 2;
        private bool _outline = true;
        private bool _centerDot;

        static CrosshairPreview()
        {
            for (int i = 0; i <= RingSegments; i++)
            {
                float angle = i * (2f * Mathf.PI / RingSegments);
                RingCos[i] = Mathf.Cos(angle);
                RingSin[i] = Mathf.Sin(angle);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false; // 预览纯展示，不接收射线
        }

        /// <summary>应用设置并重建网格；null 直接 return。仅设置变更时调用（非逐帧）。</summary>
        public void SetSettings(CrosshairSettings s)
        {
            if (s == null) return;
            // 颜色解析失败保持旧色（与 Crosshair.ApplySettings 一致）
            if (ColorUtility.TryParseHtmlString(s.color, out var c))
            {
                _color = c;
            }
            _style = s.style;
            _size = s.size;
            _gap = s.gap;
            _outline = s.outline;
            _centerDot = s.centerDot;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            float cx = rect.center.x;
            float cy = rect.center.y;

            // 绘制比例与 Crosshair.ApplySettings/OnGUI 完全一致再乘 Scale：
            // armLength=(size+2)*3、thickness=2*3、gap=gap*3、dotSize=2*3、ringSize=(size+2)*4*3
            float armLength = (_size + 2) * Scale;
            float thickness = 2f * Scale;
            float gap = _gap * Scale;
            float dotSize = 2f * Scale;

            if (_style == "dot")
            {
                // 点样式：只画中心点（与 Crosshair 一致：d=dotSize*2）
                float d = dotSize * 2f;
                AddQuad(vh, cx - d * 0.5f, cy - d * 0.5f, cx + d * 0.5f, cy + d * 0.5f, _color);
            }
            else if (_style == "circle")
            {
                // 圆环样式：32 段 quad 环带，内外半径比 12/16..14/16（与 Crosshair 圆环贴图一致）
                float ringSize = (_size + 2) * 4f * Scale;
                float inner = ringSize * 0.5f * (12f / 16f);
                float outer = ringSize * 0.5f * (14f / 16f);
                for (int i = 0; i < RingSegments; i++)
                {
                    float c0 = RingCos[i];
                    float s0 = RingSin[i];
                    float c1 = RingCos[i + 1];
                    float s1 = RingSin[i + 1];
                    AddBand(vh,
                        cx + c0 * inner, cy + s0 * inner,
                        cx + c1 * inner, cy + s1 * inner,
                        cx + c1 * outer, cy + s1 * outer,
                        cx + c0 * outer, cy + s0 * outer,
                        _color);
                }
            }
            else
            {
                if (_outline)
                {
                    // 黑色描边底：厚度+2、长度+2 同位（Crosshair 像素公式同乘 Scale），先画底再画彩色臂
                    float ot = thickness + 2f * Scale;
                    float e = 1f * Scale;
                    // 上臂描边
                    AddQuad(vh, cx - ot * 0.5f, cy + gap - e, cx + ot * 0.5f, cy + gap + armLength + e, Color.black);
                    // 下臂描边
                    AddQuad(vh, cx - ot * 0.5f, cy - gap - armLength - e, cx + ot * 0.5f, cy - gap + e, Color.black);
                    // 左臂描边
                    AddQuad(vh, cx - gap - armLength - e, cy - ot * 0.5f, cx - gap + e, cy + ot * 0.5f, Color.black);
                    // 右臂描边
                    AddQuad(vh, cx + gap - e, cy - ot * 0.5f, cx + gap + armLength + e, cy + ot * 0.5f, Color.black);
                }
                // 上臂
                AddQuad(vh, cx - thickness * 0.5f, cy + gap, cx + thickness * 0.5f, cy + gap + armLength, _color);
                // 下臂
                AddQuad(vh, cx - thickness * 0.5f, cy - gap - armLength, cx + thickness * 0.5f, cy - gap, _color);
                // 左臂
                AddQuad(vh, cx - gap - armLength, cy - thickness * 0.5f, cx - gap, cy + thickness * 0.5f, _color);
                // 右臂
                AddQuad(vh, cx + gap, cy - thickness * 0.5f, cx + gap + armLength, cy + thickness * 0.5f, _color);
                // 中心点受 centerDot 控制（cross 样式中心点为 dotSize 见方，与 Crosshair 一致）
                if (_centerDot)
                {
                    AddQuad(vh, cx - dotSize * 0.5f, cy - dotSize * 0.5f, cx + dotSize * 0.5f, cy + dotSize * 0.5f, _color);
                }
            }
        }

        // UIVertex 为 struct：四个局部顶点 + AddVert/AddTriangle 组 quad，全程零堆分配（照抄 BarChart.AddQuad）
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

        // 圆环环带段：任意四顶点 quad，绕序与 AddQuad 同为 uGUI 正面方向，零堆分配
        private static void AddBand(VertexHelper vh, float x0, float y0, float x1, float y1,
            float x2, float y2, float x3, float y3, Color color)
        {
            int start = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = color;
            v.position = new Vector2(x0, y0); vh.AddVert(v);
            v.position = new Vector2(x1, y1); vh.AddVert(v);
            v.position = new Vector2(x2, y2); vh.AddVert(v);
            v.position = new Vector2(x3, y3); vh.AddVert(v);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }
    }
}