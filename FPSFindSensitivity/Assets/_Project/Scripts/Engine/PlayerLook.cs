using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>第一人称视角旋转：cm/360 灵敏度生效，yaw 不限位、pitch 钳制。</summary>
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] private float _dpi = 800f;
        [SerializeField] private float _cmPer360 = 51.95f;
        [SerializeField] private float _verticalFov = 90f;
        [SerializeField] private float _pitchLimit = 89f;

        private MouseInputService _input;
        // 缓存换算结果，避免 Update 每帧重复计算
        private float _degreesPerCount;
        private float _yaw;
        private float _pitch;

        /// <summary>更新 DPI 与 cm/360 并缓存 deg/count。</summary>
        public void SetSensitivity(double dpi, double cmPer360)
        {
            _degreesPerCount = (float)SensitivityMath.DegreesPerCount(dpi, cmPer360);
            _dpi = (float)dpi;
            _cmPer360 = (float)cmPer360;
        }

        private void Start()
        {
            _input = GetComponent<MouseInputService>();
            SetSensitivity(_dpi, _cmPer360);
        }

        private void OnValidate()
        {
            // 编辑器调参即时可见
            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.fieldOfView = _verticalFov;
            }
        }

        private void Update()
        {
            if (_input == null) return;

            Vector2 delta = _input.ReadDelta();
            _yaw += delta.x * _degreesPerCount;
            _pitch -= delta.y * _degreesPerCount;
            _pitch = Mathf.Clamp(_pitch, -_pitchLimit, _pitchLimit);
            transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }
    }
}