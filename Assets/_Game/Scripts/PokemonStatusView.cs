using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 홈 화면에서도 같은 Build/Show를 호출하여 사용할 수 있는 독립적인 창입니다.
public class PokemonStatusView : MonoBehaviour
{
    private GameObject root;
    private TMP_FontAsset font;
    private PokemonGrowthService growth;
    private GachaPokemon pokemon;
    private TMP_Text title, stats, items, message;
    private Image portrait;
    private Button levelButton, breakButton, resetButton;
    private GameObject resetDialog;
    private TMP_Text resetDetails;
    private Button[] slots = new Button[4];
    private RectTransform moveContent;
    private ScrollRect moveScroll;
    private int selectedSlot;

    public void Build(Canvas canvas, TMP_FontAsset fontAsset, PokemonGrowthService service, Action close)
    {
        font = fontAsset; growth = service;
        root = Panel(canvas.transform, "PokemonStatus", Vector2.zero, Vector2.zero).gameObject;
        RectTransform full = root.GetComponent<RectTransform>();
        full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
        full.offsetMin = full.offsetMax = Vector2.zero;
        root.GetComponent<Image>().raycastTarget = true;
        title = Text(root.transform, "Title", "", new Vector2(-400, 455), new Vector2(1100, 80), 46);
        MakeButton(root.transform, "Back", "박스로 돌아가기", new Vector2(730, 460), new Vector2(350, 70), close);
        items = Text(root.transform, "Items", "", new Vector2(0, 375), new Vector2(1780, 90), 30);
        portrait = Panel(root.transform, "Portrait", new Vector2(-650, 170), new Vector2(260, 260));
        portrait.color = Color.white; portrait.preserveAspect = true;
        stats = Text(root.transform, "Stats", "", new Vector2(-310, 135), new Vector2(470, 250), 32);
        Text(root.transform, "SelectedMoves", "선택 기술 · 슬롯을 먼저 누르세요", new Vector2(-490, -65), new Vector2(790, 65), 30);
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            slots[i] = MakeButton(root.transform, "Slot" + i, "", new Vector2(-490, -140 - i * 70), new Vector2(790, 60),
                () => { selectedSlot = index; Refresh(); });
        }
        Text(root.transform, "LearnHeading", "레벨 습득 기술 · 선택하면 장착", new Vector2(450, 285), new Vector2(830, 65), 30);
        Image area = Panel(root.transform, "MoveScroll", new Vector2(450, -35), new Vector2(830, 550));
        area.raycastTarget = true;
        moveScroll = area.gameObject.AddComponent<ScrollRect>();
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(area.transform, false);
        RectTransform vr = viewport.GetComponent<RectTransform>();
        vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one; vr.offsetMin = vr.offsetMax = Vector2.zero;
        viewport.GetComponent<Image>().color = Color.clear;
        moveContent = new GameObject("LearnMoves", typeof(RectTransform)).GetComponent<RectTransform>();
        moveContent.SetParent(viewport.transform, false);
        moveContent.anchorMin = new Vector2(0, 1); moveContent.anchorMax = new Vector2(1, 1); moveContent.pivot = new Vector2(0.5f, 1);
        moveScroll.viewport = vr; moveScroll.content = moveContent;
        moveScroll.horizontal = false; moveScroll.movementType = ScrollRect.MovementType.Clamped; moveScroll.scrollSensitivity = 40;
        MakeButton(root.transform, "ClearSlot", "선택 슬롯 비우기", new Vector2(450, -350), new Vector2(830, 60),
            () => Act(() => growth.Equip(pokemon.id, selectedSlot, 0), "기술 슬롯을 비웠습니다."));
        levelButton = MakeButton(root.transform, "LevelUp", "", new Vector2(-680, -435), new Vector2(410, 90),
            () => Act(() => growth.LevelUp(pokemon.id), "레벨이 올랐습니다. 새로 해금된 기술을 확인하세요."), true);
        breakButton = MakeButton(root.transform, "Breakthrough", "", new Vector2(-230, -435), new Vector2(410, 90),
            () => Act(() => growth.Breakthrough(pokemon.id), "돌파 완료! 능력치가 상승했습니다."), true);
        resetButton = MakeButton(root.transform, "ResetLevel", "레벨 초기화", new Vector2(450, -435), new Vector2(830, 90), ShowResetDialog);
        message = Text(root.transform, "Message", "", new Vector2(0, -505), new Vector2(1750, 55), 25);
        BuildResetDialog();
        root.SetActive(false);
    }

    public void Show(GachaPokemon entry)
    {
        pokemon = entry; selectedSlot = 0;
        resetDialog.SetActive(false);
        portrait.sprite = pokemon.sprite; portrait.enabled = pokemon.sprite != null;
        root.transform.SetAsLastSibling(); root.SetActive(true);
        message.text = "돌파는 중복분만 소모합니다. 레벨 기술은 해금 후 직접 장착하세요.";
        Refresh();
        Canvas.ForceUpdateCanvases(); moveScroll.StopMovement(); moveScroll.verticalNormalizedPosition = 1;
    }
    public void Hide()
    {
        levelButton.GetComponent<HoldRepeatButton>().StopRepeating();
        breakButton.GetComponent<HoldRepeatButton>().StopRepeating();
        resetDialog.SetActive(false);
        root.SetActive(false);
    }
    public void RefreshIfVisible()
    {
        if (root != null && root.activeSelf) Refresh();
    }
    private void Act(Action action, string success)
    {
        try { action(); GameAudio.Play("confirm"); if (success != null) message.text = success; }
        catch (Exception error)
        {
            levelButton.GetComponent<HoldRepeatButton>().StopRepeating();
            breakButton.GetComponent<HoldRepeatButton>().StopRepeating();
            message.text = error.Message;
            Debug.LogException(error, this);
        }
        Refresh();
    }
    private void Refresh()
    {
        var record = growth.Read(pokemon.id);
        var data = growth.Catalog.Species(pokemon.id);
        var combat = growth.ReadForBattle(pokemon.id);
        title.text = $"{pokemon.displayName} · Lv.{record.level} · 돌파 {record.breakthrough}/5";
        title.fontSize = record.level > combat.level ? 36 : 46;
        if (record.level > combat.level) title.text += $" · 전투 Lv.{combat.level}";
        items.text = $"경험치 아이템 {growth.Items:N0}개 · 중복분 {Math.Max(0, growth.OwnedCount(pokemon.id) - 1)}마리\n" +
            $"현재 레벨 상한 Lv.{growth.LevelCap} · {growth.LevelCapHint}";
        stats.text = $"HP {PokemonGrowthService.Stat(data.hp, combat.level, record.breakthrough, true, grade: pokemon.grade)}\n" +
            $"공격 {PokemonGrowthService.Stat(data.attack, combat.level, record.breakthrough, grade: pokemon.grade)} / 방어 {PokemonGrowthService.Stat(data.defense, combat.level, record.breakthrough, grade: pokemon.grade)}\n" +
            $"특공 {PokemonGrowthService.Stat(data.specialAttack, combat.level, record.breakthrough, grade: pokemon.grade)} / 특방 {PokemonGrowthService.Stat(data.specialDefense, combat.level, record.breakthrough, grade: pokemon.grade)}\n" +
            $"스피드 {PokemonGrowthService.Stat(data.speed, combat.level, record.breakthrough, grade: pokemon.grade)}\n등급 보너스 +{PokemonGrowthService.GradeBonusPercent(pokemon.grade)}%\n돌파 보너스 +{record.breakthrough * 5}%";
        for (int i = 0; i < 4; i++)
        {
            string moveName = record.moves[i] == 0 ? "비어 있음" : growth.Catalog.Move(record.moves[i]).name;
            if (record.moves[i] != 0 && !growth.CanLearn(pokemon.id, record.moves[i], combat.level))
                moveName += $" (상한 잠김 → {(combat.moves[i] == 0 ? "빈 슬롯" : growth.Catalog.Move(combat.moves[i]).name)})";
            slots[i].GetComponentInChildren<TMP_Text>().fontSize = 24;
            slots[i].GetComponentInChildren<TMP_Text>().text = $"{(i == selectedSlot ? "▶ " : "")}{i + 1}. {moveName}";
            slots[i].image.color = i == selectedSlot ? new Color(0.28f, 0.43f, 0.55f) : new Color(0.15f, 0.22f, 0.32f);
        }
        foreach (Transform child in moveContent) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        var learnset = growth.Learnset(pokemon.id);
        for (int i = 0; i < learnset.Length; i++)
        {
            var learn = learnset[i]; var move = growth.Catalog.Move(learn.moveId);
            int moveId = move.id;
            bool ready = growth.Catalog.IsMoveReady(moveId);
            Button button = MakeButton(moveContent, "Move" + moveId,
                $"Lv.{learn.level} {move.name}{(ready ? "" : " · 준비 중")} · {move.category} · PP {move.pp}\n위력 {move.power} / 명중 {(move.accuracy == 0 ? "—" : move.accuracy.ToString())}",
                new Vector2(0, -45 - i * 90), new Vector2(790, 80), () => Act(() => growth.Equip(pokemon.id, selectedSlot, moveId), "기술을 장착했습니다."));
            RectTransform rect = button.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
            button.interactable = ready && combat.level >= learn.level;
        }
        moveContent.sizeDelta = new Vector2(0, Math.Max(550, learnset.Length * 90));
        levelButton.GetComponentInChildren<TMP_Text>().text = record.level >= PokemonGrowthService.MaxLevel ? "최대 레벨" :
            record.level >= growth.LevelCap ? $"레벨 상한 Lv.{growth.LevelCap}\n{growth.NextLevelUnlockStage}스테이지 클리어 필요" :
            $"레벨 +1\n경험치 {PokemonGrowthService.LevelCost(record.level)}개";
        levelButton.interactable = record.level < growth.LevelCap && growth.Items >= PokemonGrowthService.LevelCost(record.level);
        int breakCost = record.breakthrough < 5 ? PokemonGrowthService.BreakthroughCost(record.breakthrough, pokemon.grade) : 0;
        breakButton.GetComponentInChildren<TMP_Text>().text = record.breakthrough >= 5 ? "최대 돌파" : $"돌파 +1\n중복 {breakCost}마리";
        breakButton.interactable = record.breakthrough < 5 && growth.OwnedCount(pokemon.id) - 1 >= breakCost;
        resetButton.GetComponentInChildren<TMP_Text>().text = $"레벨 초기화\n경험치 {growth.ResetRefund(pokemon.id):N0}개 환급";
        resetButton.interactable = record.level > 1;
    }
    private void BuildResetDialog()
    {
        var overlay = Panel(root.transform, "ResetLevelDialog", Vector2.zero, Vector2.zero);
        resetDialog = overlay.gameObject;
        overlay.color = new Color(0, 0, 0, .85f); overlay.raycastTarget = true;
        var rect = overlay.rectTransform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        var panel = Panel(overlay.transform, "Window", Vector2.zero, new Vector2(1350, 560));
        Text(panel.transform, "Title", "포켓몬 레벨 초기화", new Vector2(0, 185), new Vector2(1200, 80), 44);
        resetDetails = Text(panel.transform, "Details", "", new Vector2(0, 40), new Vector2(1200, 190), 32);
        MakeButton(panel.transform, "Cancel", "취소", new Vector2(-310, -175), new Vector2(550, 95), () => resetDialog.SetActive(false));
        MakeButton(panel.transform, "ConfirmReset", "초기화하고 환급", new Vector2(310, -175), new Vector2(550, 95), () => {
            int refund = 0; bool succeeded = false;
            Act(() => { refund = growth.ResetLevel(pokemon.id); selectedSlot = 0; succeeded = true; }, null);
            // 실패한 경우에는 Act에서 안내한 오류를 그대로 유지합니다.
            if (succeeded)
            {
                resetDialog.SetActive(false);
                message.text = $"Lv.1로 초기화하고 경험치 {refund:N0}개를 돌려받았습니다. 돌파는 유지됩니다.";
            }
        });
        resetDialog.SetActive(false);
    }
    private void ShowResetDialog()
    {
        levelButton.GetComponent<HoldRepeatButton>().StopRepeating();
        breakButton.GetComponent<HoldRepeatButton>().StopRepeating();
        var record = growth.Read(pokemon.id);
        resetDetails.text = $"{pokemon.displayName} · Lv.{record.level} → Lv.1\n" +
            $"사용한 경험치 {growth.ResetRefund(pokemon.id):N0}개를 전부 돌려받습니다.\n" +
            "돌파는 유지되며 장착 기술은 Lv.1 기본 기술로 돌아갑니다.";
        resetDialog.SetActive(true); resetDialog.transform.SetAsLastSibling();
    }
    private Image Panel(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f); rect.anchoredPosition = pos; rect.sizeDelta = size;
        var image = obj.GetComponent<Image>(); image.color = new Color(0.065f, 0.075f, 0.12f); image.raycastTarget = false; return image;
    }
    private TMP_Text Text(Transform parent, string name, string value, Vector2 pos, Vector2 size, float fontSize)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f); rect.anchoredPosition = pos; rect.sizeDelta = size;
        var text = obj.GetComponent<TMP_Text>(); text.font = font; text.fontSize = fontSize; text.text = value; text.color = Color.white; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; return text;
    }
    private Button MakeButton(Transform parent, string name, string value, Vector2 pos, Vector2 size, Action action, bool repeat = false)
    {
        var image = Panel(parent, name, pos, size); image.color = new Color(0.15f, 0.22f, 0.32f); image.raycastTarget = true;
        Button button = repeat ? image.gameObject.AddComponent<HoldRepeatButton>() : image.gameObject.AddComponent<Button>();
        button.targetGraphic = image; GameAudio.Attach(button);
        Text(image.transform, "Label", value, Vector2.zero, size, 27);
        button.onClick.AddListener(() => action()); return button;
    }
    private void OnDestroy() { if (root != null) Destroy(root); }
}
