using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 편집 상태에서도 저장되는 뽑기 화면과 타입 마크 공개를 구성합니다.
public class GachaRevealView : MonoBehaviour
{
    [field: SerializeField] public Button SingleButton { get; private set; }
    [field: SerializeField] public Button TenButton { get; private set; }
    [field: SerializeField] public Button NextButton { get; private set; }
    [field: SerializeField] public Button SkipButton { get; private set; }
    [field: SerializeField] public Button ConfirmButton { get; private set; }
    [field: SerializeField] public Button CollectionButton { get; private set; }
    [field: SerializeField] public Button HomeButton { get; private set; }
    [field: SerializeField] public CanvasGroup RevealGroup { get; private set; }
    [field: SerializeField] public RectTransform RevealPortrait { get; private set; }

    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject home;
    [SerializeField] private GameObject reveal;
    [SerializeField] private GameObject summary;
    [SerializeField] private TMP_Text currencyText;
    [SerializeField] private TMP_Text probabilityText;
    [SerializeField] private TMP_Text homeMessage;
    [SerializeField] private TMP_Text pokemonText;
    [SerializeField] private TMP_Text gradeText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text summaryText;
    [SerializeField] private Image portrait;
    [SerializeField] private Image glow;
    [SerializeField] private Transform cards;
    [SerializeField] private Image typeRevealImage;
    private readonly Dictionary<MoveType, Sprite> typeIcons = new Dictionary<MoveType, Sprite>();
    public bool IsBuilt => root != null && home != null && SingleButton != null && typeRevealImage != null;
    private GachaUniqueEffects uniqueEffects;
    private Button[] generationButtons;
    public void EnsureGenerationSelection(System.Action<int> select)
    {
        if (generationButtons != null) return;
        generationButtons = new Button[2];
        for (int i = 0; i < 2; i++)
        {
            int generation = i + 1;
            var button = Button(home.transform, "Generation" + generation, generation + "세대", new Vector2((i == 0 ? -260 : 260), 180), new Vector2(470, 75));
            button.onClick.AddListener(() => select(generation));
            generationButtons[i] = button;
        }
    }
    public void SetGeneration(int generation, bool interactable)
    {
        if (generationButtons == null) return;
        for (int i = 0; i < generationButtons.Length; i++)
        {
            var button = generationButtons[i];
            button.interactable = interactable;
            button.image.color = i + 1 == generation ? new Color(.16f, .48f, .46f) : new Color(.17f, .24f, .34f);
            button.GetComponentInChildren<TMP_Text>().text = (i + 1 == generation ? "▶ " : "") + (i + 1) + "세대";
        }
        probabilityText.fontSize = 28;
    }

    public void Build(Canvas canvas, TMP_FontAsset fontAsset)
    {
        font = fontAsset;
        root = new GameObject("GachaFlowView", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvas.transform, false);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Image backdrop = root.GetComponent<Image>();
        backdrop.color = new Color(0.065f, 0.07f, 0.12f);
        backdrop.raycastTarget = true;

        Label(root.transform, "Title", "포켓몬 뽑기", new Vector2(0, 450), new Vector2(1300, 80), 56);
        currencyText = Label(root.transform, "Currency", "", new Vector2(-650, 455), new Vector2(500, 70), 32);
        if (Application.isPlaying) InitializeEffects();

        home = Group(root.transform, "Home");
        probabilityText = Label(home.transform, "Probability", "", new Vector2(0, 295), new Vector2(1650, 130), 34);
        Label(home.transform, "HomeTitle", "새로운 포켓몬을 만나보세요", new Vector2(0, 50), new Vector2(1500, 120), 64);
        homeMessage = Label(home.transform, "Message", "", new Vector2(0, -210), new Vector2(1600, 100), 36);
        SingleButton = Button(home.transform, "DrawOne", "1회 뽑기", new Vector2(-260, -420), new Vector2(470, 100));
        TenButton = Button(home.transform, "DrawTen", "10회 뽑기", new Vector2(260, -420), new Vector2(470, 100));
        EnsureHomeNavigation();

        reveal = Group(root.transform, "IndividualReveal");
        RevealGroup = reveal.AddComponent<CanvasGroup>();
        glow = Panel(reveal.transform, "GradeBackdrop", Vector2.zero, new Vector2(800, 650), Color.clear);
        gradeText = Label(reveal.transform, "Grade", "", new Vector2(0, 320), new Vector2(1000, 70), 44);
        portrait = Panel(reveal.transform, "PokemonImage", new Vector2(0, 35), new Vector2(480, 480), Color.white);
        portrait.preserveAspect = true;
        RevealPortrait = portrait.rectTransform;
        typeRevealImage = Panel(reveal.transform, "TypeMark", new Vector2(0, 35), new Vector2(320, 320), Color.white);
        typeRevealImage.preserveAspect = true;
        typeRevealImage.gameObject.SetActive(false);
        pokemonText = Label(reveal.transform, "PokemonName", "", new Vector2(0, -270), new Vector2(1200, 100), 64);
        progressText = Label(reveal.transform, "Progress", "", new Vector2(0, -360), new Vector2(1000, 60), 32);
        NextButton = Button(reveal.transform, "Next", "다음", new Vector2(550, -430), new Vector2(400, 90));

        SkipButton = Button(root.transform, "Skip", "모두 보기", new Vector2(745, 450), new Vector2(280, 70));

        summary = Group(root.transform, "Summary");
        summaryText = Label(summary.transform, "SummaryTitle", "", new Vector2(0, 325), new Vector2(1700, 120), 40);
        cards = Group(summary.transform, "ResultCards").transform;
        ConfirmButton = Button(summary.transform, "Confirm", "확인", new Vector2(0, -430), new Vector2(440, 90));
        ShowHome("뽑기 횟수를 선택하세요.");
    }

