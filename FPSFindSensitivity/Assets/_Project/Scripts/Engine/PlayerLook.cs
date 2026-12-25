using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>第一人称视角旋转：cm/360 灵敏度生效，yaw 不限位、pitch 钳制。</summary>
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] private float _dpi = 800f;
        [SerializeField] private float _cmPer360 = 51.95f;
        [SerializeField] private float _horizontalFov = 106f;
        [SerializeField] private float _pitchLimit = 89f;

        private MouseInputService _input;
        private Camera _cam;
        // 缓存换算结果，避免 Update 每帧重复计算
        private float _degreesPerCount;
        private float _yaw;
        private float _pitch;
        // 仅在宽高比或水平 FOV 变化时重算垂直 FOV
        private float _lastAspect = -1f;
        private float _lastHFov = -1f;

        /// <summary>更新 DPI 与 cm/360 并缓存 deg/count。</summary>
        public void SetSensitivity(double dpi, double cmPer360)
        {
            _degreesPerCount = (float)SensitivityMath.DegreesPerCount(dpi, cmPer360);
            _dpi = (float)dpi;
            _cmPer360 = (float)cmPer360;
        }

        /// <summary>设置水平 FOV（钳制到 [10,170]），垂直 FOV 由宽高比换算。</summary>
        public void SetHorizontalFov(float hFov)
        {
            _horizontalFov = Mathf.Clamp(hFov, 10f, 170f);
        }

        /// <summary>视角回正（每轮开局调用）：yaw/pitch 清零并立即应用，面向初始正前方。</summary>
        public void ResetView()
        {
            _yaw = 0f;
            _pitch = 0f;
            transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        }

        private void Start()
        {
            _input = GetComponent<MouseInputService>();
            _cam = GetComponent<Camera>();
            SetSensitivity(_dpi, _cmPer360);
        }

        private void OnValidate()
        {
            // 编辑器调参即时可见
            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.fieldOfView = (float)FovMath.HorizontalToVerticalFov(_horizontalFov, cam.aspect);
            }
        }

        private void Update()
        {
            // 光标解锁（待选/结算）时不转视角
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (_input == null) return;

            Vector2 delta = _input.ReadDelta();
            _yaw += delta.x * _degreesPerCount;
            _pitch -= delta.y * _degreesPerCount;
            _pitch = Mathf.Clamp(_pitch, -_pitchLimit, _pitchLimit);
            transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);

            if (_cam != null && (_cam.aspect != _lastAspect || _horizontalFov != _lastHFov))
            {
                _cam.fieldOfView = (float)FovMath.HorizontalToVerticalFov(_horizontalFov, _cam.aspect);
                _lastAspect = _cam.aspect;
                _lastHFov = _horizontalFov;
            }
        }
    }
}