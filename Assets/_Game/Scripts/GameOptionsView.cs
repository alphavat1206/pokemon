using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class GameOptionsView : MonoBehaviour
{
    private GameObject canvasRoot, dialog;
    private Button openButton, modeButton, closeButton;
    private TMP_Text resolutionLabel, musicLabel, effectsLabel, message;
    private Slider musicSlider, effectsSlider;
    private TMP_FontAsset font;
    private Func<bool> canOpen;
    private GameOptionsData draft;
    private List<GameWindowSize> sizes;
    private GameObject previousSelection;

    public void Build(TMP_FontAsset fontAsset, Func<bool> available, bool battle)
    {
        if (canvasRoot != null) return;
        font = fontAsset; canOpen = available;
        canvasRoot = new GameObject("SettingsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvasRoot, gameObject.scene);
        var canvas = canvasRoot.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30000;
        var scaler = canvasRoot.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        openButton = Button(canvasRoot.transform, "OpenSettings", "설정", Vector2.zero, new Vector2(180, 64), Open);
        var openRect = openButton.GetComponent<RectTransform>();
        openRect.anchorMin = openRect.anchorMax = battle ? Vector2.one : new Vector2(.5f, 1);
        openRect.anchoredPosition = battle ? new Vector2(-110, -47) : new Vector2(-25, -50);
        dialog = Image(canvasRoot.transform, "SettingsDialog", Vector2.zero, Vector2.zero, new Color(0, 0, 0, .85f)).gameObject;
        var full = dialog.GetComponent<RectTransform>(); full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one; full.offsetMin = full.offsetMax = Vector2.zero;
        bool desktop = GameOptions.SupportsDisplay;
        var window = Image(dialog.transform, "Window", Vector2.zero, new Vector2(1250, desktop ? 820 : 600), new Color(.06f, .08f, .13f));
        Label(window.transform, "Title", "설정", new Vector2(0, desktop ? 335 : 225), new Vector2(1100, 80), 48);
        var display = Image(window.transform, "DisplaySettings", new Vector2(0, 160), new Vector2(1100, 200), Color.clear);
        display.gameObject.SetActive(desktop); display.raycastTarget = false;
        Label(display.transform, "ModeLabel", "화면 모드", new Vector2(-330, 55), new Vector2(300, 65), 32);
        modeButton = Button(display.transform, "ScreenMode", "", new Vector2(220, 55), new Vector2(540, 65), ToggleMode);
        Label(display.transform, "ResolutionLabel", "해상도", new Vector2(-330, -55), new Vector2(300, 65), 32);
        resolutionLabel = Label(display.transform, "Resolution", "", new Vector2(220, -55), new Vector2(320, 65), 34);
        Button(display.transform, "PreviousResolution", "이전", new Vector2(-10, -55), new Vector2(75, 65), () => ChangeResolution(-1));
        Button(display.transform, "NextResolution", "다음", new Vector2(450, -55), new Vector2(75, 65), () => ChangeResolution(1));
        float musicY = desktop ? -25 : 105, effectsY = desktop ? -150 : -20;
        musicLabel = Label(window.transform, "MusicLabel", "", new Vector2(-330, musicY), new Vector2(350, 65), 32);
        effectsLabel = Label(window.transform, "EffectsLabel", "", new Vector2(-330, effectsY), new Vector2(350, 65), 32);
        musicSlider = VolumeSlider(window.transform, "MusicVolume", new Vector2(220, musicY), value => { draft.Music = value; RefreshVolumeLabels(); GameOptions.PreviewVolumes(draft); });
        effectsSlider = VolumeSlider(window.transform, "EffectsVolume", new Vector2(220, effectsY), value => { draft.Effects = value; RefreshVolumeLabels(); GameOptions.PreviewVolumes(draft); });
        message = Label(window.transform, "Message", "", new Vector2(0, desktop ? -255 : -120), new Vector2(1100, 55), 26);
        float buttonY = desktop ? -335 : -210;
        Button(window.transform, "ApplySettings", "적용", new Vector2(-295, buttonY), new Vector2(500, 80), Apply);
        closeButton = Button(window.transform, "CloseSettings", "닫기", new Vector2(295, buttonY), new Vector2(500, 80), Close);
        dialog.SetActive(false);
    }
    private void Update()
    {
        if (openButton != null) openButton.gameObject.SetActive(dialog.activeSelf || (canOpen != null && canOpen()));
    }
    private void Open()
    {
        if (canOpen == null || !canOpen()) return;
        draft = GameOptions.Current;
        RefreshDisplay(); musicSlider.SetValueWithoutNotify(draft.Music); effectsSlider.SetValueWithoutNotify(draft.Effects); RefreshVolumeLabels();
        message.text = "볼륨을 미리 듣고 적용을 눌러 저장하세요.";
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        dialog.SetActive(true); dialog.transform.SetAsLastSibling();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }
    private void Close()
    {
        GameOptions.RestoreVolumes(); dialog.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
    }
    private void ToggleMode() { draft.Fullscreen = !draft.Fullscreen; RefreshDisplay(); }
    private void ChangeResolution(int direction)
    {
        int index = sizes.FindIndex(size => size.Width == draft.Width && size.Height == draft.Height);
        var next = sizes[(index + direction + sizes.Count) % sizes.Count]; draft.Width = next.Width; draft.Height = next.Height; RefreshDisplay();
    }
    private void RefreshDisplay()
    {
        draft.Normalize(GameOptions.MonitorWidth, GameOptions.MonitorHeight);
        sizes = GameOptionsData.AvailableSizes(GameOptions.MonitorWidth, GameOptions.MonitorHeight, draft.Fullscreen);
        modeButton.GetComponentInChildren<TMP_Text>().text = draft.Fullscreen ? "전체화면" : "창모드";
        resolutionLabel.text = draft.Width + " × " + draft.Height;
    }
    private void RefreshVolumeLabels()
    {
        musicLabel.text = $"BGM {Mathf.RoundToInt(draft.Music * 100)}%";
        effectsLabel.text = $"효과음 {Mathf.RoundToInt(draft.Effects * 100)}%";
    }
    private void Apply()
    {
        try { GameOptions.Apply(draft); draft = GameOptions.Current; RefreshDisplay(); message.text = "설정을 저장했습니다."; GameAudio.Play("confirm"); }
        catch (Exception error) { message.text = "설정을 저장하지 못했습니다."; Debug.LogException(error, this); }
    }
    private Slider VolumeSlider(Transform parent, string name, Vector2 pos, UnityEngine.Events.UnityAction<float> changed)
    {
        var background = Image(parent, name, pos, new Vector2(540, 55), new Color(.14f, .2f, .28f));
        var slider = background.gameObject.AddComponent<Slider>(); slider.minValue = 0; slider.maxValue = 1;
        var fill = Image(background.transform, "Fill", Vector2.zero, Vector2.zero, new Color(.3f, .75f, .67f));
        var fillRect = fill.rectTransform; fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one; fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
        var handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>(); handleArea.SetParent(background.transform, false);
        handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one; handleArea.offsetMin = new Vector2(15, 0); handleArea.offsetMax = new Vector2(-15, 0);
        var handle = Image(handleArea, "Handle", Vector2.zero, new Vector2(30, 10), new Color(.9f, .95f, .92f));
        slider.fillRect = fillRect; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
        slider.onValueChanged.AddListener(changed); return slider;
    }
    private Image Image(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = pos; rect.sizeDelta = size;
        var image = obj.GetComponent<Image>(); image.color = color; return image;
    }
    private TMP_Text Label(Transform parent, string name, string text, Vector2 pos, Vector2 size, int fontSize)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = pos; rect.sizeDelta = size;
        var label = obj.GetComponent<TMP_Text>(); label.font = font; label.text = text; label.fontSize = fontSize; label.alignment = TextAlignmentOptions.Center; label.color = Color.white; label.raycastTarget = false; return label;
    }
    private Button Button(Transform parent, string name, string text, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        var image = Image(parent, name, pos, size, new Color(.13f, .25f, .32f));
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action); GameAudio.Attach(button);
        Label(image.transform, "Label", text, Vector2.zero, size, 30); return button;
    }
    private void OnDestroy() { if (dialog != null && dialog.activeSelf) GameOptions.RestoreVolumes(); if (canvasRoot != null) Destroy(canvasRoot); }
}
