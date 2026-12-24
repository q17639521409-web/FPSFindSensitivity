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

        private void OnEnable()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}