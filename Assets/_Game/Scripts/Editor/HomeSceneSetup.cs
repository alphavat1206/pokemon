using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

[InitializeOnLoad]
public static class HomeSceneSetup
{
    private const string HomePath = "Assets/_Game/Scenes/Home.unity";
    static HomeSceneSetup() { EditorApplication.delayCall += EnsureHome; }
    private static void EnsureHome()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(HomePath)) return;
        GachaSettings settings = AssetDatabase.LoadAssetAtPath<GachaSettings>("Assets/_Game/Data/Gacha/GachaSettings.asset");
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Art/Fonts/Galmuri11 SDF.asset");
        if (settings == null || font == null) return;
        var previous = EditorSceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SetActiveScene(scene);
        var camera = new GameObject("Main Camera", typeof(Camera)); camera.tag = "MainCamera";
        var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
        var events = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
        events.AddComponent<StandaloneInputModule>();
#endif
        var manager = new GameObject("HomeManager");
        var controller = manager.AddComponent<GachaController>();
        var bindings = new SerializedObject(controller);
        bindings.FindProperty("settings").objectReferenceValue = settings;
        bindings.FindProperty("uiCanvas").objectReferenceValue = canvas;
        bindings.FindProperty("uiFont").objectReferenceValue = font;
        bindings.ApplyModifiedPropertiesWithoutUndo();
        manager.AddComponent<HomeView>().Build(canvas, font);
        EditorSceneManager.SaveScene(scene, HomePath);
        if (previous.IsValid() && previous.isLoaded) EditorSceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(scene, true);
        RegisterScenes();
        Debug.Log("Home 씬을 만들었습니다. Game > 홈화면 만들기 또는 열기에서 열 수 있습니다.");
    }
    private static void RegisterScenes()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        scenes.Add(new EditorBuildSettingsScene(HomePath, true));
        foreach (var entry in EditorBuildSettings.scenes)
            if (entry.path != HomePath) scenes.Add(entry);
        foreach (string path in new[] { "Assets/_Game/Scenes/Gacha.unity", "Assets/_Game/Scenes/Battle.unity" })
            if (File.Exists(path))
            {
                var existing = scenes.Find(s => s.path == path);
                if (existing == null) scenes.Add(new EditorBuildSettingsScene(path, true));
                else existing.enabled = true;
            }
        EditorBuildSettings.scenes = scenes.ToArray();
    }
    [MenuItem("Game/홈화면 만들기 또는 열기")]
    public static void OpenHome()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Play를 종료한 뒤 실행하세요."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureHome();
        if (!File.Exists(HomePath)) { Debug.LogError("뽑기 설정과 Galmuri 폰트를 확인하세요."); return; }
        RegisterScenes();
        EditorSceneManager.OpenScene(HomePath);
    }
}
