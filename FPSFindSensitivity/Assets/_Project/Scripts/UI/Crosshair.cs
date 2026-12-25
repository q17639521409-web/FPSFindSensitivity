using FPSFind.Engine;
using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.UI
{
    /// <summary>准心绘制 + 命中闪白（OnGUI，像素级精确）；统计文字职责已迁 HudBar（M2-01c）。</summary>
    public class Crosshair : MonoBehaviour
    {
        [SerializeField] private Color _color = Color.green;
        [SerializeField] private float _armLength = 6f;
        [SerializeField] private float _thickness = 2f;
        [SerializeField] private float _gap = 3f;
        [SerializeField] private float _dotSize = 2f;
        [SerializeField] private float _hitFlashDuration = 0.12f;

        // 样式状态由 ApplySettings 写入；圆环贴图静态共享，首次用到时生成一次
        private string _style = "cross";
        private bool _outline = true;
        private bool _centerDot;
        private float _ringSize = 24f;
        private static Texture2D _ringTexture;

        private Shooting _shooting;
        private TaskRunner _runner;
        private float _flashTimer;

        private void Start()
        {
            _shooting = FindObjectOfType<Shooting>();
            if (_shooting != null)
            {
                _shooting.HitMarker += OnHitMarker;
            }
            _runner = FindObjectOfType<TaskRunner>();
        }

        private void OnDestroy()
        {
            if (_shooting != null)
            {
                _shooting.HitMarker -= OnHitMarker;
            }
        }

        private void OnHitMarker()
        {
            _flashTimer = _hitFlashDuration;
        }

        /// <summary>应用准星设置：颜色 / 样式 / 臂长间隙 / 描边 / 中心点（设置变更时调用，非热路径）。</summary>
        public void ApplySettings(CrosshairSettings s)
        {
            if (ColorUtility.TryParseHtmlString(s.color, out var c))
            {
                _color = c;
            }
            _armLength = s.size + 2;
            _gap = s.gap;
            _style = s.style;
            _outline = s.outline;
            _centerDot = s.centerDot;
            _ringSize = (s.size + 2) * 4f;
        }

        // 32×32 圆环：像素中心到中心距离 ∈ [12,14] 白色不透明，其余透明；一次性分配后全程复用
        private static void EnsureRingTexture()
        {
            if (_ringTexture != null) return;
            _ringTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            var pixels = new Color[32 * 32];
            for (int py = 0; py < 32; py++)
            {
                for (int px = 0; px < 32; px++)
                {
                    float dx = px + 0.5f - 16f;
                    float dy = py + 0.5f - 16f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    pixels[py * 32 + px] = dist >= 12f && dist <= 14f ? Color.white : Color.clear;
                }
            }
            _ringTexture.SetPixels(pixels);
            _ringTexture.Apply();
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer = Mathf.Max(0f, _flashTimer - Time.deltaTime);
            }
        }

        private void OnGUI()
        {
            // 结算页接管画面：隐藏准心
            if (_runner != null && _runner.State == TaskState.Finished) return;

            if (Event.current.type != EventType.Repaint) return;

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            var drawColor = _flashTimer > 0f ? Color.white : _color;
            GUI.color = drawColor;

            if (_style == "dot")
            {
                // 点样式：只画中心点
                float d = _dotSize * 2f;
                GUI.DrawTexture(new Rect(cx - d * 0.5f, cy - d * 0.5f, d, d), Texture2D.whiteTexture);
            }
            else if (_style == "circle")
            {
                // 圆环样式：贴图居中，不画四臂
                EnsureRingTexture();
                GUI.DrawTexture(new Rect(cx - _ringSize * 0.5f, cy - _ringSize * 0.5f, _ringSize, _ringSize), _ringTexture);
            }
            else
            {
                if (_outline)
                {
                    // 黑色描边底：厚度+2、长度+2 的同位 Rect，先画底再画彩色臂
                    float ot = _thickness + 2f;
                    float ol = _armLength + 2f;
                    GUI.color = Color.black;
                    GUI.DrawTexture(new Rect(cx - ot * 0.5f, cy - _gap - _armLength - 1f, ot, ol), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(cx - ot * 0.5f, cy + _gap - 1f, ot, ol), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(cx - _gap - _armLength - 1f, cy - ot * 0.5f, ol, ot), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(cx + _gap - 1f, cy - ot * 0.5f, ol, ot), Texture2D.whiteTexture);
                    GUI.color = drawColor;
                }
                // 上臂
                GUI.DrawTexture(
                    new Rect(cx - _thickness * 0.5f, cy - _gap - _armLength, _thickness, _armLength),
                    Texture2D.whiteTexture);
                // 下臂
                GUI.DrawTexture(
                    new Rect(cx - _thickness * 0.5f, cy + _gap, _thickness, _armLength),
                    Texture2D.whiteTexture);
                // 左臂
                GUI.DrawTexture(
                    new Rect(cx - _gap - _armLength, cy - _thickness * 0.5f, _armLength, _thickness),
                    Texture2D.whiteTexture);
                // 右臂
                GUI.DrawTexture(
                    new Rect(cx + _gap, cy - _thickness * 0.5f, _armLength, _thickness),
                    Texture2D.whiteTexture);
                // 中心点受 centerDot 控制
                if (_centerDot)
                {
                    GUI.DrawTexture(
                        new Rect(cx - _dotSize * 0.5f, cy - _dotSize * 0.5f, _dotSize, _dotSize),
                        Texture2D.whiteTexture);
                }
            }

            GUI.color = Color.white;
        }
    }
}