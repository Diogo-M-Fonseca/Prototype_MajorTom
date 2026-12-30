using UnityEngine;

public static class GameSettings
{
    private const string VolumeKey = "Settings_Volume";
    private const string MusicKey = "Settings_MusicVolume";
    private const string SfxKey = "Settings_SfxVolume";
    private const string SensitivityKey = "Settings_MouseSensitivity";

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
        set
        {
            float clamped = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, clamped);
            PlayerPrefs.Save();
            GameAudio.ApplyVolumes();
        }
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicKey, 0.8f);
        set
        {
            PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            GameAudio.ApplyVolumes();
        }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            GameAudio.ApplyVolumes();
        }
    }

    public static float MouseSensitivity
    {
        get => PlayerPrefs.GetFloat(SensitivityKey, 0.15f);
        set
        {
            PlayerPrefs.SetFloat(SensitivityKey, Mathf.Max(0.01f, value));
            PlayerPrefs.Save();
        }
    }
}
