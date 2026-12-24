using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>靶子命中反馈：闪白后约 0.15s 衰减回底色（复用 MaterialPropertyBlock，不实例化材质）。</summary>
    public class Target : MonoBehaviour
    {
        [SerializeField] private Color _baseColor = new Color(1f, 0.267f, 0.267f, 1f); // #FF4444

        /// <summary>本次出现时刻（Time.time），由 Spawner 设置，用于到位时间统计。</summary>
        public float SpawnedAt { get; set; }

        /// <summary>被命中时触发，供 TaskRunner 计数并同帧重生。</summary>
        public event System.Action<Target> HitReceived;

        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private float _flash;

        /// <summary>命中时调用：置满闪白，随后按帧衰减。</summary>
        public void Hit()
        {
            _flash = 1f;
            HitReceived?.Invoke(this);
        }

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
            _block.SetColor(ColorId, _baseColor);
            _renderer.SetPropertyBlock(_block);
        }

        private void Update()
        {
            if (_flash <= 0f) return;

            _flash = Mathf.Max(0f, _flash - Time.deltaTime / 0.15f);
            _block.SetColor(ColorId, Color.Lerp(_baseColor, Color.white, _flash));
            _renderer.SetPropertyBlock(_block);
        }
    }
}