using UnityEngine;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>水平条形图（分项得分）：轨道 + 琥珀填充，数据变化才重建网格。</summary>
    public class BarChart : MaskableGraphic
    {
        private const int Capacity = 8;
        private const float RowPadding = 3f;

        // 预分配缓冲：SetData 拷贝归一化占比，OnPopulateMesh 只读，零堆分配
        private readonly float[] _fractions = new float[Capacity];
        private int _count;

        /// <summary>设置归一化占比（0..1）；null/越界守卫；仅此处 SetVerticesDirty。</summary>
        public void SetData(float[] fractions, int count)
        {
            int n = count < 0 ? 0 : (count > Capacity ? Capacity : count);
            for (int i = 0; i < n; i++)
            {
                float f = fractions != null && i < fractions.Length ? fractions[i] : 0f;
                _fractions[i] = Mathf.Clamp01(f);
            }
            _count = n;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_count <= 0) return;

            Rect rect = rectTransform.rect;
            float rowHeight = rect.height / _count;
            for (int i = 0; i < _count; i++)
            {
                // 每行上下各留 3px；行高不足时跳过该行
                float yMax = rect.yMax - i * rowHeight - RowPadding;
                float yMin = rect.yMax - (i + 1) * rowHeight + RowPadding;
                if (yMin >= yMax) continue;

                // 轨道（全宽）+ 琥珀填充（宽×占比）
                AddQuad(vh, rect.xMin, yMin, rect.xMax, yMax, UiTheme.PanelPressed);
                float width = rect.width * _fractions[i];
                if (width > 0f)
                {
                    AddQuad(vh, rect.xMin, yMin, rect.xMin + width, yMax, UiTheme.Accent);
                }
            }
        }

        // UIVertex 为 struct：四个局部顶点 + AddVert/AddTriangle 组 quad，全程零堆分配
        // （本版 VertexHelper 无 AddQuad 便捷重载，用基础 API 等价实现）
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
    }
}