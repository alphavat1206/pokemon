using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HomeView : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text wallet, stageText, afkText, message;
    [SerializeField] private Button stageButton, boxButton, drawButton, claimButton;
    [SerializeField] private Button missionButton;
    [SerializeField] private RectTransform progressFill;
    private TMP_FontAsset font;
    public bool IsBuilt => root != null && claimButton != null;
    public void Build(Canvas canvas, TMP_FontAsset fontAsset)
    {
        if (IsBuilt) return;
        font = fontAsset;
        root = Panel(canvas.transform, "HomeScreen", Vector2.zero, Vector2.zero, new Color(0.045f, 0.065f, 0.095f)).gameObject;
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        root.GetComponent<Image>().raycastTarget = true;
        Text(root.transform, "Title", "포켓몬 모험", new Vector2(-500, 445), new Vector2(760, 90), 62);
        wallet = Text(root.transform, "Wallet", "몬스터볼 · 경험치 아이템", new Vector2(480, 430), new Vector2(820, 100), 32);
        stageText = Text(root.transform, "StageInfo", "최고 클리어 0스테이지", new Vector2(-430, 340), new Vector2(750, 60), 30);
        stageButton = MakeButton(root.transform, "Stage", "스테이지 1 도전", new Vector2(-430, 185), new Vector2(750, 180));
        boxButton = MakeButton(root.transform, "PokemonBox", "포켓몬 박스", new Vector2(-430, -35), new Vector2(750, 180));
        drawButton = MakeButton(root.transform, "Gacha", "포켓몬 뽑기", new Vector2(-430, -255), new Vector2(750, 180));
        Image afkPanel = Panel(root.transform, "AfkPanel", new Vector2(440, -35), new Vector2(820, 620), new Color(0.10f, 0.13f, 0.18f));
        Text(afkPanel.transform, "AfkTitle", "방치 보상", new Vector2(0, 215), new Vector2(740, 90), 48);
        afkText = Text(afkPanel.transform, "Rewards", "경험치 아이템 누적 중\n최대 24시간", new Vector2(0, 45), new Vector2(740, 220), 34);
        Image bar = Panel(afkPanel.transform, "Progress", new Vector2(0, -100), new Vector2(650, 18), new Color(0.045f, 0.065f, 0.095f));
        progressFill = Panel(bar.transform, "Fill", Vector2.zero, Vector2.zero, new Color(0.27f, 0.78f, 0.68f)).rectTransform;
        progressFill.anchorMin = Vector2.zero; progressFill.anchorMax = Vector2.zero;
        progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;
        claimButton = MakeButton(afkPanel.transform, "Claim", "보상 수령", new Vector2(0, -210), new Vector2(650, 100));
        message = Text(root.transform, "Message", "원하는 메뉴를 선택하세요.", new Vector2(0, -450), new Vector2(1700, 80), 28);
    }
    public void Connect(Action stage, Action box, Action draw, Action claim, Action missions, TMP_FontAsset fontAsset)
    {
        font = fontAsset;
        // 저장된 Home 씬에도 새로 만들기 없이 미션 버튼을 추가합니다.
        if (missionButton == null)
            missionButton = MakeButton(root.transform, "Missions", "미션", new Vector2(-430, -435), new Vector2(750, 90));
        missionButton.GetComponentInChildren<TMP_Text>().fontSize = 32;
        missionButton.onClick.AddListener(() => missions());
        var footer = message.rectTransform;
        footer.anchoredPosition = new Vector2(0, -515); footer.sizeDelta = new Vector2(1750, 45);
        stageText.rectTransform.sizeDelta = new Vector2(750, 110); stageText.fontSize = 26;
        stageButton.onClick.AddListener(() => stage());
        boxButton.onClick.AddListener(() => box());
        drawButton.onClick.AddListener(() => draw());
        claimButton.onClick.AddListener(() => claim());
    }
    public void SetVisible(bool visible)
    {
        root.SetActive(visible);
        if (visible) root.transform.SetAsLastSibling();
    }
    public void SetMessage(string value) => message.text = value;
    public void Refresh(GachaSaveData state, PokemonGrowthService growth, long now)
    {
        wallet.text = $"몬스터볼 {state.currency:N0}개\n경험치 아이템 {growth.Items:N0}개";
        stageText.text = $"최고 클리어 {growth.HighestStage}스테이지 · 레벨 상한 Lv.{growth.LevelCap}\n{growth.LevelCapHint}";
        if (missionButton != null)
        {
            int pendingMissions = StageMissionService.CountClaimable(state);
            missionButton.GetComponentInChildren<TMP_Text>().text = pendingMissions > 0 ? $"미션 · 수령 가능 {pendingMissions}개" : "미션";
        }
        stageButton.GetComponentInChildren<TMP_Text>().text = growth.HighestStage >= StageDesign.MaxStage
            ? $"{StageDesign.MaxStage}스테이지 완료!" : $"스테이지 {growth.HighestStage + 1} 도전";
        stageButton.interactable = growth.HighestStage < StageDesign.MaxStage;
        int pending = growth.PendingAfk(now);
        int balls = growth.PendingAfkBalls(now);
        long elapsed = growth.AfkElapsed(now);
        afkText.fontSize = 28;
        afkText.text = $"경험치 아이템 {pending:N0}개 (시간당 {growth.AfkExperiencePerHour:N0}개)\n몬스터볼 {balls:N0}개 (시간당 {growth.AfkBallsPerHour:N0}개)\n\n" +
            $"누적 {elapsed / 3600:00}:{elapsed % 3600 / 60:00}:{elapsed % 60:00} / 24:00:00";
        progressFill.anchorMax = new Vector2(elapsed / (float)PokemonGrowthService.AfkLimitSeconds, 1);
        progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;
        claimButton.interactable = pending > 0 || balls > 0;
    }
    private Image Panel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = pos; rect.sizeDelta = size;
        var image = obj.GetComponent<Image>(); image.color = color; image.raycastTarget = false; return image;
    }
    private TMP_Text Text(Transform parent, string name, string value, Vector2 pos, Vector2 size, float fontSize)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = pos; rect.sizeDelta = size;
        var text = obj.GetComponent<TMP_Text>(); text.font = font; text.fontSize = fontSize; text.text = value; text.color = Color.white; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; return text;
    }
    private Button MakeButton(Transform parent, string name, string value, Vector2 pos, Vector2 size)
    {
        var image = Panel(parent, name, pos, size, new Color(.16f, .27f, .34f)); image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; GameAudio.Attach(button);
        Text(image.transform, "Label", value, Vector2.zero, size, 42); return button;
    }
}

