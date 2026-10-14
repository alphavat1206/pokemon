using UnityEngine;

// 게임 진행과 별도로 해상도와 음량만 저장합니다.
public static class GameOptions
{
    private const string Prefix = "Pokemon.Options.";
    private static GameOptionsData current;
    public static bool SupportsDisplay => Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.OSXPlayer ||
        Application.platform == RuntimePlatform.LinuxPlayer || Application.platform == RuntimePlatform.WindowsEditor ||
        Application.platform == RuntimePlatform.OSXEditor || Application.platform == RuntimePlatform.LinuxEditor;
    public static int MonitorWidth => Screen.currentResolution.width > 0 ? Screen.currentResolution.width : Mathf.Max(Screen.width, 1280);
    public static int MonitorHeight => Screen.currentResolution.height > 0 ? Screen.currentResolution.height : Mathf.Max(Screen.height, 720);
    public static GameOptionsData Current
    {
        get
        {
            if (current == null)
            {
                current = new GameOptionsData {
                    Width = PlayerPrefs.GetInt(Prefix + "Width", 1280), Height = PlayerPrefs.GetInt(Prefix + "Height", 720),
                    Fullscreen = PlayerPrefs.GetInt(Prefix + "Fullscreen", 0) == 1,
                    Music = PlayerPrefs.GetFloat(Prefix + "Music", .22f), Effects = PlayerPrefs.GetFloat(Prefix + "Effects", .4f)
                };
                current.Normalize(MonitorWidth, MonitorHeight);
            }
            return current.Copy();
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        current = null;
        var settings = Current;
        ApplyDisplay(settings);
    }
    public static void PreviewVolumes(GameOptionsData settings) => GameAudio.SetVolumes(settings.Music, settings.Effects);
    public static void RestoreVolumes()
    {
        var settings = Current; PreviewVolumes(settings);
    }
    public static void Apply(GameOptionsData settings)
    {
        var next = settings.Copy(); next.Normalize(MonitorWidth, MonitorHeight);
        PlayerPrefs.SetInt(Prefix + "Width", next.Width); PlayerPrefs.SetInt(Prefix + "Height", next.Height);
        PlayerPrefs.SetInt(Prefix + "Fullscreen", next.Fullscreen ? 1 : 0);
        PlayerPrefs.SetFloat(Prefix + "Music", next.Music); PlayerPrefs.SetFloat(Prefix + "Effects", next.Effects);
        PlayerPrefs.Save(); current = next;
        PreviewVolumes(next); ApplyDisplay(next);
    }
    private static void ApplyDisplay(GameOptionsData settings)
    {
        if (SupportsDisplay && !Application.isEditor)
            Screen.SetResolution(settings.Width, settings.Height, settings.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }
}