    public void ShowHome(string message)
    {
        uniqueEffects?.StopEffect();
        home.SetActive(true);
        reveal.SetActive(false);
        summary.SetActive(false);
        SkipButton.gameObject.SetActive(false);
        homeMessage.text = message;
    }

    public void EnsureHomeNavigation()
    {
        // 구형 씬에 남은 박스 버튼은 제거합니다.
        if (CollectionButton != null)
        {
            CollectionButton.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(CollectionButton.gameObject);
            else DestroyImmediate(CollectionButton.gameObject);
            CollectionButton = null;
        }
        if (HomeButton == null)
            HomeButton = Button(home.transform, "BackToHome", "홈으로", new Vector2(0, -305), new Vector2(470, 75));
    }
    public void SetVisible(bool visible) => root.SetActive(visible);

    public void ShowPokemon(GachaPokemon pokemon, int index, int total)
    {
        home.SetActive(false);
        reveal.SetActive(true);
        summary.SetActive(false);
        SkipButton.gameObject.SetActive(total > 1);
        Color color = GradeColor(pokemon.grade);
        gradeText.text = GachaService.GradeName(pokemon.grade);
        gradeText.color = color;
        pokemonText.text = pokemon.displayName;
        glow.color = new Color(color.r, color.g, color.b, 0.16f);
        portrait.sprite = pokemon.sprite;
        portrait.enabled = pokemon.sprite != null;
        typeRevealImage.gameObject.SetActive(false);
        if (GachaRevealSequence.IsCutsceneGrade(pokemon.grade)) uniqueEffects.Begin(pokemon.type, (int)pokemon.grade >= (int)GachaGrade.Legendary);
        else uniqueEffects?.StopEffect();
        progressText.text = $"{index + 1} / {total}";
        NextButton.GetComponentInChildren<TMP_Text>().text = index + 1 == total ? "결과 보기" : "다음";
    }

    public void ShowSummary(GachaPokemon[] results, bool previewOnly = false)
    {
        uniqueEffects?.StopEffect();
        home.SetActive(false);
        reveal.SetActive(false);
        summary.SetActive(true);
        SkipButton.gameObject.SetActive(false);
        foreach (Transform child in cards)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        int[] gradeCounts = new int[GachaService.GradeCount];
        for (int i = 0; i < results.Length; i++)
        {
            GachaPokemon pokemon = results[i];
            gradeCounts[(int)pokemon.grade]++;
            Vector2 position = results.Length == 1 ? new Vector2(0, 10) :
                new Vector2((i % 5 - 2) * 330, 140 - (i / 5) * 280);
            Image card = Panel(cards, "Result_" + i, position, new Vector2(300, 250), new Color(0.15f, 0.14f, 0.22f));
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = GradeColor(pokemon.grade);
            outline.effectDistance = new Vector2(3, -3);
            Label(card.transform, "Grade", GachaService.GradeName(pokemon.grade), new Vector2(0, 95), new Vector2(280, 45), 28).color = GradeColor(pokemon.grade);
            Image image = Panel(card.transform, "Image", new Vector2(0, 5), new Vector2(150, 150), Color.white);
            image.sprite = pokemon.sprite;
            image.enabled = pokemon.sprite != null;
            image.preserveAspect = true;
            Label(card.transform, "Name", pokemon.displayName, new Vector2(0, -95), new Vector2(280, 50), 30);
        }
        summaryText.text = (previewOnly ? "연출 미리보기 · 포켓몬 지급 없음" : $"획득 결과 · {results.Length}마리") +
            $"\n레어 {gradeCounts[0]} / 에픽 {gradeCounts[1]} / 유니크 {gradeCounts[2]} / 레전드리 {gradeCounts[3]}" +
            (gradeCounts.Length > 4 ? $" / 신화 {gradeCounts[4]}" : "");
    }

