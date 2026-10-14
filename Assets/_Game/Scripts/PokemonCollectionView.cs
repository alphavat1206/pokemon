using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PokemonCollectionView : MonoBehaviour
{
    private GameObject root;
    private TMP_FontAsset font;
    private Material grayscale;
    private TMP_Text counter;
    private TMP_Text detailName;
    private TMP_Text detailInfo;
    private Image detailPortrait;
    private RectTransform content;
    private ScrollRect scroll;
    private readonly List<GameObject> cardObjects = new List<GameObject>();
    private readonly List<Outline> cardOutlines = new List<Outline>();
    private List<PokemonCollectionModel.Entry> entries;
    private Action<string> onStatus;
    private Button statusButton;
    private string selectedId;

    public void Build(Canvas canvas, TMP_FontAsset fontAsset, Action onClose, Action<string> openStatus)
    {
        if (root != null) return;
        font = fontAsset;
        onStatus = openStatus;
        Shader shader = Resources.Load<Shader>("GachaUI/CollectionGrayscale");
        if (shader == null) throw new InvalidOperationException("도감 흑백 셰이더를 찾을 수 없습니다.");
        grayscale = new Material(shader);
        root = Box(canvas.transform, "PokemonCollection", Vector2.zero, Vector2.zero,
            new Color(0.055f, 0.065f, 0.105f)).gameObject;
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().raycastTarget = true;
        Label(root.transform, "Title", "포켓몬 박스", new Vector2(-530, 460), new Vector2(700, 70), 52);
        counter = Label(root.transform, "Counter", "", new Vector2(-530, 385), new Vector2(700, 70), 30);
        Label(root.transform, "Order", "보유 우선 · 등급순 · 도감순", new Vector2(-530, -465), new Vector2(1000, 60), 26);
        Button close = MakeButton(root.transform, "Close", "돌아가기", new Vector2(715, 465), new Vector2(320, 70));
        close.onClick.AddListener(() => onClose());

        Image list = Box(root.transform, "ScrollArea", new Vector2(-300, -25), new Vector2(1200, 790), new Color(0.08f, 0.09f, 0.14f));
        list.raycastTarget = true;
        scroll = list.gameObject.AddComponent<ScrollRect>();
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(list.transform, false);
        Stretch(viewport.GetComponent<RectTransform>());
        viewport.GetComponent<Image>().color = Color.clear;
        GameObject gridObject = new GameObject("Cards", typeof(RectTransform));
        gridObject.transform.SetParent(viewport.transform, false);
        content = gridObject.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        var grid = gridObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(180, 230);
        grid.spacing = new Vector2(15, 15);
        grid.padding = new RectOffset(20, 20, 20, 20);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 6;
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40;

        Image detail = Box(root.transform, "Detail", new Vector2(615, -25), new Vector2(550, 790), new Color(0.12f, 0.12f, 0.19f));
        detailPortrait = Box(detail.transform, "Portrait", new Vector2(0, 120), new Vector2(430, 430), Color.white);
        detailPortrait.preserveAspect = true;
        detailName = Label(detail.transform, "Name", "", new Vector2(0, -135), new Vector2(500, 80), 46);
        detailInfo = Label(detail.transform, "Info", "포켓몬을 선택하세요.", new Vector2(0, -260), new Vector2(500, 180), 30);
        statusButton = MakeButton(detail.transform, "Status", "스테이터스 · 성장 / 기술", new Vector2(0, -350), new Vector2(500, 60));
        statusButton.onClick.AddListener(() => onStatus(selectedId));
        root.SetActive(false);
    }

    public void Show(GachaPokemon[] pool, GachaSaveData state)
    {
        entries = PokemonCollectionModel.Build(pool, state);
        foreach (GameObject card in cardObjects)
        {
            card.SetActive(false);
            Destroy(card);
        }
        cardObjects.Clear();
        cardOutlines.Clear();
        int ownedSpecies = 0;
        long totalOwned = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (entry.IsOwned) { ownedSpecies++; totalOwned += entry.Count; }
            Button card = MakeButton(content, "Pokemon_" + entry.Pokemon.id, "", Vector2.zero, new Vector2(180, 230));
            card.image.color = entry.IsOwned ? new Color(0.16f, 0.17f, 0.25f) : new Color(0.09f, 0.10f, 0.14f);
            // 빈 버튼 라벨을 숨기고 카드 전용 텍스트를 배치합니다.
            card.GetComponentInChildren<TMP_Text>().gameObject.SetActive(false);
            Label(card.transform, "Number", $"No.{entry.PokedexNumber:000}", new Vector2(0, 95), new Vector2(160, 30), 22).color = new Color(0.65f, 0.68f, 0.75f);
            Image image = Box(card.transform, "Sprite", new Vector2(0, 18), new Vector2(150, 150), Color.white);
            ApplyPortrait(image, entry);
            TMP_Text name = Label(card.transform, "Name", entry.Pokemon.displayName, new Vector2(0, -60), new Vector2(174, 40), 25);
            name.color = entry.IsOwned ? Color.white : new Color(0.6f, 0.62f, 0.68f);
            TMP_Text status = Label(card.transform, "Status", entry.IsOwned ? $"{GachaService.GradeName(entry.Pokemon.grade)} · {entry.Count}마리" : "미보유",
                new Vector2(0, -95), new Vector2(174, 35), 22);
            status.color = entry.IsOwned ? GachaRevealView.GradeColor(entry.Pokemon.grade) : new Color(0.45f, 0.48f, 0.55f);
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3, -3);
            outline.enabled = false;
            cardOutlines.Add(outline);
            cardObjects.Add(card.gameObject);
            int selectedIndex = i;
            card.onClick.AddListener(() => Select(selectedIndex));
        }
        int rows = (entries.Count + 5) / 6;
        content.sizeDelta = new Vector2(0, Math.Max(790, 40 + rows * 230 + Math.Max(0, rows - 1) * 15));
        content.anchoredPosition = Vector2.zero;
        counter.text = $"보유 {ownedSpecies} / {entries.Count}종 · 총 {totalOwned:N0}마리";
        root.transform.SetAsLastSibling();
        root.SetActive(true);
        Canvas.ForceUpdateCanvases();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1;
        if (entries.Count > 0) Select(0);
    }

    private void Select(int index)
    {
        var entry = entries[index];
        selectedId = entry.Pokemon.id;
        statusButton.interactable = entry.IsOwned;
        for (int i = 0; i < cardOutlines.Count; i++)
        {
            cardOutlines[i].enabled = i == index;
            cardOutlines[i].effectColor = GachaRevealView.GradeColor(entry.Pokemon.grade);
        }
        ApplyPortrait(detailPortrait, entry);
        detailName.text = entry.Pokemon.displayName;
        detailName.color = entry.IsOwned ? Color.white : new Color(0.6f, 0.62f, 0.68f);
        detailInfo.text = $"No.{entry.PokedexNumber:000} · {GachaService.GradeName(entry.Pokemon.grade)}\n" +
            $"대표 타입: {entry.Pokemon.TypeName}\n" + (entry.IsOwned ? $"보유 수: {entry.Count}마리" : "아직 얻지 못한 포켓몬입니다.");
    }

    private void ApplyPortrait(Image image, PokemonCollectionModel.Entry entry)
    {
        image.sprite = entry.Pokemon.sprite;
        image.preserveAspect = true;
        image.enabled = image.sprite != null;
        image.material = entry.IsOwned ? null : grayscale;
        image.color = entry.IsOwned ? Color.white : new Color(1, 1, 1, 0.32f);
    }

    public void Hide() => root.SetActive(false);

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private Image Box(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private TMP_Text Label(Transform parent, string name, string text, Vector2 position, Vector2 size, float fontSize)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        TMP_Text label = obj.GetComponent<TMP_Text>();
        label.font = font;
        label.fontSize = fontSize;
        label.text = text;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        Image image = Box(parent, name, position, size, new Color(0.19f, 0.3f, 0.43f));
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image; GameAudio.Attach(button);
        Label(image.transform, "Label", label, Vector2.zero, size, 30);
        return button;
    }

    private void OnDestroy()
    {
        if (grayscale != null) Destroy(grayscale);
        if (root != null) Destroy(root);
    }
}
