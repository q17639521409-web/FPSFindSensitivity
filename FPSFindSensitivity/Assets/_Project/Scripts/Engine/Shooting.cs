using UnityEngine;
using UnityEngine.InputSystem;

namespace FPSFind.Engine
{
    /// <summary>左键从屏幕中心（准心位置）发射线判定靶子命中，统计射击/命中并广播命中事件。</summary>
    public class Shooting : MonoBehaviour
    {
        /// <summary>总射击次数。</summary>
        public int Shots { get; private set; }

        /// <summary>命中靶子次数。</summary>
        public int Hits { get; private set; }

        /// <summary>命中靶子时触发，供准心闪白。</summary>
        public event System.Action HitMarker;

        private Camera _cam;
        private bool _enabled = true;

        /// <summary>射击开关：任务结束后由 TaskRunner 冻结射击。</summary>
        public void SetEnabled(bool on)
        {
            _enabled = on;
        }

        /// <summary>清零射击/命中统计，供新一局开始时调用。</summary>
        public void ResetStats()
        {
            Shots = 0;
            Hits = 0;
        }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        private void Update()
        {
            if (!_enabled) return;

            var mouse = Mouse.current;
            if (mouse == null) return;
            if (!mouse.leftButton.wasPressedThisFrame) return;

            Shots++;
            Ray ray = _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 200f) &&
                hit.collider.TryGetComponent<Target>(out var target))
            {
                Hits++;
                target.Hit();
                HitMarker?.Invoke();
            }
        }
    }
}