    public void ShowCutsceneType(GachaPokemon pokemon, int index, int total)
    {
        ShowPokemon(pokemon, index, total);
        // 타입 공개 단계에서는 이름과 포켓몬 그림을 모두 숨깁니다.
        portrait.enabled = false;
        pokemonText.text = "";
        typeRevealImage.sprite = LoadTypeIcon(pokemon.type);
        typeRevealImage.enabled = typeRevealImage.sprite != null;
        typeRevealImage.color = Color.white;
        typeRevealImage.gameObject.SetActive(true);
        RevealGroup.alpha = 1;
        PulseCutsceneType(0);
    }

    public void PulseCutsceneType(float progress)
    {
        uniqueEffects.SetPulse(progress);
        typeRevealImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.12f, Mathf.SmoothStep(0, 1, progress));
    }

    public void PlayLegendaryImpact() => uniqueEffects.PlayImpact();

    public void AnimateLegendaryArrival(float progress)
    {
        float fade = 1 - Mathf.Clamp01(progress);
        RevealPortrait.anchoredPosition = new Vector2(
            Mathf.Sin(progress * 38) * 14 * fade, 35 + Mathf.Cos(progress * 31) * 8 * fade);
        RevealPortrait.localScale = Vector3.one * (1 + Mathf.Sin(progress * Mathf.PI) * 0.18f);
    }

    public void ResetPortraitPose()
    {
        RevealPortrait.anchoredPosition = new Vector2(0, 35);
    }

    public void UpdateNavigation(bool skipRequested, bool hasNext)
    {
        SkipButton.interactable = !skipRequested;
        SkipButton.GetComponentInChildren<TMP_Text>(true).text = "모두 보기";
        if (skipRequested) SkipButton.gameObject.SetActive(false);
        NextButton.GetComponentInChildren<TMP_Text>().text = hasNext
            ? (skipRequested ? "다음 특별 연출" : "다음") : "결과 보기";
    }

    public void SetStatus(int currency, string probability, int cost, bool canSingle, bool canTen)
    {
        currencyText.text = $"몬스터볼 {currency:N0}개";
        probabilityText.text = probability;
        SingleButton.GetComponentInChildren<TMP_Text>().text = $"1회 뽑기\n몬스터볼 {cost:N0}개";
        TenButton.GetComponentInChildren<TMP_Text>().text = $"10회 뽑기\n몬스터볼 {(long)cost * 10:N0}개";
        SingleButton.interactable = canSingle;
        TenButton.interactable = canTen;
    }

    public static Color GradeColor(GachaGrade grade)
    {
        return
            grade == GachaGrade.Mythic ? new Color(1f, 0.4f, 0.7f) :
            grade == GachaGrade.Legendary ? new Color(1f, 0.42f, 0.18f) :
            grade == GachaGrade.Unique ? new Color(1f, 0.79f, 0.28f) :
            grade == GachaGrade.Epic ? new Color(0.7f, 0.45f, 1f) : new Color(0.4f, 0.78f, 1f);
    }

    private GameObject Group(Transform parent, string name)
    {
        GameObject group = new GameObject(name, typeof(RectTransform));
        group.transform.SetParent(parent, false);
        RectTransform rect = group.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return group;
    }

    private Image Panel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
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

    private TMP_Text Label(Transform parent, string name, string content, Vector2 position, Vector2 size, float fontSize)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        TMP_Text text = obj.GetComponent<TMP_Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.text = content;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private Button Button(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        Image image = Panel(parent, name, position, size, new Color(0.19f, 0.3f, 0.43f));
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image; GameAudio.Attach(button);
        Label(image.transform, "Label", label, Vector2.zero, size - new Vector2(20, 10), 34);
        return button;
    }

    public void InitializeEffects()
    {
        // 빛과 별은 실행할 때만 생성하여 씬에 임시 Sprite가 저장되지 않게 합니다.
        if (uniqueEffects != null) return;
        uniqueEffects = GetComponent<GachaUniqueEffects>();
        if (uniqueEffects == null) uniqueEffects = gameObject.AddComponent<GachaUniqueEffects>();
        uniqueEffects.Build(root.transform);
    }

    private Sprite LoadTypeIcon(MoveType type)
    {
        // 같은 타입이 다시 나와도 기존 Sprite를 재사용합니다.
        if (typeIcons.TryGetValue(type, out Sprite cached)) return cached;
        string path = "GachaTypes/" + type.ToString().ToLowerInvariant();
        Texture2D texture = Resources.Load<Texture2D>(path);
        if (texture == null)
        {
            Debug.LogError("타입 마크 파일을 찾을 수 없습니다: " + path, this);
            return null;
        }
        Sprite icon = Sprite.Create(texture,
            new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        typeIcons.Add(type, icon);
        return icon;
    }

    private void OnDestroy()
    {
        foreach (Sprite icon in typeIcons.Values)
            if (icon != null) Destroy(icon);
        // 편집기에서 컴포넌트만 지워도 저장된 화면은 남겨 둡니다.
        if (Application.isPlaying && root != null) Destroy(root);
    }
}

