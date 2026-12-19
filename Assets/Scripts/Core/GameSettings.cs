using UnityEngine;

namespace CityLife
{
    public static class GameSettings
    {
        const string K_Master = "cl_master", K_Sfx = "cl_sfx", K_Amb = "cl_amb", K_Sens = "cl_sens",
                     K_Gfx = "cl_gfx", K_Mini = "cl_mini", K_Full = "cl_full", K_Money = "cl_money";

        public static readonly string[] GraphicsNames = { "Low", "Medium", "High" };

        public static float MasterVolume
        {
            get { return PlayerPrefs.GetFloat(K_Master, 0.8f); }
            set { PlayerPrefs.SetFloat(K_Master, Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); }
        }
        public static float SfxVolume
        {
            get { return PlayerPrefs.GetFloat(K_Sfx, 1f); }
            set { PlayerPrefs.SetFloat(K_Sfx, Mathf.Clamp01(value)); }
        }
        public static float AmbientVolume
        {
            get { return PlayerPrefs.GetFloat(K_Amb, 0.6f); }
            set { PlayerPrefs.SetFloat(K_Amb, Mathf.Clamp01(value)); }
        }
        public static float MouseSensitivity
        {
            get { return PlayerPrefs.GetFloat(K_Sens, 1f); }
            set { PlayerPrefs.SetFloat(K_Sens, Mathf.Clamp(value, 0.2f, 3f)); }
        }
        public static int GraphicsPreset
        {
            get { return PlayerPrefs.GetInt(K_Gfx, 1); }
            set { PlayerPrefs.SetInt(K_Gfx, Mathf.Clamp(value, 0, 2)); ApplyGraphics(); }
        }
        public static bool ShowMinimap
        {
            get { return PlayerPrefs.GetInt(K_Mini, 1) == 1; }
            set { PlayerPrefs.SetInt(K_Mini, value ? 1 : 0); }
        }
        public static bool Fullscreen
        {
            get { return PlayerPrefs.GetInt(K_Full, Screen.fullScreen ? 1 : 0) == 1; }
            set { PlayerPrefs.SetInt(K_Full, value ? 1 : 0); Screen.fullScreen = value; }
        }
        public static int Money
        {
            get { return PlayerPrefs.GetInt(K_Money, 250); }
            set { PlayerPrefs.SetInt(K_Money, value); }
        }

        public static void ApplyAll()
        {
            AudioListener.volume = MasterVolume;
            ApplyGraphics();
        }

        /// <summary>Quality presets tuned so "Low" runs on old integrated GPUs.</summary>
        public static void ApplyGraphics()
        {
            switch (GraphicsPreset)
            {
                case 0:
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.shadowDistance = 0f;
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.vSyncCount = 0;
                    QualitySettings.lodBias = 0.7f;
                    QualitySettings.softParticles = false;
                    Camera.main?.GetComponent<CameraController>()?.SetFarClip(260f);
                    RenderSettings.fogEndDistance = 240f;
                    break;
                case 1:
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.shadowDistance = 60f;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.vSyncCount = 1;
                    QualitySettings.lodBias = 1f;
                    Camera.main?.GetComponent<CameraController>()?.SetFarClip(420f);
                    RenderSettings.fogEndDistance = 380f;
                    break;
                default:
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.shadowDistance = 110f;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.pixelLightCount = 4;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.vSyncCount = 1;
                    QualitySettings.lodBias = 1.5f;
                    Camera.main?.GetComponent<CameraController>()?.SetFarClip(560f);
                    RenderSettings.fogEndDistance = 520f;
                    break;
            }
        }
    }
}
