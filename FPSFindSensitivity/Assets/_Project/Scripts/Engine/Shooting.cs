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

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        private void Update()
        {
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