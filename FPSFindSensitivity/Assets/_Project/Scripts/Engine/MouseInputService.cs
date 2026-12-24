using UnityEngine;
using UnityEngine.InputSystem;

namespace FPSFind.Engine
{
    /// <summary>Input System 原始鼠标增量采集：无平滑、无累积、无滤波。</summary>
    public class MouseInputService : MonoBehaviour
    {
        /// <summary>返回本帧原始鼠标增量（计数）；无鼠标设备时返回 zero。</summary>
        public Vector2 ReadDelta()
        {
            var mouse = Mouse.current;
            return mouse == null ? Vector2.zero : mouse.delta.ReadValue();
        }

        /// <summary>设置光标锁定（训练时锁，结算/待选时解锁）。</summary>
        public void SetLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void OnEnable()
        {
            SetLocked(true);
        }

        private void OnDisable()
        {
            SetLocked(false);
        }
    }
}