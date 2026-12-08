using UnityEngine;

public static class GameSettings
{
    private const string VolumeKey = "Settings_Volume";
    private const string SensitivityKey = "Settings_MouseSensitivity";

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
        set
        {
            float clamped = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, clamped);
            AudioListener.volume = clamped;
            PlayerPrefs.Save();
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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Initialize()
    {
        AudioListener.volume = Volume;
    }
}
