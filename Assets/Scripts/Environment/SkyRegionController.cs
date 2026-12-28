using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Eldren.Environment
{
    /// <summary>
    /// Smoothly blends skybox shader properties, directional light, fog, and trilight ambient
    /// lighting when the player enters or exits regional SkyRegionTriggers.
    /// </summary>
    [ExecuteAlways]
    public class SkyRegionController : MonoBehaviour
    {
        public static SkyRegionController Instance { get; private set; }

        [Header("References")]
        [Tooltip("Material using Eldren/Environment/StylizedSkybox. Defaults to RenderSettings.skybox if null.")]
        [SerializeField] private Material skyboxMaterial;

        [Tooltip("Main Directional Light (Sun/Moon). Defaults to RenderSettings.sun if null.")]
        [SerializeField] private Light directionalLight;

        [Header("Presets")]
        [Tooltip("Fallback preset used when the player is outside all region triggers.")]
        [SerializeField] private SkyPreset defaultPreset;

        [SerializeField] private float defaultTransitionDuration = 2.5f;

        private readonly List<SkyRegionTrigger> _activeTriggers = new List<SkyRegionTrigger>();
        private SkyPreset _currentTarget;
        private RuntimeSkyState _fromState;
        private RuntimeSkyState _currentState;
        private RuntimeSkyState _toState;
        private float _transitionTimer;
        private float _transitionDuration;
        private bool _isTransitioning;
        private bool _hasInitialized;
        private static Vector2 _sceneFog;

        // Cached shader property IDs
        private static readonly int ZenithColorId = Shader.PropertyToID("_ZenithColor");
        private static readonly int MidColorId = Shader.PropertyToID("_MidColor");
        private static readonly int HorizonColorId = Shader.PropertyToID("_HorizonColor");
        private static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
        private static readonly int HorizonHeightId = Shader.PropertyToID("_HorizonHeight");
        private static readonly int HorizonSmoothnessId = Shader.PropertyToID("_HorizonSmoothness");
        private static readonly int ZenithSmoothnessId = Shader.PropertyToID("_ZenithSmoothness");

        private static readonly int HorizonGlowColorId = Shader.PropertyToID("_HorizonGlowColor");
        private static readonly int HorizonGlowIntensityId = Shader.PropertyToID("_HorizonGlowIntensity");
        private static readonly int HorizonGlowPowerId = Shader.PropertyToID("_HorizonGlowPower");

        private static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        private static readonly int SunIntensityId = Shader.PropertyToID("_SunIntensity");
        private static readonly int SunHaloColorId = Shader.PropertyToID("_SunHaloColor");
        private static readonly int SunHaloIntensityId = Shader.PropertyToID("_SunHaloIntensity");

        private static readonly int CloudLitColorId = Shader.PropertyToID("_CloudLitColor");
        private static readonly int CloudShadowColorId = Shader.PropertyToID("_CloudShadowColor");
        private static readonly int CloudCoverageId = Shader.PropertyToID("_CloudCoverage");
        private static readonly int CloudScaleId = Shader.PropertyToID("_CloudScale");
        private static readonly int CloudSpeedId = Shader.PropertyToID("_CloudSpeed");

        private static readonly int StarsColorId = Shader.PropertyToID("_StarsColor");
        private static readonly int StarsIntensityId = Shader.PropertyToID("_StarsIntensity");

        private static readonly int GlobalToonShadowTintId = Shader.PropertyToID("_GlobalToonShadowTint");
        private static readonly int GlobalToonShadowInfluenceId = Shader.PropertyToID("_GlobalToonShadowInfluence");

        private void OnEnable()
        {
            _sceneFog = new Vector2(RenderSettings.fogStartDistance, RenderSettings.fogEndDistance);
            if (Application.isPlaying)
            {
                if (Instance != null && Instance != this)
                {
                    Destroy(gameObject);
                    return;
                }
                Instance = this;
            }

            ResolveReferences();

            if (defaultPreset != null)
            {
                ApplyPresetImmediate(defaultPreset);
            }
        }

        private void OnDisable()
        {
            if (Instance == this)
                Instance = null;
        }

        private void OnValidate()
        {
            ResolveReferences();
            if (!Application.isPlaying && defaultPreset != null)
            {
                ApplyPresetImmediate(defaultPreset);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || !_isTransitioning)
                return;

            _transitionTimer += Time.deltaTime;
            float rawT = _transitionDuration > 0.001f
                ? Mathf.Clamp01(_transitionTimer / _transitionDuration)
                : 1f;

            // Smoothstep curve for natural visual transitions
            float t = rawT * rawT * (3f - 2f * rawT);

            _currentState = RuntimeSkyState.Lerp(_fromState, _toState, t);
            ApplyState(_currentState);

            if (rawT >= 1f)
            {
                _isTransitioning = false;
            }
        }

        public void EnterRegion(SkyRegionTrigger trigger)
        {
            if (trigger == null || trigger.Preset == null)
                return;

            if (!_activeTriggers.Contains(trigger))
                _activeTriggers.Add(trigger);

            EvaluateActiveRegion(trigger.TransitionDuration);
        }

        public void ExitRegion(SkyRegionTrigger trigger)
        {
            if (trigger == null)
                return;

            _activeTriggers.Remove(trigger);
            EvaluateActiveRegion(trigger.TransitionDuration);
        }

        public void TransitionToPreset(SkyPreset preset, float duration = -1f)
        {
            if (preset == null)
                return;

            ResolveReferences();
            if (duration < 0f)
                duration = defaultTransitionDuration;

            if (!_hasInitialized || duration <= 0.001f || !Application.isPlaying)
            {
                ApplyPresetImmediate(preset);
                return;
            }

            if (_currentTarget == preset && !_isTransitioning)
                return;

            _currentTarget = preset;
            _fromState = _currentState;
            _toState = RuntimeSkyState.FromPreset(preset, directionalLight);
            _transitionDuration = duration;
            _transitionTimer = 0f;
            _isTransitioning = true;
        }

        public void ApplyPresetImmediate(SkyPreset preset)
        {
            if (preset == null)
                return;

            ResolveReferences();
            _currentTarget = preset;
            _currentState = RuntimeSkyState.FromPreset(preset, directionalLight);
            _fromState = _currentState;
            _toState = _currentState;
            _isTransitioning = false;
            _hasInitialized = true;

            ApplyState(_currentState);
        }

        private void EvaluateActiveRegion(float suggestedDuration)
        {
            SkyRegionTrigger best = null;
            for (int i = _activeTriggers.Count - 1; i >= 0; i--)
            {
                var candidate = _activeTriggers[i];
                if (candidate == null || candidate.Preset == null)
                {
                    _activeTriggers.RemoveAt(i);
                    continue;
                }

                if (best == null || candidate.Priority > best.Priority)
                {
                    best = candidate;
                }
            }

            if (best != null)
            {
                float duration = best.TransitionDuration > 0f ? best.TransitionDuration : defaultTransitionDuration;
                TransitionToPreset(best.Preset, duration);
            }
            else if (defaultPreset != null)
            {
                float duration = suggestedDuration > 0f ? suggestedDuration : defaultTransitionDuration;
                TransitionToPreset(defaultPreset, duration);
            }
        }

        private void ResolveReferences()
        {
            if (skyboxMaterial == null)
                skyboxMaterial = RenderSettings.skybox;

            if (directionalLight == null)
                directionalLight = RenderSettings.sun;
        }

        private void ApplyState(in RuntimeSkyState state)
        {
            if (skyboxMaterial != null)
            {
                skyboxMaterial.SetColor(ZenithColorId, state.zenithColor);
                skyboxMaterial.SetColor(MidColorId, state.midColor);
                skyboxMaterial.SetColor(HorizonColorId, state.horizonColor);
                skyboxMaterial.SetColor(GroundColorId, state.groundColor);
                skyboxMaterial.SetFloat(HorizonHeightId, state.horizonHeight);
                skyboxMaterial.SetFloat(HorizonSmoothnessId, state.horizonSmoothness);
                skyboxMaterial.SetFloat(ZenithSmoothnessId, state.zenithSmoothness);

                skyboxMaterial.SetColor(HorizonGlowColorId, state.horizonGlowColor);
                skyboxMaterial.SetFloat(HorizonGlowIntensityId, state.horizonGlowIntensity);
                skyboxMaterial.SetFloat(HorizonGlowPowerId, state.horizonGlowPower);

                skyboxMaterial.SetColor(SunColorId, state.sunColor);
                skyboxMaterial.SetFloat(SunIntensityId, state.sunIntensity);
                skyboxMaterial.SetColor(SunHaloColorId, state.sunHaloColor);
                skyboxMaterial.SetFloat(SunHaloIntensityId, state.sunHaloIntensity);

                skyboxMaterial.SetColor(CloudLitColorId, state.cloudLitColor);
                skyboxMaterial.SetColor(CloudShadowColorId, state.cloudShadowColor);
                skyboxMaterial.SetFloat(CloudCoverageId, state.cloudCoverage);
                skyboxMaterial.SetFloat(CloudScaleId, state.cloudScale);
                skyboxMaterial.SetVector(CloudSpeedId, new Vector4(state.cloudSpeed.x, state.cloudSpeed.y, 0f, 0f));

                skyboxMaterial.SetColor(StarsColorId, state.starsColor);
                skyboxMaterial.SetFloat(StarsIntensityId, state.starsIntensity);
            }

            if (directionalLight != null)
            {
                directionalLight.color = state.directionalLightColor;
                directionalLight.intensity = state.directionalLightIntensity;
                if (state.overrideLightRotation)
                {
                    directionalLight.transform.rotation = state.lightRotation;
                }
            }

            RenderSettings.fogColor = state.fogColor;
            if (Application.isPlaying) // no editor a névoa da cena não pode ser regravada
            {
                RenderSettings.fogStartDistance = state.fogStart;
                RenderSettings.fogEndDistance = state.fogEnd;
            }
            if (state.overrideFogDensity)
            {
                RenderSettings.fogDensity = state.fogDensity;
            }

            if (state.overrideAmbientLight)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = state.ambientSkyColor;
                RenderSettings.ambientEquatorColor = state.ambientEquatorColor;
                RenderSettings.ambientGroundColor = state.ambientGroundColor;
            }

            Shader.SetGlobalColor(GlobalToonShadowTintId, state.toonShadowTint);
            Shader.SetGlobalFloat(GlobalToonShadowInfluenceId, state.toonShadowInfluence);
        }

        private struct RuntimeSkyState
        {
            public Color zenithColor;
            public Color midColor;
            public Color horizonColor;
            public Color groundColor;
            public float horizonHeight;
            public float horizonSmoothness;
            public float zenithSmoothness;

            public Color horizonGlowColor;
            public float horizonGlowIntensity;
            public float horizonGlowPower;

            public Color sunColor;
            public float sunIntensity;
            public Color sunHaloColor;
            public float sunHaloIntensity;

            public Color cloudLitColor;
            public Color cloudShadowColor;
            public float cloudCoverage;
            public float cloudScale;
            public Vector2 cloudSpeed;

            public Color starsColor;
            public float starsIntensity;

            public Color directionalLightColor;
            public float directionalLightIntensity;
            public bool overrideLightRotation;
            public Quaternion lightRotation;

            public Color fogColor;
            public bool overrideFogDensity;
            public float fogDensity;
            public float fogStart, fogEnd;

            public bool overrideAmbientLight;
            public Color ambientSkyColor;
            public Color ambientEquatorColor;
            public Color ambientGroundColor;

            public Color toonShadowTint;
            public float toonShadowInfluence;

            public static RuntimeSkyState FromPreset(SkyPreset p, Light currentLight)
            {
                return new RuntimeSkyState
                {
                    zenithColor = p.zenithColor,
                    midColor = p.midColor,
                    horizonColor = p.horizonColor,
                    groundColor = p.groundColor,
                    horizonHeight = p.horizonHeight,
                    horizonSmoothness = p.horizonSmoothness,
                    zenithSmoothness = p.zenithSmoothness,
                    horizonGlowColor = p.horizonGlowColor,
                    horizonGlowIntensity = p.horizonGlowIntensity,
                    horizonGlowPower = p.horizonGlowPower,
                    sunColor = p.sunColor,
                    sunIntensity = p.sunIntensity,
                    sunHaloColor = p.sunHaloColor,
                    sunHaloIntensity = p.sunHaloIntensity,
                    cloudLitColor = p.cloudLitColor,
                    cloudShadowColor = p.cloudShadowColor,
                    cloudCoverage = p.cloudCoverage,
                    cloudScale = p.cloudScale,
                    cloudSpeed = p.cloudSpeed,
                    starsColor = p.starsColor,
                    starsIntensity = p.starsIntensity,
                    directionalLightColor = p.directionalLightColor,
                    directionalLightIntensity = p.directionalLightIntensity,
                    overrideLightRotation = p.overrideLightRotation,
                    lightRotation = p.overrideLightRotation
                        ? Quaternion.Euler(p.directionalLightEuler)
                        : (currentLight != null ? currentLight.transform.rotation : Quaternion.identity),
                    fogColor = p.fogColor,
                    overrideFogDensity = p.overrideFogDensity,
                    fogDensity = p.fogDensity,
                    fogStart = p.fogEnd > 0f ? p.fogEnd * 0.1f : _sceneFog.x,
                    fogEnd = p.fogEnd > 0f ? p.fogEnd : _sceneFog.y,
                    overrideAmbientLight = p.overrideAmbientLight,
                    ambientSkyColor = p.ambientSkyColor,
                    ambientEquatorColor = p.ambientEquatorColor,
                    ambientGroundColor = p.ambientGroundColor,
                    toonShadowTint = p.toonShadowTint,
                    toonShadowInfluence = p.toonShadowInfluence
                };
            }

            public static RuntimeSkyState Lerp(in RuntimeSkyState a, in RuntimeSkyState b, float t)
            {
                return new RuntimeSkyState
                {
                    zenithColor = Color.Lerp(a.zenithColor, b.zenithColor, t),
                    midColor = Color.Lerp(a.midColor, b.midColor, t),
                    horizonColor = Color.Lerp(a.horizonColor, b.horizonColor, t),
                    groundColor = Color.Lerp(a.groundColor, b.groundColor, t),
                    horizonHeight = Mathf.Lerp(a.horizonHeight, b.horizonHeight, t),
                    horizonSmoothness = Mathf.Lerp(a.horizonSmoothness, b.horizonSmoothness, t),
                    zenithSmoothness = Mathf.Lerp(a.zenithSmoothness, b.zenithSmoothness, t),
                    horizonGlowColor = Color.Lerp(a.horizonGlowColor, b.horizonGlowColor, t),
                    horizonGlowIntensity = Mathf.Lerp(a.horizonGlowIntensity, b.horizonGlowIntensity, t),
                    horizonGlowPower = Mathf.Lerp(a.horizonGlowPower, b.horizonGlowPower, t),
                    sunColor = Color.Lerp(a.sunColor, b.sunColor, t),
                    sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
                    sunHaloColor = Color.Lerp(a.sunHaloColor, b.sunHaloColor, t),
                    sunHaloIntensity = Mathf.Lerp(a.sunHaloIntensity, b.sunHaloIntensity, t),
                    cloudLitColor = Color.Lerp(a.cloudLitColor, b.cloudLitColor, t),
                    cloudShadowColor = Color.Lerp(a.cloudShadowColor, b.cloudShadowColor, t),
                    cloudCoverage = Mathf.Lerp(a.cloudCoverage, b.cloudCoverage, t),
                    cloudScale = Mathf.Lerp(a.cloudScale, b.cloudScale, t),
                    cloudSpeed = Vector2.Lerp(a.cloudSpeed, b.cloudSpeed, t),
                    starsColor = Color.Lerp(a.starsColor, b.starsColor, t),
                    starsIntensity = Mathf.Lerp(a.starsIntensity, b.starsIntensity, t),
                    directionalLightColor = Color.Lerp(a.directionalLightColor, b.directionalLightColor, t),
                    directionalLightIntensity = Mathf.Lerp(a.directionalLightIntensity, b.directionalLightIntensity, t),
                    overrideLightRotation = a.overrideLightRotation || b.overrideLightRotation,
                    lightRotation = Quaternion.Slerp(a.lightRotation, b.lightRotation, t),
                    fogColor = Color.Lerp(a.fogColor, b.fogColor, t),
                    overrideFogDensity = a.overrideFogDensity || b.overrideFogDensity,
                    fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),
                    fogStart = Mathf.Lerp(a.fogStart, b.fogStart, t),
                    fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, t),
                    overrideAmbientLight = a.overrideAmbientLight || b.overrideAmbientLight,
                    ambientSkyColor = Color.Lerp(a.ambientSkyColor, b.ambientSkyColor, t),
                    ambientEquatorColor = Color.Lerp(a.ambientEquatorColor, b.ambientEquatorColor, t),
                    ambientGroundColor = Color.Lerp(a.ambientGroundColor, b.ambientGroundColor, t),
                    toonShadowTint = Color.Lerp(a.toonShadowTint, b.toonShadowTint, t),
                    toonShadowInfluence = Mathf.Lerp(a.toonShadowInfluence, b.toonShadowInfluence, t)
                };
            }
        }
    }
}
