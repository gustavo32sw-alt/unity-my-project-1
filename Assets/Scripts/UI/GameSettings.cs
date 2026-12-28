using UnityEngine;

namespace Eldren.UI
{
    /// Som e mouse, gravados em PlayerPrefs. Os gráficos ficam em Eldren.Core.GraphicsQualityManager.
    public static class GameSettings
    {
        const float BaseSensitivity = 0.12f; // valor de fábrica da ThirdPersonCamera

        public static float Volume { get => PlayerPrefs.GetFloat("opt.volume", 1); set => Set("opt.volume", value); }
        public static float Sensitivity { get => PlayerPrefs.GetFloat("opt.sens", 1); set => Set("opt.sens", value); }

        static void Set(string key, float value) { PlayerPrefs.SetFloat(key, value); Apply(); }

        public static void Apply()
        {
            AudioListener.volume = Volume;
            var cam = Object.FindAnyObjectByType<ThirdPersonCamera>();
            if (cam) cam.mouseSensitivity = BaseSensitivity * Sensitivity;
        }
    }
}
