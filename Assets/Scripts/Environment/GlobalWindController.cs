using UnityEngine;

namespace Eldren.Environment
{
    /// <summary>
    /// Updates global HLSL wind uniforms (_GlobalWindDirection, _GlobalWindSpeed, _GlobalWindStrength)
    /// used by ToonFoliageTree and ToonStylizedGrass, with smooth regional weather transitions.
    /// </summary>
    [ExecuteAlways]
    public class GlobalWindController : MonoBehaviour
    {
        public static GlobalWindController Instance { get; private set; }

        public enum WindClimatePreset
        {
            Custom,
            ValebrumaCalm,
            FlorestaMedium,
            RuinasKaelTharGusts
        }

        [Header("Wind Settings")]
        [SerializeField] private Vector2 windDirection = new Vector2(1f, 0.35f);
        [Range(0f, 5f)] [SerializeField] private float windSpeed = 1.0f;
        [Range(0f, 3f)] [SerializeField] private float windStrength = 0.7f;

        [Header("Optional Gust Variation")]
        [SerializeField] private bool enableGusts = false;
        [Range(0f, 1.5f)] [SerializeField] private float gustAmplitude = 0.25f;
        [Range(0.05f, 2f)] [SerializeField] private float gustFrequency = 0.35f;

        private Vector2 _fromDir;
        private Vector2 _targetDir;
        private float _fromSpeed;
        private float _targetSpeed;
        private float _fromStrength;
        private float _targetStrength;
        private float _transitionTimer;
        private float _transitionDuration;
        private bool _isTransitioning;

        private static readonly int GlobalWindDirectionId = Shader.PropertyToID("_GlobalWindDirection");
        private static readonly int GlobalWindSpeedId = Shader.PropertyToID("_GlobalWindSpeed");
        private static readonly int GlobalWindStrengthId = Shader.PropertyToID("_GlobalWindStrength");

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                if (Instance != null && Instance != this)
                {
                    Destroy(gameObject);
                    return;
                }
                Instance = this;
            }

            PushGlobals(windDirection, windSpeed, windStrength);
        }

        private void OnDisable()
        {
            if (Instance == this)
                Instance = null;
        }

        private void OnValidate()
        {
            PushGlobals(windDirection, windSpeed, windStrength);
        }

        private void Update()
        {
            if (Application.isPlaying && _isTransitioning)
            {
                _transitionTimer += Time.deltaTime;
                float rawT = _transitionDuration > 0.001f
                    ? Mathf.Clamp01(_transitionTimer / _transitionDuration)
                    : 1f;
                float t = rawT * rawT * (3f - 2f * rawT);

                windDirection = Vector2.Lerp(_fromDir, _targetDir, t);
                windSpeed = Mathf.Lerp(_fromSpeed, _targetSpeed, t);
                windStrength = Mathf.Lerp(_fromStrength, _targetStrength, t);

                if (rawT >= 1f)
                    _isTransitioning = false;
            }

            float effectiveStrength = windStrength;
            if (enableGusts && Application.isPlaying)
            {
                float gust = Mathf.Sin(Time.time * gustFrequency * Mathf.PI * 2f) * 0.5f + 0.5f;
                effectiveStrength += gust * gustAmplitude;
            }

            PushGlobals(windDirection, windSpeed, effectiveStrength);
        }

        public void SetWind(Vector2 direction, float speed, float strength, float transitionDuration = 2.0f)
        {
            Vector2 normalized = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;

            if (!Application.isPlaying || transitionDuration <= 0.001f)
            {
                windDirection = normalized;
                windSpeed = speed;
                windStrength = strength;
                _isTransitioning = false;
                PushGlobals(windDirection, windSpeed, windStrength);
                return;
            }

            _fromDir = windDirection.sqrMagnitude > 0.0001f ? windDirection.normalized : Vector2.right;
            _targetDir = normalized;
            _fromSpeed = windSpeed;
            _targetSpeed = speed;
            _fromStrength = windStrength;
            _targetStrength = strength;
            _transitionDuration = transitionDuration;
            _transitionTimer = 0f;
            _isTransitioning = true;
        }

        public void ApplyClimatePreset(WindClimatePreset preset, float transitionDuration = 2.5f)
        {
            switch (preset)
            {
                case WindClimatePreset.ValebrumaCalm:
                    enableGusts = false;
                    SetWind(new Vector2(1f, 0.25f), 0.85f, 0.55f, transitionDuration);
                    break;

                case WindClimatePreset.FlorestaMedium:
                    enableGusts = true;
                    gustAmplitude = 0.20f;
                    gustFrequency = 0.30f;
                    SetWind(new Vector2(0.8f, 0.6f), 1.15f, 0.95f, transitionDuration);
                    break;

                case WindClimatePreset.RuinasKaelTharGusts:
                    enableGusts = true;
                    gustAmplitude = 0.65f;
                    gustFrequency = 0.55f;
                    SetWind(new Vector2(-0.7f, 0.7f), 1.75f, 1.65f, transitionDuration);
                    break;
            }
        }

        private static void PushGlobals(Vector2 direction, float speed, float strength)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            Shader.SetGlobalVector(GlobalWindDirectionId, new Vector4(dir.x, 0f, dir.y, 0f));
            Shader.SetGlobalFloat(GlobalWindSpeedId, Mathf.Max(0f, speed));
            Shader.SetGlobalFloat(GlobalWindStrengthId, Mathf.Max(0f, strength));
        }
    }
}
