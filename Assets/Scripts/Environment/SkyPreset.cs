using UnityEngine;

namespace Eldren.Environment
{
    /// <summary>
    /// Stores stylized skybox, lighting, and fog settings for a world region or sub-region.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSkyPreset", menuName = "Eldren/Environment/Sky Preset")]
    public class SkyPreset : ScriptableObject
    {
        [Header("Sky Gradient")]
        public Color zenithColor = new Color(0.32f, 0.58f, 0.88f, 1f);
        public Color midColor = new Color(0.58f, 0.78f, 0.94f, 1f);
        public Color horizonColor = new Color(0.98f, 0.86f, 0.66f, 1f);
        public Color groundColor = new Color(0.42f, 0.39f, 0.38f, 1f);
        [Range(-0.5f, 0.5f)] public float horizonHeight = 0f;
        [Range(0.02f, 1f)] public float horizonSmoothness = 0.35f;
        [Range(0.05f, 1f)] public float zenithSmoothness = 0.55f;

        [Header("Horizon Glow")]
        public Color horizonGlowColor = new Color(1f, 0.74f, 0.42f, 1f);
        [Range(0f, 2f)] public float horizonGlowIntensity = 0.25f;
        [Range(1f, 16f)] public float horizonGlowPower = 5f;

        [Header("Sun / Moon")]
        public Color sunColor = new Color(1f, 0.96f, 0.84f, 1f);
        [Range(0f, 5f)] public float sunIntensity = 1.6f;
        public Color sunHaloColor = new Color(1f, 0.82f, 0.52f, 1f);
        [Range(0f, 2f)] public float sunHaloIntensity = 0.55f;

        [Header("Stylized Clouds")]
        public Color cloudLitColor = new Color(1f, 0.97f, 0.91f, 1f);
        public Color cloudShadowColor = new Color(0.68f, 0.64f, 0.82f, 1f);
        [Range(0f, 1f)] public float cloudCoverage = 0.46f;
        [Range(0.5f, 8f)] public float cloudScale = 2.2f;
        public Vector2 cloudSpeed = new Vector2(0.014f, 0.005f);

        [Header("Stars (Dusk / Night)")]
        public Color starsColor = new Color(0.95f, 0.97f, 1f, 1f);
        [Range(0f, 2f)] public float starsIntensity = 0f;

        [Header("Directional Light")]
        public Color directionalLightColor = new Color(1f, 0.93f, 0.80f, 1f);
        [Range(0f, 4f)] public float directionalLightIntensity = 1.35f;
        public bool overrideLightRotation = false;
        public Vector3 directionalLightEuler = new Vector3(40f, -30f, 0f);

        [Header("Fog")]
        public Color fogColor = new Color(0.92f, 0.83f, 0.68f, 1f);
        public bool overrideFogDensity = false;
        [Range(0f, 0.05f)] public float fogDensity = 0.004f;
        [Tooltip("Onde a névoa linear fecha, em metros. 0 = a distância da cena.")]
        public float fogEnd = 0f;

        [Header("Ambient Light (Trilight)")]
        public bool overrideAmbientLight = true;
        public Color ambientSkyColor = new Color(0.52f, 0.68f, 0.88f, 1f);
        public Color ambientEquatorColor = new Color(0.84f, 0.78f, 0.68f, 1f);
        public Color ambientGroundColor = new Color(0.36f, 0.32f, 0.30f, 1f);

        [Header("Toon Shading (Global Shadow Tint)")]
        public Color toonShadowTint = new Color(0.365f, 0.420f, 0.557f, 1f);
        [Range(0f, 1f)] public float toonShadowInfluence = 1f;
    }
}
