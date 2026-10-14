using System;
using System.IO;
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
public static class GachaSceneSetup
{
    private const string ScenePath = "Assets/_Game/Scenes/Gacha.unity";
    private const string SettingsPath = "Assets/_Game/Data/Gacha/GachaSettings.asset";

    static GachaSceneSetup()
    {
        // 컴파일 후 또는 Gacha 씬을 열었을 때 옛 화면만 한 번 변환합니다.
        EditorApplication.delayCall += MigrateLegacyScreen;
        EditorSceneManager.sceneOpened += (scene, mode) => MigrateLegacyScreen();
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) MigrateLegacyScreen();
        };
    }

    private static void MigrateLegacyScreen()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) return;
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                if (canvas.transform.Find("ResultCard") != null)
                {
                    CleanScreen();
                    return;
                }
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (GachaRevealView view in root.GetComponentsInChildren<GachaRevealView>(true))
                if (view.IsBuilt && (view.HomeButton == null || view.CollectionButton != null))
                {
                    Undo.RecordObject(view, "홈 버튼 연결");
                    view.EnsureHomeNavigation();
                    Undo.RegisterCreatedObjectUndo(view.HomeButton.gameObject, "홈 버튼 추가");
                    EditorUtility.SetDirty(view);
                    EditorSceneManager.MarkSceneDirty(scene);
                }
    }

    [MenuItem("Game/뽑기 화면 정리 및 타입 마크 적용")]
    public static void CleanScreen()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) { Debug.LogWarning("Gacha 씬을 먼저 여세요."); return; }
        GachaController controller = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            controller = root.GetComponentInChildren<GachaController>(true);
            if (controller != null) break;
        }
        if (controller == null) { Debug.LogError("GachaController가 없습니다."); return; }
        SerializedObject bindings = new SerializedObject(controller);
        TMP_Text oldCurrency = bindings.FindProperty("currencyText").objectReferenceValue as TMP_Text;
        Canvas canvas = bindings.FindProperty("uiCanvas").objectReferenceValue as Canvas;
        if (canvas == null && oldCurrency != null) canvas = oldCurrency.canvas;
        if (canvas == null)
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                canvas = root.GetComponentInChildren<Canvas>(true);
                if (canvas != null) break;
            }
        TMP_FontAsset font = bindings.FindProperty("uiFont").objectReferenceValue as TMP_FontAsset;
        if (font == null && oldCurrency != null) font = oldCurrency.font;
        if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Art/Fonts/Galmuri11 SDF.asset");
        if (canvas == null || font == null) { Debug.LogError("Canvas와 한글 TMP 폰트를 확인하세요."); return; }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("뽑기 화면 정리");
        Undo.RecordObject(controller, "새 UI 연결");
        // 옛 자동 생성 UI만 정리합니다. 별도로 추가한 오브젝트는 유지됩니다.
        string[] oldNames = { "Title", "CurrencyText", "ProbabilityText", "ResultCard",
            "ResultListPanel", "CollectionPanel", "MessageText", "DrawOneButton", "DrawTenButton" };
        foreach (string name in oldNames)
        {
            Transform old = canvas.transform.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }
        GachaRevealView view = controller.GetComponent<GachaRevealView>();
        if (view == null) view = Undo.AddComponent<GachaRevealView>(controller.gameObject);
        if (!view.IsBuilt)
        {
            Transform incomplete = canvas.transform.Find("GachaFlowView");
            if (incomplete != null) Undo.DestroyObjectImmediate(incomplete.gameObject);
            Undo.RecordObject(view, "뽑기 UI 생성");
            view.Build(canvas, font);
            Undo.RegisterCreatedObjectUndo(canvas.transform.Find("GachaFlowView").gameObject, "뽑기 UI 생성");
        }
        view.EnsureHomeNavigation();
        bindings.Update();
        Bind(bindings, "uiCanvas", canvas);
        Bind(bindings, "uiFont", font);
        if (bindings.FindProperty("settings").objectReferenceValue == null) Bind(bindings, "settings", GetSettings());
        foreach (string field in new[] { "singleButton", "tenButton", "currencyText", "probabilityText",
            "messageText", "resultText", "resultListText", "collectionText", "resultImage" }) Bind(bindings, field, null);
        bindings.ApplyModifiedProperties();
        GachaSettings settings = bindings.FindProperty("settings").objectReferenceValue as GachaSettings;
        view.ShowHome("뽑기 횟수를 선택하세요.");
        view.SetStatus(settings.rules.startingCurrency, "기본 확률 · 레어 90% / 에픽 9% / 유니크 0.9% / 레전드리 0.1%",
            settings.rules.costPerDraw, true, true);
        EditorUtility.SetDirty(view);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = controller.gameObject;
        Debug.Log("옛 뽑기 UI를 정리했습니다. Ctrl+S로 씬을 저장하세요. 실제 재화와 확률은 Play에서 저장 데이터를 불러옵니다.", controller);
    }

    [MenuItem("Game/뽑기 씬 만들기 또는 열기")]
    public static void CreateOrOpen()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Play를 종료한 뒤 뽑기 씬을 여세요.");
            return;
        }

        // 배틀 씬을 포함한 현재 수정 사항을 먼저 저장하거나 취소할 수 있습니다.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath))
        {
            EditorSceneManager.OpenScene(ScenePath);
            RepairSettings();
            CleanScreen();
            return;
        }

        GachaSettings settings = GetSettings();
        GachaService.ValidateConfiguration(settings.rules, settings.pool);
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/_Game/Art/Fonts/Galmuri11 SDF.asset");
        if (font == null) font = TMP_Settings.defaultFontAsset;
        if (font == null) throw new InvalidOperationException("TMP 폰트 에셋을 먼저 준비하세요.");
        font.isMultiAtlasTexturesEnabled = true;

        EnsureFolder("Assets/_Game/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera));
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.07f, 0.09f, 0.13f);

        GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasObject.transform;

        GameObject events = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
        events.AddComponent<StandaloneInputModule>();
