using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GachaController : MonoBehaviour
{
    [SerializeField] private GachaSettings settings;
    [SerializeField] private Canvas uiCanvas;
    [SerializeField] private TMP_FontAsset uiFont;
    // 이전 씬을 새 화면으로 바꾸기 전까지 사용하는 호환 참조입니다.
    [SerializeField] private Button singleButton;
    [SerializeField] private Button tenButton;
    [SerializeField] private TMP_Text currencyText;
    [SerializeField] private TMP_Text probabilityText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private TMP_Text resultListText;
    [SerializeField] private TMP_Text collectionText;
    [SerializeField] private Image resultImage;
    [SerializeField, Min(0)] private float revealDelay = 0.6f;
    [SerializeField, Min(0)] private float uniqueTypeDuration = 1.4f;
    [SerializeField, Min(0)] private float uniqueHoldDuration = 0.5f;

    [SerializeField, Min(0)] private float legendaryTypeDuration = 2.6f;
    [SerializeField, Min(0)] private float legendaryRevealDuration = 1.1f;
    [SerializeField, Min(0)] private float legendaryHoldDuration = 1.0f;
    private bool previewOnly;
    private int previewLegendaryIndex;

    private enum ScreenState { Initializing, Ready, Revealing, Summary, Collection, MainHome, Party, Missions }
    private ScreenState screenState;
    private GachaService service;
    private GachaRevealView view;
    private PokemonCollectionView collectionView;
    private PokemonStatusView statusView;
    private PokemonGrowthService growthService;
    private HomeView homeView;
    private StageMissionView missionView;
    private PartyFormationView partyView;
    private float homeRefreshElapsed;
    private Canvas collectionCanvas;
    private TMP_FontAsset collectionFont;
    private GachaPokemon[] currentResults;
    private GachaRevealSequence sequence;
    private Coroutine revealAnimation;
    private bool animating;

    private void Start()
    {
        Canvas canvas = uiCanvas != null ? uiCanvas :
            (currencyText != null ? currencyText.canvas : FindFirstObjectByType<Canvas>());
        TMP_FontAsset font = uiFont != null ? uiFont :
            (currencyText != null ? currencyText.font : TMP_Settings.defaultFontAsset);
        if (canvas == null || font == null)
        {
            Debug.LogError("뽑기 Canvas와 TMP 폰트를 확인하세요.", this);
            return;
        }
        font.isMultiAtlasTexturesEnabled = true;
        view = GetComponent<GachaRevealView>();
        if (view == null) view = gameObject.AddComponent<GachaRevealView>();
        if (!view.IsBuilt) view.Build(canvas, font);
        view.InitializeEffects();
        view.EnsureHomeNavigation();
        view.EnsureGenerationSelection(SelectGeneration);
        collectionCanvas = canvas;
        collectionFont = font;
        view.HomeButton.onClick.AddListener(GoHome);
        if (collectionText != null)
        {
            Transform parent = collectionText.transform.parent;
            if (parent != null && parent != canvas.transform) parent.gameObject.SetActive(false);
            else collectionText.gameObject.SetActive(false);
        }
        view.SingleButton.onClick.AddListener(() => StartDraw(1));
        view.TenButton.onClick.AddListener(() => StartDraw(10));
        view.NextButton.onClick.AddListener(NextResult);
        view.SkipButton.onClick.AddListener(RequestSkip);
        view.ConfirmButton.onClick.AddListener(ReturnHome);
        try
        {
            if (settings == null) throw new InvalidOperationException("뽑기 설정을 연결하세요.");
            GachaService.ValidateConfiguration(settings.rules, settings.pool);
            GachaSaveStore store = new GachaSaveStore(Path.Combine(Application.persistentDataPath, "gacha-local-v1.json"));
            service = new GachaService(settings.rules, settings.pool,
                store.LoadOrCreate(settings.rules.startingCurrency), new System.Random(), store.Save);
            growthService = new PokemonGrowthService(service, PokemonGrowthCatalog.Load());
            growthService.InitializeAfk(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            homeView = GetComponent<HomeView>();
            if (homeView == null) homeView = gameObject.AddComponent<HomeView>();
            if (!homeView.IsBuilt) homeView.Build(canvas, font);
            homeView.Connect(OpenStage, OpenCollection, OpenGacha, ClaimHomeAfk, OpenMissions, font);
            var optionsView = gameObject.AddComponent<GameOptionsView>();
            optionsView.Build(font, () => screenState == ScreenState.MainHome, false);
            homeView.SetVisible(false);
            screenState = ScreenState.Ready;
            view.ShowHome($"{service.SelectedGeneration}세대 포켓몬을 만나보세요. 천장 횟수는 세대 간 공유됩니다.");
            RefreshStatus();
            if (gameObject.scene.name == "Home") GoHome();
        }
        catch (Exception error)
        {
            view.ShowHome(error.Message);
            view.SetStatus(0, "뽑기 설정을 확인하세요.", 0, false, false);
            Debug.LogException(error, this);
        }
    }

    private void SelectGeneration(int generation)
    {
        if (service == null || screenState != ScreenState.Ready) return;
        try
        {
            service.SelectGeneration(generation);
            view.ShowHome($"{generation}세대 포켓몬만 등장합니다. 천장 횟수는 세대 간 공유됩니다.");
        }
        catch (Exception error) { view.ShowHome(error.Message); Debug.LogException(error, this); }
        RefreshStatus();
    }
    private void StartDraw(int count)
    {
        if (service == null || screenState != ScreenState.Ready || !service.CanDraw(count)) return;
        try
        {
            // 추첨/지급은 한 번만 확정하고, 공개 화면은 저장한 배열을 사용합니다.
            previewOnly = false;
            currentResults = service.Draw(count);
            sequence = new GachaRevealSequence(currentResults);
            screenState = ScreenState.Revealing;
            RefreshStatus();
            RevealCurrent();
        }
        catch (Exception error)
        {
            view.ShowHome("뽑기를 완료하지 못했습니다. " + error.Message);
            RefreshStatus();
            Debug.LogException(error, this);
        }
    }

    private void RevealCurrent()
    {
        CancelAnimation();
        int index = sequence.CurrentIndex;
        GameAudio.Play(sequence.CurrentHasCutscene ? "reveal" : "click");
        if (sequence.CurrentHasCutscene) view.ShowCutsceneType(currentResults[index], index, currentResults.Length);
        else view.ShowPokemon(currentResults[index], index, currentResults.Length);
        view.UpdateNavigation(sequence.SkipRequested, sequence.HasNext);
        view.RevealGroup.alpha = sequence.CurrentHasCutscene ? 1 : 0;
        view.RevealPortrait.localScale = Vector3.one * 0.65f;
        view.NextButton.interactable = false;
        animating = true;
        revealAnimation = StartCoroutine(AnimateReveal());
    }

    private IEnumerator AnimateReveal()
    {
        bool legendary = (int)currentResults[sequence.CurrentIndex].grade >= (int)GachaGrade.Legendary;
        float typeDuration = legendary ? legendaryTypeDuration : uniqueTypeDuration;
        float appearanceDuration = legendary ? legendaryRevealDuration : revealDelay;
        if (sequence.CurrentHasCutscene)
        {
            // 먼저 타입만 공개합니다. 이 구간은 스킵 요청으로 중단되지 않습니다.
            float typeElapsed = 0;
            while (typeElapsed < typeDuration)
            {
                typeElapsed += Time.unscaledDeltaTime;
                view.PulseCutsceneType(Mathf.Clamp01(typeElapsed / typeDuration));
                yield return null;
            }
            view.PulseCutsceneType(1);
            int index = sequence.CurrentIndex;
            view.ShowPokemon(currentResults[index], index, currentResults.Length);
            view.UpdateNavigation(sequence.SkipRequested, sequence.HasNext);
            if (legendary) view.PlayLegendaryImpact();
            view.RevealGroup.alpha = 0;
            view.RevealPortrait.localScale = Vector3.one * 0.65f;
        }
        float elapsed = 0;
        while (elapsed < appearanceDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / appearanceDuration);
            view.RevealGroup.alpha = t;
            view.RevealPortrait.localScale = Vector3.one * Mathf.Lerp(0.65f, 1f, Mathf.SmoothStep(0, 1, t));
            if (legendary) view.AnimateLegendaryArrival(t);
            yield return null;
        }
        view.RevealGroup.alpha = 1;
        view.RevealPortrait.localScale = Vector3.one;
        view.ResetPortraitPose();
        if (sequence.CurrentHasCutscene)
            yield return new WaitForSecondsRealtime(legendary ? legendaryHoldDuration : uniqueHoldDuration);
        animating = false;
        view.NextButton.interactable = true;
        revealAnimation = null;
    }

    private void NextResult()
    {
        if (screenState != ScreenState.Revealing || animating) return;
        sequence.Advance();
        if (sequence.Finished) { ShowSummary(); return; }
        RevealCurrent();
    }

    private void RequestSkip()
    {
        if (screenState != ScreenState.Revealing || sequence == null || sequence.SkipRequested) return;
        bool wasUnique = sequence.CurrentHasCutscene;
        sequence.RequestSkip();
        if (sequence.Finished) { ShowSummary(); return; }
        if (wasUnique)
        {
            // 현재 유니크의 타입/등장 연출은 그대로 끝까지 재생합니다.
            view.UpdateNavigation(true, sequence.HasNext);
            return;
        }
        RevealCurrent();
    }

    private void ShowSummary()
    {
        if (screenState != ScreenState.Revealing || currentResults == null) return;
        CancelAnimation();
        screenState = ScreenState.Summary;
        view.ShowSummary(currentResults, previewOnly);
        RefreshStatus();
    }

    private void ReturnHome()
    {
        if (screenState != ScreenState.Summary) return;
        currentResults = null;
        sequence = null;
        screenState = ScreenState.Ready;
        view.ShowHome("다음 동료를 만나보세요.");
        RefreshStatus();
    }

    private void CancelAnimation()
    {
        if (revealAnimation != null) StopCoroutine(revealAnimation);
        revealAnimation = null;
        animating = false;
    }

    private void RefreshStatus()
    {
        if (service == null) return;
        GachaSaveData state = service.State;
        int misses = state.legendaryMisses;
        view.SetGeneration(service.SelectedGeneration, screenState == ScreenState.Ready);
        string probability = $"{service.SelectedGeneration}세대 · 레어 {settings.rules.GetGradeProbability(GachaGrade.Rare, misses, state.uniqueMisses) * 100:0.##}% / " +
            $"에픽 {settings.rules.GetGradeProbability(GachaGrade.Epic, misses, state.uniqueMisses) * 100:0.##}% / " +
            $"유니크 {settings.rules.GetGradeProbability(GachaGrade.Unique, misses, state.uniqueMisses) * 100:0.##}% / " +
            $"레전드리 {settings.rules.GetGradeProbability(GachaGrade.Legendary, misses, state.uniqueMisses) * 100:0.##}%" +
            (GachaService.GradeCount > 4 ? $" / 신화 {settings.rules.GetGradeProbability((GachaGrade)4, misses, state.uniqueMisses) * 100:0.##}%" : "") + "\n" +
            $"유니크까지 {Math.Max(1, settings.rules.uniqueGuaranteedDraw - state.uniqueMisses)}회 · " +
            $"레전드리까지 {Math.Max(1, settings.rules.legendaryGuaranteedDraw - misses)}회";
        bool ready = screenState == ScreenState.Ready;
        view.HomeButton.interactable = ready;
        view.SetStatus(state.currency, probability, settings.rules.costPerDraw,
            ready && service.CanDraw(1), ready && service.CanDraw(10));
    }

    public void PreviewLegendaryCutscene()
    {
        if (screenState != ScreenState.Ready || settings == null) return;
        var candidates = new System.Collections.Generic.List<GachaPokemon>();
        foreach (GachaPokemon pokemon in settings.pool)
            if ((int)pokemon.grade >= (int)GachaGrade.Legendary && PokemonGenerationCatalog.GenerationOf(pokemon.id) == service.SelectedGeneration) candidates.Add(pokemon);
        if (candidates.Count == 0) return;
        previewOnly = true;
        currentResults = new[] { candidates[previewLegendaryIndex++ % candidates.Count] };
        sequence = new GachaRevealSequence(currentResults);
        screenState = ScreenState.Revealing;
        RefreshStatus();
        RevealCurrent();
    }

    private void OpenCollection()
    {
        if (service == null || screenState != ScreenState.MainHome) return;
        try
        {
            if (collectionView == null)
            {
                collectionView = gameObject.AddComponent<PokemonCollectionView>();
                collectionView.Build(collectionCanvas, collectionFont, CloseCollection, OpenStatus);
            }
            collectionView.Show(settings.pool, service.State);
            screenState = ScreenState.Collection;
            RefreshStatus();
        }
        catch (Exception error)
        {
            if (collectionView != null) Destroy(collectionView);
            collectionView = null;
            GoHome();
            homeView.SetMessage("박스를 열지 못했습니다. Console을 확인하세요.");
            Debug.LogException(error, this);
        }
    }

    private void CloseCollection()
    {
        if (screenState != ScreenState.Collection) return;
        collectionView.Hide();
        GoHome();
    }

    private void OpenStatus(string id)
    {
        if (screenState != ScreenState.Collection || growthService.OwnedCount(id) == 0) return;
        GachaPokemon pokemon = Array.Find(settings.pool, entry => entry.id == id);
        if (pokemon == null) return;
        if (statusView == null)
        {
            statusView = gameObject.AddComponent<PokemonStatusView>();
            statusView.Build(collectionCanvas, collectionFont, growthService, () => {
                statusView.Hide();
                collectionView.Show(settings.pool, service.State);
            });
        }
        statusView.Show(pokemon);
    }

    public void AddTestGrowthItems()
    {
        if (growthService != null) growthService.AddItems(100);
        statusView?.RefreshIfVisible();
    }

    // 나중에 스테이지 승리 처리에서 호출할 보상 연결 지점입니다.
    public void RecordStageClear(int stage)
    {
        if (growthService != null)
            growthService.RecordStageClear(stage, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }

    public void AddTestCurrency()
    {
        if (service == null || (screenState != ScreenState.Ready && screenState != ScreenState.MainHome)) return;
        try { service.AddCurrency(100); RefreshStatus(); }
        catch (Exception error) { Debug.LogException(error, this); }
    }

    private void GoHome()
    {
        if (service == null) return;
        if (gameObject.scene.name != "Home")
        {
            if (Application.CanStreamedLevelBeLoaded("Home")) SceneManager.LoadScene("Home");
            else Debug.LogError("Game > 홈화면 만들기 또는 열기를 먼저 실행하세요.", this);
            return;
        }
        CancelAnimation();
        view.SetVisible(false);
        missionView?.Hide();
        homeView.SetVisible(true);
        screenState = ScreenState.MainHome;
        homeView.Refresh(service.State, growthService, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        RefreshStatus();
    }
    private void OpenMissions()
    {
        if (screenState != ScreenState.MainHome) return;
        if (missionView == null)
        {
            missionView = gameObject.AddComponent<StageMissionView>();
            missionView.Build(collectionCanvas, collectionFont, new StageMissionService(service), GoHome);
        }
        homeView.SetVisible(false);
        screenState = ScreenState.Missions;
        missionView.Show();
    }
    private void OpenGacha()
    {
        if (screenState != ScreenState.MainHome) return;
        homeView.SetVisible(false);
        view.SetVisible(true);
        view.ShowHome($"{service.SelectedGeneration}세대 포켓몬을 만나보세요. 천장 횟수는 세대 간 공유됩니다.");
        screenState = ScreenState.Ready;
        RefreshStatus();
    }
    private void OpenStage()
    {
        if (screenState != ScreenState.MainHome) return;
        if (partyView == null)
        {
            partyView = gameObject.AddComponent<PartyFormationView>();
            partyView.Build(collectionCanvas, collectionFont, settings, service, growthService,
                () => { partyView.Hide(); GoHome(); }, CompleteParty);
        }
        partyView.Show();
        screenState = ScreenState.Party;
    }
    private void CompleteParty(System.Collections.Generic.List<string> ids)
    {
        if (screenState != ScreenState.Party) return;
        try
        {
            if (!Application.CanStreamedLevelBeLoaded("Battle"))
                throw new InvalidOperationException("Battle 씬이 빌드 목록에 없습니다. 홈 씬 메뉴를 다시 실행하세요.");
            PartyFormation.Validate(ids, settings.pool, service.State);
            var request = StageBattleRequest.Create(settings, service.State, growthService, ids);
            service.UpdateGrowth(next => next.party = new System.Collections.Generic.List<string>(ids));
            StageBattleRequest.Pending = request;
            SceneManager.LoadScene("Battle");
        }
        catch (Exception error) { partyView.SetMessage(error.Message); Debug.LogException(error, this); }
    }
    private void ClaimHomeAfk()
    {
        if (screenState != ScreenState.MainHome) return;
        try
        {
            int beforeBalls = service.State.currency;
            int count = growthService.ClaimAfk(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            int balls = service.State.currency - beforeBalls;
            homeView.SetMessage($"경험치 아이템 {count:N0}개 · 몬스터볼 {balls:N0}개를 받았습니다.");
            homeView.Refresh(service.State, growthService, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }
        catch (Exception error) { homeView.SetMessage(error.Message); Debug.LogException(error, this); }
    }
    private void Update()
    {
        if (screenState != ScreenState.MainHome || homeView == null) return;
        homeRefreshElapsed += Time.unscaledDeltaTime;
        if (homeRefreshElapsed < 1) return;
        homeRefreshElapsed = 0;
        homeView.Refresh(service.State, growthService, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }
}
