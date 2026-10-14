using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BattleHomeNavigation
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        StageBattleRequest.Pending = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Battle") return;
        Canvas canvas = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            canvas = root.GetComponentInChildren<Canvas>(true);
            if (canvas != null) break;
        }
        if (canvas == null) return;
        var platforms = canvas.GetComponent<BattlePlatforms>();
        if (platforms == null) platforms = canvas.gameObject.AddComponent<BattlePlatforms>();
        platforms.Build(canvas);
        if (canvas.transform.Find("ReturnHome") != null) return;
        var obj = new GameObject("ReturnHome", typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(canvas.transform, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1); rect.pivot = new Vector2(.5f, 1); rect.anchoredPosition = new Vector2(0, -15); rect.sizeDelta = new Vector2(250, 55);
        obj.GetComponent<Image>().color = new Color(.12f, .2f, .27f);
        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)); label.transform.SetParent(obj.transform, false);
        var labelRect = label.GetComponent<RectTransform>(); labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one; labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        var text = label.GetComponent<TMP_Text>(); text.font = canvas.GetComponentInChildren<TMP_Text>(true)?.font ?? TMP_Settings.defaultFontAsset;
        text.text = "홈으로"; text.fontSize = 26; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        GameAudio.Attach(obj.GetComponent<Button>());
        obj.GetComponent<Button>().onClick.AddListener(() => {
            if (Application.CanStreamedLevelBeLoaded("Home")) SceneManager.LoadScene("Home");
        });
    }
}
