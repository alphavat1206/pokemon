using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class StageMissionView : MonoBehaviour
{
    private GameObject root;
    private TMP_FontAsset font;
    private StageMissionService missions;
    private TMP_Text heading, message;
    private Button claimAll;
    private ScrollRect scroll;
    private readonly List<Button> rows = new List<Button>();

    public void Build(Canvas canvas, TMP_FontAsset fontAsset, StageMissionService service, Action close)
    {
        font = fontAsset; missions = service;
        root = Panel(canvas.transform, "StageMissions", Vector2.zero, Vector2.zero, new Color(.045f, .065f, .095f)).gameObject;
        var full = root.GetComponent<RectTransform>(); full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
        full.offsetMin = full.offsetMax = Vector2.zero;
        Label(root.transform, "Title", "스테이지 미션", new Vector2(-420, 445), new Vector2(950, 85), 48);
        MakeButton(root.transform, "Home", "홈으로", new Vector2(735, 445), new Vector2(280, 75), close);
        heading = Label(root.transform, "Progress", "", new Vector2(0, 345), new Vector2(1700, 75), 30);
        var area = Panel(root.transform, "MissionScroll", new Vector2(0, -25), new Vector2(1720, 600), new Color(.07f, .10f, .15f));
        scroll = area.gameObject.AddComponent<ScrollRect>();
        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(area.transform, false);
        var vr = viewport.GetComponent<RectTransform>(); vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one;
        vr.offsetMin = vr.offsetMax = Vector2.zero; viewport.GetComponent<Image>().color = Color.clear;
        var content = new GameObject("MissionRows", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(viewport.transform, false); content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(.5f, 1);
        int count = StageDesign.MaxStage / StageMissionService.Interval;
        content.sizeDelta = new Vector2(0, count * 105 + 20);
        scroll.content = content; scroll.viewport = vr; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 45;
        for (int i = 0; i < count; i++)
        {
            int stage = (i + 1) * StageMissionService.Interval;
            var row = MakeButton(content, "Mission" + stage, "", new Vector2(0, -55 - i * 105), new Vector2(1650, 90),
                () => Receive(() => missions.Claim(stage)));
            var rect = row.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rows.Add(row);
        }
        claimAll = MakeButton(root.transform, "ClaimAll", "", new Vector2(450, -425), new Vector2(830, 90),
            () => Receive(missions.ClaimAll));
        Label(root.transform, "RewardHint", "10스테이지마다 몬스터볼 10개\n미션마다 한 번씩 수령", new Vector2(-430, -425), new Vector2(790, 90), 30);
        message = Label(root.transform, "Message", "", new Vector2(0, -505), new Vector2(1750, 55), 26);
        root.SetActive(false);
    }
    public void Show()
    {
        root.SetActive(true); root.transform.SetAsLastSibling();
        message.text = "기존에 클리어한 스테이지의 미션도 받을 수 있습니다.";
        Refresh(); Canvas.ForceUpdateCanvases(); scroll.StopMovement();
        // 받을 보상이 있는 첫 미션부터 보여 줍니다.
        int first = 0;
        while (first < rows.Count && missions.IsClaimed((first + 1) * StageMissionService.Interval)) first++;
        float hiddenHeight = Math.Max(1, rows.Count * 105 + 20 - 600);
        scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(first * 105 / hiddenHeight);
    }
    public void Hide() { if (root != null) root.SetActive(false); }
    private void Receive(Func<int> claim)
    {
        try { int reward = claim(); message.text = $"몬스터볼 {reward}개를 받았습니다."; GameAudio.Play("confirm"); }
        catch (Exception error) { message.text = error.Message; Debug.LogException(error, this); }
        Refresh();
    }
    private void Refresh()
    {
        heading.text = $"최고 클리어 {missions.HighestStage}스테이지 · 몬스터볼 {missions.Balls:N0}개 · 수령 가능 {missions.ClaimableCount}개";
        for (int i = 0; i < rows.Count; i++)
        {
            int stage = (i + 1) * StageMissionService.Interval;
            bool claimed = missions.IsClaimed(stage), ready = missions.CanClaim(stage);
            string status = claimed ? "수령 완료" : ready ? "보상 수령" : $"진행 {Math.Min(stage, missions.HighestStage)} / {stage}";
            rows[i].GetComponentInChildren<TMP_Text>().text = $"{stage}스테이지 클리어       몬스터볼 {StageMissionService.BallsPerMission}개       {status}";
            rows[i].interactable = ready;
            rows[i].image.color = ready ? new Color(.16f, .38f, .36f) : new Color(.12f, .17f, .24f);
        }
        claimAll.GetComponentInChildren<TMP_Text>().text = $"모두 수령 · 몬스터볼 {missions.ClaimableCount * StageMissionService.BallsPerMission}개";
        claimAll.interactable = missions.ClaimableCount > 0;
    }
    private Image Panel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = obj.GetComponent<Image>(); image.color = color; return image;
    }
    private TMP_Text Label(Transform parent, string name, string value, Vector2 position, Vector2 size, float fontSize)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        var text = obj.GetComponent<TMP_Text>(); text.font = font; text.fontSize = fontSize; text.text = value;
        text.alignment = TextAlignmentOptions.Center; text.color = Color.white; text.raycastTarget = false; return text;
    }
    private Button MakeButton(Transform parent, string name, string value, Vector2 position, Vector2 size, Action clicked)
    {
        var image = Panel(parent, name, position, size, new Color(.16f, .27f, .34f));
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        GameAudio.Attach(button); Label(image.transform, "Label", value, Vector2.zero, size, 30);
        button.onClick.AddListener(() => clicked()); return button;
    }
    private void OnDestroy() { if (root != null) Destroy(root); }
}
