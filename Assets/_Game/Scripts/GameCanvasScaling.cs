using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 화면 비율이 달라도 1920×1080으로 만든 UI 전체가 들어오도록 합니다.
public static class GameCanvasScaling
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= Apply;
        SceneManager.sceneLoaded += Apply;
    }
    private static void Apply(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Home" && scene.name != "Gacha" && scene.name != "Battle") return;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var scaler in root.GetComponentsInChildren<CanvasScaler>(true))
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
    }
}
