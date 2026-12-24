using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>运行时画面设置：关垂直同步、解帧率上限、MSAA，覆盖默认画质档位（不改 QualitySettings 资产）。</summary>
    public class PerformanceSettings : MonoBehaviour
    {
        [SerializeField] private bool _vSync = false;
        [SerializeField] private int _fpsCap = 0;
        [SerializeField] private int _msaa = 4;

        private void Awake()
        {
            _msaa = ClampMsaa(_msaa);
            ApplyVSync();
            ApplyFpsCap();
            ApplyMsaa();
        }

        /// <summary>开关垂直同步并立即应用。</summary>
        public void SetVSync(bool on)
        {
            _vSync = on;
            ApplyVSync();
        }

        /// <summary>设置帧率上限并立即应用；<=0 视为不限帧。</summary>
        public void SetFpsCap(int fps)
        {
            _fpsCap = fps;
            ApplyFpsCap();
        }

        /// <summary>设置 MSAA 采样数并立即应用；钳制到 {0,2,4,8}。</summary>
        public void SetMsaa(int samples)
        {
            _msaa = ClampMsaa(samples);
            ApplyMsaa();
        }

        private void ApplyVSync()
        {
            QualitySettings.vSyncCount = _vSync ? 1 : 0;
        }

        private void ApplyFpsCap()
        {
            // vSync 开启时 Unity 忽略 targetFrameRate，属预期
            Application.targetFrameRate = _fpsCap <= 0 ? -1 : _fpsCap;
        }

        private void ApplyMsaa()
        {
            QualitySettings.antiAliasing = _msaa;
        }

        private static int ClampMsaa(int samples)
        {
            if (samples <= 0) return 0;
            if (samples <= 2) return 2;
            if (samples <= 4) return 4;
            return 8;
        }
    }
}