using FPSFind.Engine;
using UnityEngine;

namespace FPSFind.UI
{
    /// <summary>M1 临时 OnGUI 准心 + 命中闪白 + 左上角命中/FPS 统计；M1-05 将替换为 uGUI。</summary>
    public class Crosshair : MonoBehaviour
    {
        private const float FpsWindowSeconds = 0.25f;
        [SerializeField] private Color _color = Color.green;
        [SerializeField] private float _armLength = 6f;
        [SerializeField] private float _thickness = 2f;
        [SerializeField] private float _gap = 3f;
        [SerializeField] private float _dotSize = 2f;
        [SerializeField] private float _hitFlashDuration = 0.12f;

        private Shooting _shooting;
        private float _flashTimer;
        // 缓存上次计数，仅计数变化或 FPS 窗口到期时重建统计字符串，避免每帧拼接分配
        private int _lastHits = -1;
        private int _lastShots = -1;
        private string _statsText = string.Empty;
        private int _frameCount;
        private float _fpsTimer;
        private int _fps;
        private bool _fpsWindowExpired;

        private void Start()
        {
            _shooting = FindObjectOfType<Shooting>();
            if (_shooting != null)
            {
                _shooting.HitMarker += OnHitMarker;
            }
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

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer = Mathf.Max(0f, _flashTimer - Time.deltaTime);
            }

            _frameCount++;
            _fpsTimer += Time.deltaTime;
            if (_fpsTimer >= FpsWindowSeconds)
            {
                _fps = Mathf.RoundToInt(_frameCount / _fpsTimer);
                _frameCount = 0;
                _fpsTimer = 0f;
                _fpsWindowExpired = true;
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            if (_shooting != null &&
                (_shooting.Hits != _lastHits || _shooting.Shots != _lastShots || _fpsWindowExpired))
            {
                _lastHits = _shooting.Hits;
                _lastShots = _shooting.Shots;
                _fpsWindowExpired = false;
                _statsText = $"命中 {_lastHits}/{_lastShots} | FPS {_fps}";
            }

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.color = _flashTimer > 0f ? Color.white : _color;

            // 中心点
            GUI.DrawTexture(
                new Rect(cx - _dotSize * 0.5f, cy - _dotSize * 0.5f, _dotSize, _dotSize),
                Texture2D.whiteTexture);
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

            GUI.color = Color.white;
            GUI.Label(new Rect(10, 10, 300, 24), _statsText);
        }
    }
}