#endif

        GameObject manager = new GameObject("GachaManager");
        GachaController controller = manager.AddComponent<GachaController>();
        GachaRevealView view = manager.AddComponent<GachaRevealView>();
        view.Build(canvas, font);
        view.SetStatus(settings.rules.startingCurrency, "기본 확률 · 레어 90% / 에픽 9% / 유니크 0.9% / 레전드리 0.1%",
            settings.rules.costPerDraw, true, true);
        SerializedObject bindings = new SerializedObject(controller);
        Bind(bindings, "settings", settings);
        Bind(bindings, "uiCanvas", canvas);
        Bind(bindings, "uiFont", font);
        bindings.ApplyModifiedProperties();
        EditorSceneManager.SaveScene(scene, ScenePath);
        Selection.activeGameObject = manager;
        Debug.Log("뽑기 씬을 만들었습니다. Play를 눌러 테스트하세요.", manager);
    }

    [MenuItem("Game/레전드리 컷신 미리보기 (Play 중)")]
    public static void PreviewLegendary()
    {
        if (!EditorApplication.isPlaying) { Debug.LogWarning("Play를 먼저 누르세요."); return; }
        GachaController controller = UnityEngine.Object.FindFirstObjectByType<GachaController>();
        if (controller != null) controller.PreviewLegendaryCutscene();
    }

    [MenuItem("Game/성장 테스트 경험치 아이템 100개 (Play 중)")]
    public static void AddGrowthItems()
    {
        if (!EditorApplication.isPlaying) return;
        GachaController controller = UnityEngine.Object.FindFirstObjectByType<GachaController>();
        if (controller != null) controller.AddTestGrowthItems();
    }

    [MenuItem("Game/뽑기 테스트 몬스터볼 100개 추가 (Play 중)")]
    public static void AddTestCurrency()
    {
        if (!EditorApplication.isPlaying) { Debug.LogWarning("뽑기 씬에서 Play를 먼저 누르세요."); return; }
        GachaController controller = UnityEngine.Object.FindFirstObjectByType<GachaController>();
        if (controller != null) controller.AddTestCurrency();
    }

    [MenuItem("Game/뽑기 설정 연결 복구")]
    public static void RepairSettings()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Play를 종료한 뒤 설정을 연결하세요.");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogWarning("Gacha 씬을 먼저 여세요.");
            return;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (GachaController controller in root.GetComponentsInChildren<GachaController>(true))
            {
                SerializedObject bindings = new SerializedObject(controller);
                SerializedProperty property = bindings.FindProperty("settings");
                if (property.objectReferenceValue == null)
                {
                    property.objectReferenceValue = GetSettings();
                    bindings.ApplyModifiedProperties();
                    EditorSceneManager.MarkSceneDirty(scene);
                }
                Selection.activeGameObject = controller.gameObject;
                Debug.Log("뽑기 설정을 확인·연결했습니다. Ctrl+S로 씬을 저장하세요.", controller);
                return;
            }
        }
        Debug.LogError("Gacha 씬에서 GachaController를 찾지 못했습니다.");
    }

    private static GachaSettings GetSettings()
    {
        GachaSettings settings = AssetDatabase.LoadAssetAtPath<GachaSettings>(SettingsPath);
        if (settings != null) return settings;
        EnsureFolder("Assets/_Game/Data/Gacha");
        settings = ScriptableObject.CreateInstance<GachaSettings>();
        settings.pool = new[]
        {
            Entry("charmander", "파이리", GachaGrade.Rare),
            Entry("squirtle", "꼬부기", GachaGrade.Rare),
            Entry("bulbasaur", "이상해씨", GachaGrade.Epic),
            Entry("pikachu", "피카츄", GachaGrade.Unique),
            Entry("mewtwo", "뮤츠", GachaGrade.Legendary)
        };
        AssetDatabase.CreateAsset(settings, SettingsPath);
        AssetDatabase.SaveAssets();
        return settings;
    }

    private static GachaPokemon Entry(string id, string name, GachaGrade grade)
    {
        Sprite sprite = null;
        string path = "Assets/_Game/Art/Pokemon/" + id + "-front.png";
        foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite found) { sprite = found; break; }
        if (sprite == null) throw new InvalidOperationException("포켓몬 스프라이트를 확인하세요: " + path);
        MoveType type = id == "pikachu" ? MoveType.Electric :
            id == "mewtwo" ? MoveType.Psychic :
            id == "bulbasaur" ? MoveType.Grass :
            id == "charmander" ? MoveType.Fire : MoveType.Water;
        return new GachaPokemon { id = id, displayName = name, grade = grade, sprite = sprite, type = type };
    }

    private static void Bind(SerializedObject target, string field, UnityEngine.Object value)
    {
        target.FindProperty(field).objectReferenceValue = value;
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string parent = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string child = parent + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(child)) AssetDatabase.CreateFolder(parent, parts[i]);
            parent = child;
        }
    }
}
