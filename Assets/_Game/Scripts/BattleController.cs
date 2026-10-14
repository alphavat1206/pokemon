using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class BattleController : MonoBehaviour
{
    private enum BattleState
    {
        Initializing,
        SelectingMove,
        ResolvingTurn,
        Finished
    }

    [Header("UI")]
    [SerializeField] private TMP_Text playerHPText;
    [SerializeField] private TMP_Text enemyHPText;
    [SerializeField] private TMP_Text battleMessageText;
    [SerializeField] private Button[] moveButtons = new Button[4];
    [SerializeField] private BattleCommandMenu battleMenu;

    [Header("배틀 시작 연출")]
    [SerializeField] private BattleIntro battleIntro;

    [Header("Player Stats")]
    [SerializeField, Min(1)] private int playerMaxHP = 100;
    [SerializeField, Min(1)] private int playerAttack = 40;
    [SerializeField, Min(1)] private int playerDefense = 40;
    [SerializeField, Min(1)] private int playerSpecialAttack = 60;
    [SerializeField, Min(1)] private int playerSpecialDefense = 40;
    [SerializeField, Min(1)] private int playerSpeed = 50;

    [Header("Enemy Stats")]
    [SerializeField, Min(1)] private int enemyMaxHP = 100;
    [SerializeField, Min(1)] private int enemyAttack = 40;
    [SerializeField, Min(1)] private int enemyDefense = 40;
    [SerializeField, Min(1)] private int enemySpecialAttack = 40;
    [SerializeField, Min(1)] private int enemySpecialDefense = 40;
    [SerializeField, Min(1)] private int enemySpeed = 40;

    [Header("HP Bars")]
    [SerializeField] private Image playerHPFill;
    [SerializeField] private Image enemyHPFill;

    [Header("HP Bar Sprites")]
    [SerializeField] private Sprite hpHighSprite;
    [SerializeField] private Sprite hpMediumSprite;
    [SerializeField] private Sprite hpLowSprite;

    [Header("Moves")]
    [SerializeField] private MoveData[] playerMoves = new MoveData[4];
    [SerializeField] private MoveData[] enemyMoves = new MoveData[4];

    [Header("Presentation")]
    [SerializeField, Min(0)] private float actionDelay = 1.2f;

    [Header("Move Details UI")]
    [SerializeField] private TMP_Text moveTypeText;
    [SerializeField] private TMP_Text moveCategoryText;
    [SerializeField] private TMP_Text movePPText;
    [SerializeField] private TMP_Text movePowerText;
    [SerializeField] private TMP_Text moveAccuracyText;

    private int previewMoveIndex = 0;

    private MoveSlot[] playerSlots;
    private MoveSlot[] enemySlots;

    private int playerHP;
    private int enemyHP;

    private BattleState state = BattleState.Initializing;
    private StageBattleRequest stageRequest;
    private bool stageRewardHandled;
    private int partyMemberIndex;
    private int[] partyHPs, partyMaxHPs;
    private MoveSlot[][] partyMoveSlots;
    private BattlePartyView partyView;
    private BattleResultView resultView;
    private BattleInfoHud infoHud;
    private BattleActionEffects actionEffects;
    private bool changingStage;
    private BattleTechniqueEngine techniques;
    private BattleFighter[] partyFighters;
    private BattleFighter enemyFighter;
    private BattleFighter[] enemyFighters;
    private int enemyIndex;
    private TMP_Text stageLabel;
    private bool interruptedBySwitch;
    private bool choosingBatonMember;
    private int batonMember = -1;
    private MoveSlot plannedEnemySlot, plannedPlayerSlot;
    private bool enemyActedThisTurn, playerActedThisTurn;
    private readonly List<MoveData> runtimeMoves = new List<MoveData>();
    public bool CanChooseCommand => state == BattleState.SelectingMove;

    private void Start()
    {
        stageRequest = StageBattleRequest.Pending;
        StageBattleRequest.Pending = null;
        if (!ValidateSetup())
        {
            SetAllButtons(false);
            enabled = false;
            Debug.LogError("Check battle UI and move settings.", this);
            return;
        }

        if (stageRequest != null) ConfigureStage();

        playerHP = playerMaxHP;
        enemyHP = enemyMaxHP;

        playerSlots = stageRequest != null ? partyMoveSlots[0] : CreateSlots(playerMoves);
        enemySlots = CreateSlots(enemyMoves);
        if (stageRequest != null)
        {
            InitializeTechniques();
            infoHud = gameObject.AddComponent<BattleInfoHud>();
            var playerPanel = playerHPText.transform.parent as RectTransform;
            var enemyPanel = enemyHPText.transform.parent as RectTransform;
            infoHud.Build(playerPanel, enemyPanel, battleMessageText.font);
        }

        for (int i = 0; i < moveButtons.Length; i++)
        {
            int moveIndex = i;

            moveButtons[i].onClick.AddListener(
                () => OnMoveSelected(moveIndex));
        }

        actionEffects = gameObject.AddComponent<BattleActionEffects>();
        actionEffects.Bind(battleMessageText.canvas);
        var optionsView = gameObject.AddComponent<GameOptionsView>();
        optionsView.Build(battleMessageText.font, () => CanChooseCommand, true);
        UpdateHPUI();
        SetAllButtons(false);

        if (battleMenu != null)
            battleMenu.HideMenus();

        StartCoroutine(BeginBattleAfterIntro());
    }

    private void ConfigureStage()
    {
        var member = stageRequest.Members[0];
        var growth = stageRequest.Growth[0];
        var data = stageRequest.Catalog.Species(member.id);
        playerMaxHP = PokemonGrowthService.Stat(data.hp, growth.level, growth.breakthrough, true, grade: member.grade);
        playerAttack = PokemonGrowthService.Stat(data.attack, growth.level, growth.breakthrough, grade: member.grade);
        playerDefense = PokemonGrowthService.Stat(data.defense, growth.level, growth.breakthrough, grade: member.grade);
        playerSpecialAttack = PokemonGrowthService.Stat(data.specialAttack, growth.level, growth.breakthrough, grade: member.grade);
        playerSpecialDefense = PokemonGrowthService.Stat(data.specialDefense, growth.level, growth.breakthrough, grade: member.grade);
        playerSpeed = PokemonGrowthService.Stat(data.speed, growth.level, growth.breakthrough, grade: member.grade);
        var enemyData = stageRequest.Catalog.Species(stageRequest.Enemy.id);
        StageEnemy enemySpec = stageRequest.Enemies[0];
        int enemyLevel = enemySpec.Level;
        enemyMaxHP = StageDesign.Scale(PokemonGrowthService.Stat(enemyData.hp, enemyLevel, enemySpec.Breakthrough, true, grade: stageRequest.Enemy.grade), enemySpec);
        enemyAttack = StageDesign.Scale(PokemonGrowthService.Stat(enemyData.attack, enemyLevel, enemySpec.Breakthrough, grade: stageRequest.Enemy.grade), enemySpec);
        enemyDefense = StageDesign.Scale(PokemonGrowthService.Stat(enemyData.defense, enemyLevel, enemySpec.Breakthrough, grade: stageRequest.Enemy.grade), enemySpec);
        enemySpecialAttack = StageDesign.Scale(PokemonGrowthService.Stat(enemyData.specialAttack, enemyLevel, enemySpec.Breakthrough, grade: stageRequest.Enemy.grade), enemySpec);
        enemySpecialDefense = StageDesign.Scale(PokemonGrowthService.Stat(enemyData.specialDefense, enemyLevel, enemySpec.Breakthrough, grade: stageRequest.Enemy.grade), enemySpec);
        enemySpeed = StageDesign.Scale(PokemonGrowthService.Stat(enemyData.speed, enemyLevel, enemySpec.Breakthrough, grade: stageRequest.Enemy.grade), enemySpec);
        partyHPs = new int[stageRequest.Members.Count];
        partyMaxHPs = new int[partyHPs.Length];
        partyMoveSlots = new MoveSlot[partyHPs.Length][];
        for (int i = 0; i < partyHPs.Length; i++)
        {
            var record = stageRequest.Growth[i];
            var species = stageRequest.Catalog.Species(stageRequest.Members[i].id);
            partyHPs[i] = partyMaxHPs[i] = PokemonGrowthService.Stat(species.hp, record.level, record.breakthrough, true, grade: stageRequest.Members[i].grade);
            partyMoveSlots[i] = CreateSlots(BattleMoveFactory.Create(stageRequest.Catalog, record, partyMaxHPs[i], runtimeMoves));
        }
        playerMoves = System.Array.ConvertAll(partyMoveSlots[0], slot => slot.Data);
        enemyMoves = BattleMoveFactory.Create(stageRequest.Catalog,
            BattleMoveFactory.EnemyRecord(enemyData, enemyLevel, stageRequest.Catalog), enemyMaxHP, runtimeMoves);
        if (battleIntro != null) battleIntro.ConfigurePokemon(member, stageRequest.Enemy);
        foreach (var label in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            switch (label.gameObject.name)
            {
                case "PlayerNameText": label.text = member.displayName; break;
                case "EnemyNameText": label.text = stageRequest.Enemy.displayName; break;
                case "PlayerLevelText": label.text = "Lv." + growth.level; break;
                case "EnemyLevelText": label.text = "Lv." + enemyLevel; break;
            }
        }
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            var obj = new GameObject("StageNumber", typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(canvas.transform, false);
            var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(20, -15); rect.sizeDelta = new Vector2(350, 55);
            stageLabel = obj.GetComponent<TMP_Text>(); stageLabel.font = battleMessageText.font; stageLabel.fontSize = 26; stageLabel.raycastTarget = false;
            rect.sizeDelta = new Vector2(700,55);
        }
    }

    private void SaveStageVictory()
    {
        if (stageRequest == null || stageRewardHandled) return;
        try
        {
            var store = new GachaSaveStore(System.IO.Path.Combine(Application.persistentDataPath, "gacha-local-v1.json"));
            var current = store.LoadOrCreate(stageRequest.Settings.rules.startingCurrency);
            var save = new GachaService(stageRequest.Settings.rules, stageRequest.Settings.pool, current, new System.Random(), store.Save);
            var growth = new PokemonGrowthService(save, stageRequest.Catalog);
            growth.RecordStageClear(stageRequest.Stage, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(), techniques != null ? techniques.PayDayCoins : 0);
            stageRewardHandled = true;
            battleMessageText.text += $"\n경험치 아이템 {PokemonGrowthService.StageExperienceReward(stageRequest.Stage)}개 · 몬스터볼 {PokemonGrowthService.StageBallReward(stageRequest.Stage) + PokemonGrowthService.PayDayBallReward(techniques != null ? techniques.PayDayCoins : 0)}개를 받았다!";
        }
        catch (System.Exception error)
        {
            battleMessageText.text += "\n진행 저장에 실패했다. Console을 확인하세요.";
            Debug.LogException(error, this);
        }
    }

    private IEnumerator BeginBattleAfterIntro()
    {
        // 시작 연출이 끝날 때까지 기술 선택 상태로 전환하지 않습니다.
        if (battleIntro != null)
            yield return battleIntro.PlayIntro();

        BeginMoveSelection();
    }

    private bool ValidateSetup()
    {
        if (playerHPText == null ||
            enemyHPText == null ||
            battleMessageText == null)
            return false;

        if (moveButtons == null || moveButtons.Length != 4 ||
            playerMoves == null || playerMoves.Length != 4 ||
            enemyMoves == null || enemyMoves.Length == 0)
            return false;

        for (int i = 0; i < moveButtons.Length; i++)
        {
            if (moveButtons[i] == null)
                return false;
        }

        return ValidateMoves(playerMoves) && ValidateMoves(enemyMoves);
    }

    private bool ValidateMoves(MoveData[] moves)
    {
        foreach (MoveData move in moves)
        {
            if (move == null || move.maxPP < 1)
                return false;

            // 피해 기술에는 물리/특수 분류와 양수 위력이 필요합니다.
            if (move.effect == MoveEffect.Damage &&
                (move.category == MoveCategory.Status || move.power <= 0))
                return false;

            // 이번 회복 기술은 변화 분류로만 사용합니다.
            if (move.effect == MoveEffect.Heal &&
                (move.category != MoveCategory.Status || move.healAmount <= 0))
                return false;
        }

        return true;
    }

    private MoveSlot[] CreateSlots(MoveData[] moves)
    {
        // 기술 개수와 같은 길이의 빈 배열을 만듭니다.
        MoveSlot[] slots = new MoveSlot[moves.Length];

        for (int i = 0; i < moves.Length; i++)
        {
            // 각 칸마다 별도의 현재 PP 저장 객체를 만듭니다.
            slots[i] = new MoveSlot(moves[i]);
        }

        return slots;
    }

    private bool HasUsableMove(MoveSlot[] slots)
    {
        foreach (MoveSlot slot in slots)
        {
            if (UsableSlot(slot, slots == playerSlots))
                return true;
        }

        return false;
    }

    private MoveSlot ChooseEnemyMove()
    {
        if (techniques != null && enemyFighter.LockedSlot != null) return enemyFighter.LockedSlot;
        // 현재 PP가 남은 기술만 후보에 넣습니다.
        List<MoveSlot> candidates = new List<MoveSlot>();

        foreach (MoveSlot slot in enemySlots)
        {
            if (UsableSlot(slot, false))
                candidates.Add(slot);
        }

        // 사용 가능한 기술이 없으면 행동 넘기기를 의미하는 null을 반환합니다.
        if (candidates.Count == 0)
            return null;

        int index = UnityEngine.Random.Range(0, candidates.Count);

        return candidates[index];
    }

    private void OnMoveSelected(int moveIndex)
    {
        if (state != BattleState.SelectingMove)
            return;

        if (moveIndex < 0 || moveIndex >= playerSlots.Length)
            return;

        bool hasUsableMove = HasUsableMove(playerSlots);

        MoveSlot selectedSlot = null;

        if (hasUsableMove)
        {
            selectedSlot = playerSlots[moveIndex];

            if (!UsableSlot(selectedSlot, true))
                return;
        }
        else if (moveIndex != 0)
        {
            // 모든 PP가 없을 때 첫 버튼만 턴 넘기기로 사용합니다.
            return;
        }

        state = BattleState.ResolvingTurn;
        RefreshMoveButtons();

        if (battleMenu != null)
            battleMenu.HideMenus();

        MoveSlot enemySlot = ChooseEnemyMove();

        StartCoroutine(ResolveTurn(selectedSlot, enemySlot));
    }

    private IEnumerator ResolveTurn(
        MoveSlot playerSlot,
        MoveSlot enemySlot)
    {
        interruptedBySwitch = false;
        plannedEnemySlot = enemySlot; plannedPlayerSlot = playerSlot; enemyActedThisTurn = playerActedThisTurn = false;
        if (techniques != null) techniques.BeginTurn(partyFighters[partyMemberIndex], enemyFighter);
        bool playerFirst = techniques != null
            ? techniques.ActsFirst(partyFighters[partyMemberIndex], playerSlot, enemyFighter, enemySlot)
            : playerSpeed >= enemySpeed;
        yield return ExecuteMove(playerFirst, playerFirst ? playerSlot : enemySlot);
        if (playerFirst) playerActedThisTurn = true; else enemyActedThisTurn = true;
        if (playerHP <= 0 || enemyHP <= 0 || interruptedBySwitch)
        {
            yield return FinishTechniqueTurn();
            if (CheckBattleEnd()) yield break;
            BeginMoveSelection(); yield break;
        }
        if (playerFirst ? !enemyActedThisTurn : !playerActedThisTurn)
            yield return ExecuteMove(!playerFirst, playerFirst ? enemySlot : playerSlot);
        yield return FinishTechniqueTurn();
        if (CheckBattleEnd()) yield break;
        BeginMoveSelection();
    }

    private IEnumerator ExecuteMove(bool isPlayer, MoveSlot slot)
    {
        if (techniques != null)
        {
            var actor = isPlayer ? partyFighters[partyMemberIndex] : enemyFighter;
            var target = isPlayer ? enemyFighter : partyFighters[partyMemberIndex];
            int beforeHP = target.HP;
            int actorBeforeHP = actor.HP;
            var previousAilment = target.Ailment;
            int previousConfusion = target.ConfusionTurns;
            techniques.Perform(actor, target, slot);
            if (isPlayer && actor.SketchMoveId > 0) SaveBattleSketch(actor);
            battleMessageText.text = techniques.LastMessage;
            if(isPlayer && actor.SketchMoveId>0) battleMessageText.text += "\n스케치 저장에 실패했다. 다음 행동에서 다시 저장한다.";
            SynchronizeFighters();
            bool acted = slot != null && techniques.LastMessage.Contains("을 사용했다!");
            if (actionEffects != null)
                yield return actionEffects.Play(isPlayer, slot != null ? slot.Data : null, acted,
                    actorBeforeHP, actor.HP, beforeHP, target.HP,
                    target.Ailment != previousAilment || target.ConfusionTurns > previousConfusion, UpdateHPUI);
            else UpdateHPUI();
            yield return WaitForHPBars();
            if (techniques.LastMessage.Contains("빗나")) GameAudio.Play("miss");
            if (techniques.SwitchUser)
            {
                MoveSlot pursuingSlot = isPlayer ? plannedEnemySlot : plannedPlayerSlot;
                bool opponentActed = isPlayer ? enemyActedThisTurn : playerActedThisTurn;
                if(!opponentActed && pursuingSlot?.Data.definition?.effectId==129)
                {
                    actor.Switching=true;
                    yield return ExecuteMove(!isPlayer,pursuingSlot);
                    actor.Switching=false;
                    if(isPlayer) enemyActedThisTurn=true; else playerActedThisTurn=true;
                }
                if(actor.HP>0)
                {
                var pass=techniques.CaptureBaton(actor);
                int next;
                if(isPlayer)
                {
                    EnsurePartyView(); batonMember=-1; choosingBatonMember=true;
                    partyView.Show(stageRequest,partyHPs,partyMaxHPs,partyMemberIndex,false);
                    while(batonMember<0) yield return null;
                    choosingBatonMember=false; next=batonMember; partyView.Hide();
                    ActivateMember(next); techniques.ReceiveBaton(partyFighters[next],pass);
                    if(battleIntro!=null)yield return battleIntro.PlaySwitch(stageRequest.Members[next]);
                }
                else
                {
                    next=NextEnemyAlive();
                    if(next>=0){ActivateEnemy(next);techniques.ReceiveBaton(enemyFighter,pass);if(battleIntro!=null)yield return battleIntro.PlayEnemySwitch(stageRequest.Enemy);}
                }
                SynchronizeFighters();
                }
            }
            if (techniques.ForceTargetSwitch)
            {
                int next = isPlayer ? NextEnemyAlive() : ChooseForcedMember();
                if (next >= 0)
                {
                    if(isPlayer)
                    {
                        ActivateEnemy(next);
                        if(battleIntro!=null)yield return battleIntro.PlayEnemySwitch(stageRequest.Enemy);
                    }
                    else
                    {
                        ActivateMember(next);
                        if(battleIntro!=null)yield return battleIntro.PlaySwitch(stageRequest.Members[next]);
                    }
                    interruptedBySwitch = true;
                    battleMessageText.text += "\n상대 기술로 포켓몬이 교체되었다!";
                }
                else battleMessageText.text += "\n교체할 포켓몬이 없어 실패했다!";
            }
            RefreshMoveButtons(); UpdateHPUI();
            yield return new WaitForSeconds(actionDelay);
            yield break;
        }
        // 선택 가능한 기술이 없으면 행동을 넘깁니다.
        if (slot == null)
        {
            string actorName = GetPokemonName(isPlayer);

            battleMessageText.text =
                $"{KoreanText.WithParticle(actorName, "은", "는")} 기술의 PP가 없어 행동을 넘겼다!";

            yield return new WaitForSeconds(actionDelay);
            yield break;
        }

        // 선택 시점이 아니라 실제 사용 시점에 PP를 소비합니다.
        if (!slot.TryConsumePP())
            yield break;

        MoveData move = slot.Data;
        string attackerName = GetPokemonName(isPlayer);

        // 화면에는 사용한 기술만 표시하고, 피해/회복 수치는 HP UI로 전달합니다.
        battleMessageText.text =
            $"{KoreanText.WithParticle(attackerName, "은", "는")} " +
            $"{KoreanText.WithParticle(move.moveName, "을", "를")} 사용했다!";

        // 소비된 PP를 버튼에 반영합니다. 입력은 계속 잠겨 있습니다.
        RefreshMoveButtons();

        bool hit =
            !move.requiresAccuracyCheck ||
            UnityEngine.Random.Range(0, 100) <
            Mathf.Clamp(move.accuracy, 0, 100);

        if (!hit)
        {
            GameAudio.Play("miss");
            yield return new WaitForSeconds(actionDelay);
            yield break;
        }

        if (move.effect == MoveEffect.Transform)
        {
            TransformIntoOpponent(isPlayer);
        }
        else if (move.effect == MoveEffect.NoEffect)
        {
            // 튀어오르기는 원래 효과가 없습니다. 다른 미구현 효과를 피해로 처리하지 않습니다.
            battleMessageText.text += "\n아무 효과도 없었다!";
        }
        else if (move.effect == MoveEffect.Heal)
        {
            GameAudio.Play("heal");
            // 최대 HP를 넘지 않도록 회복합니다.
            if (isPlayer)
                playerHP = Mathf.Min(playerMaxHP, playerHP + move.healAmount);
            else
                enemyHP = Mathf.Min(enemyMaxHP, enemyHP + move.healAmount);

        }
        else
        {
            GameAudio.Play("hit");
            int damage = move.effect == MoveEffect.FixedDamage ? move.fixedDamage : CalculateMoveDamage(isPlayer, move);

            ApplyDamageToOpponent(isPlayer, damage);

        }

        UpdateHPUI();
        RefreshMoveButtons();

        yield return new WaitForSeconds(actionDelay);
    }

    private int CalculateMoveDamage(bool isPlayer, MoveData move)
    {
        int attack;
        int defense;

        if (move.category == MoveCategory.Physical)
        {
            attack = isPlayer ? playerAttack : enemyAttack;
            defense = isPlayer ? enemyDefense : playerDefense;
        }
        else
        {
            attack = isPlayer ? playerSpecialAttack : enemySpecialAttack;
            defense = isPlayer ? enemySpecialDefense : playerSpecialDefense;
        }

        return CalculateDamage(move.power, attack, defense);
    }

    private int CalculateDamage(int power, int attack, int defense)
    {
        // 원작과 동일한 공식이 아닌, 현재 게임의 임시 공식입니다.
        float damage =
            Mathf.Max(1, power) *
            (Mathf.Max(1, attack) / (float)Mathf.Max(1, defense)) *
            0.5f;

        return Mathf.Max(1, Mathf.RoundToInt(damage));
    }

    private void ApplyDamageToOpponent(bool isPlayer, int damage)
    {
        if (isPlayer)
            enemyHP = Mathf.Max(0, enemyHP - damage);
        else
            playerHP = Mathf.Max(0, playerHP - damage);
    }

    private bool CheckBattleEnd()
    {
        if (playerHP > 0 && enemyHP > 0)
            return false;

        // 동시 기절 시에도 남아 있는 파티 전체를 기준으로 승패를 판정합니다.
        if(stageRequest!=null && enemyHP<=0 && playerHP<=0)
        {
            int ally=FindNextAlive(), opponent=NextEnemyAlive();
            if(opponent<0 && ally>=0)
            {
                ActivateMember(ally);
                if(battleIntro!=null)battleIntro.ShowNextPartyMember(stageRequest.Members[ally]);
            }
            else if(ally<0 && opponent>=0)ActivateEnemy(opponent);
        }

        if(enemyHP<=0 && stageRequest!=null && NextEnemyAlive()>=0 && (playerHP>0 || FindNextAlive()>=0))
        {
            state=BattleState.Initializing;RefreshMoveButtons();
            if(battleMenu!=null)battleMenu.HideMenus();
            StartCoroutine(SendNextEnemy());return true;
        }

        if (playerHP <= 0 && enemyHP > 0 && stageRequest != null &&
            FindNextAlive() >= 0)
        {
            int next = FindNextAlive();
            ActivateMember(next);
            var member = stageRequest.Members[next];
            state = BattleState.Initializing;
            RefreshMoveButtons();
            UpdateHPUI();
            battleMessageText.text = "가랏! " + member.displayName + "!";
            StartCoroutine(ResumeWithNextMember());
            // 기존 턴의 남은 행동을 중단하여 쓰러진 포켓몬의 기술이 실행되지 않게 합니다.
            return true;
        }

        state = BattleState.Finished;
        RefreshMoveButtons();

        if (battleMenu != null)
            battleMenu.HideMenus();

        // 반동으로 양쪽이 함께 쓰러지는 경우도 처리합니다.
        if (playerHP <= 0 && enemyHP <= 0)
            battleMessageText.text = "무승부다!";
        else
            battleMessageText.text =
                enemyHP <= 0 ? "승리했다!" : "패배했다!";

        if (enemyHP <= 0 && playerHP > 0)
        {
            SaveStageVictory();
            if (resultView == null)
            {
                GameAudio.Victory();
                resultView = gameObject.AddComponent<BattleResultView>();
                resultView.Show(FindFirstObjectByType<Canvas>(), battleMessageText.font,
                    stageRequest != null ? stageRequest.Stage : 0,
                    stageRequest != null && stageRewardHandled && stageRequest.Stage < StageDesign.MaxStage, NextStage, ReturnToHome,
                    stageRequest != null && stageRewardHandled && stageRequest.Stage == StageDesign.MaxStage,
                    stageRewardHandled, PokemonGrowthService.PayDayBallReward(techniques != null ? techniques.PayDayCoins : 0));
            }
        }

        return true;
    }

    private bool UsableSlot(MoveSlot slot, bool isPlayer)
    {
        if (techniques == null) return slot.CanUse;
        return techniques.Usable(isPlayer ? partyFighters[partyMemberIndex] : enemyFighter, slot);
    }
    private BattleFighter CreateFighter(GachaPokemon pokemon, PokemonGrowthRecord record, int hp, MoveSlot[] slots)
    {
        var data = stageRequest.Catalog.Species(pokemon.id);
        var fighter = new BattleFighter { Name=pokemon.displayName, Type=pokemon.type.ToString().ToLowerInvariant(),
            HP=hp, MaxHP=hp, Level=record.level, Weight=data.weight, Moves=slots, OriginalMoves=slots,
            SpeciesId=pokemon.id, BaseAttack=data.attack, IndividualValues=(int[])record.individualValues.Clone() };
        fighter.Stats[2]=PokemonGrowthService.Stat(data.attack,record.level,record.breakthrough, grade: pokemon.grade);
        fighter.Stats[3]=PokemonGrowthService.Stat(data.defense,record.level,record.breakthrough, grade: pokemon.grade);
        fighter.Stats[4]=PokemonGrowthService.Stat(data.specialAttack,record.level,record.breakthrough, grade: pokemon.grade);
        fighter.Stats[5]=PokemonGrowthService.Stat(data.specialDefense,record.level,record.breakthrough, grade: pokemon.grade);
        fighter.Stats[6]=PokemonGrowthService.Stat(data.speed,record.level,record.breakthrough, grade: pokemon.grade);
        fighter.OriginalStats=(int[])fighter.Stats.Clone(); fighter.OriginalType=fighter.Type;
        fighter.Types = data.types != null && data.types.Length > 0 ? (string[])data.types.Clone() : new[] { fighter.Type };
        fighter.OriginalTypes = (string[])fighter.Types.Clone();
        return fighter;
    }
    private void InitializeTechniques()
    {
        techniques=new BattleTechniqueEngine(stageRequest.Catalog,new System.Random(),source=>{
            var move=Instantiate(source.Data);runtimeMoves.Add(move);move.definition=source.Data.definition;move.maxPP=5;
            return new MoveSlot(move);
        });
        partyFighters=new BattleFighter[partyHPs.Length];
        for(int i=0;i<partyFighters.Length;i++)
            partyFighters[i]=CreateFighter(stageRequest.Members[i],stageRequest.Growth[i],partyMaxHPs[i],partyMoveSlots[i]);
        enemyFighters=new BattleFighter[stageRequest.Enemies.Count];
        for(int i=0;i<enemyFighters.Length;i++)
        {
            var spec=stageRequest.Enemies[i];var species=stageRequest.Catalog.Species(spec.Pokemon.id);
            int max=StageDesign.Scale(PokemonGrowthService.Stat(species.hp,spec.Level,spec.Breakthrough,true,spec.Pokemon.grade),spec);
            var record=BattleMoveFactory.EnemyRecord(species,spec.Level,stageRequest.Catalog);record.breakthrough=spec.Breakthrough;
            var slots=i==0?enemySlots:CreateSlots(BattleMoveFactory.Create(stageRequest.Catalog,record,max,runtimeMoves));
            var fighter=CreateFighter(spec.Pokemon,record,max,slots);fighter.Side=1;
            for(int stat=2;stat<=6;stat++)fighter.Stats[stat]=StageDesign.Scale(fighter.Stats[stat],spec);
            fighter.OriginalStats=(int[])fighter.Stats.Clone();enemyFighters[i]=fighter;
        }
        enemyFighter=enemyFighters[0];
        techniques.BindTeams(partyFighters,enemyFighters);
        techniques.OnEnter(partyFighters[partyMemberIndex]); techniques.OnEnter(enemyFighter);
        UpdateStageLabel();
    }
    private int NextEnemyAlive()
    {
        if(enemyFighters==null)return -1;
        for(int i=0;i<enemyFighters.Length;i++)if(i!=enemyIndex && enemyFighters[i].HP>0)return i;
        return -1;
    }
    private void ActivateEnemy(int index)
    {
        techniques.OnLeave(enemyFighter);enemyIndex=index;enemyFighter=enemyFighters[index];
        techniques.OnEnter(enemyFighter);
        var spec=stageRequest.Enemies[index];stageRequest.Enemy=spec.Pokemon;
        enemyMaxHP=enemyFighter.MaxHP;enemyHP=enemyFighter.HP;enemySlots=enemyFighter.Moves;
        enemyAttack=enemyFighter.Stats[2];enemyDefense=enemyFighter.Stats[3];
        enemySpecialAttack=enemyFighter.Stats[4];enemySpecialDefense=enemyFighter.Stats[5];enemySpeed=enemyFighter.Stats[6];
        if(battleIntro!=null)battleIntro.PrepareEnemy(spec.Pokemon);
        foreach(var label in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(label.name=="EnemyNameText")label.text=spec.Pokemon.displayName;
            if(label.name=="EnemyLevelText")label.text="Lv."+spec.Level;
        }
        UpdateHPUI();UpdateStageLabel();
    }
    private void UpdateStageLabel()
    {
        if(stageLabel==null || stageRequest==null)return;
        int alive=0;foreach(var enemy in enemyFighters)if(enemy.HP>0)alive++;
        stageLabel.text=$"스테이지 {stageRequest.Stage}{(StageDesign.IsBossStage(stageRequest.Stage)?" · 보스":"")} · 남은 적 {alive}/{enemyFighters.Length}" + (techniques != null && techniques.WeatherLabel.Length > 0 ? " · " + techniques.WeatherLabel : "");
    }
    private IEnumerator SendNextEnemy()
    {
        int next=NextEnemyAlive();ActivateEnemy(next);
        battleMessageText.text="상대는 "+stageRequest.Enemy.displayName+"을 내보냈다!";
        if(battleIntro!=null)yield return battleIntro.PlayEnemySwitch(stageRequest.Enemy);
        if(playerHP<=0)
        {
            int ally=FindNextAlive();
            if(ally<0){CheckBattleEnd();yield break;}
            ActivateMember(ally);
            if(battleIntro!=null)yield return battleIntro.PlaySwitch(stageRequest.Members[ally]);
        }
        yield return new WaitForSeconds(actionDelay);BeginMoveSelection();
    }

    private void SynchronizeFighters()
    {
        for(int i=0;i<partyFighters.Length;i++) { partyHPs[i]=partyFighters[i].HP;partyMoveSlots[i]=partyFighters[i].Moves; }
        playerHP=partyFighters[partyMemberIndex].HP;playerSlots=partyFighters[partyMemberIndex].Moves;
        enemyHP=enemyFighter.HP;enemySlots=enemyFighter.Moves;UpdateStageLabel();
    }
    private IEnumerator FinishTechniqueTurn()
    {
        if(techniques==null)yield break;
        int allyBefore = partyFighters[partyMemberIndex].HP, enemyBefore = enemyFighter.HP;
        techniques.EndTurn(partyFighters[partyMemberIndex],enemyFighter);
        if(!string.IsNullOrEmpty(techniques.LastMessage))battleMessageText.text += "\n"+techniques.LastMessage;
        SynchronizeFighters();RefreshMoveButtons();
        if (actionEffects != null)
            yield return actionEffects.Play(false, null, false, enemyBefore, enemyFighter.HP,
                allyBefore, partyFighters[partyMemberIndex].HP, false, UpdateHPUI);
        else UpdateHPUI();
        yield return WaitForHPBars();
        if(!string.IsNullOrEmpty(techniques.LastMessage))yield return new WaitForSeconds(actionDelay);
    }

    private int ChooseForcedMember()
    {
        var choices = new List<int>();
        for(int i=0;i<partyHPs.Length;i++)
            if(i!=partyMemberIndex && partyHPs[i]>0)choices.Add(i);
        return choices.Count == 0 ? -1 : choices[UnityEngine.Random.Range(0,choices.Count)];
    }

    private int FindNextAlive()
    {
        if (partyHPs == null) return -1;
        for (int i = 0; i < partyHPs.Length; i++)
            if (i != partyMemberIndex && partyHPs[i] > 0) return i;
        return -1;
    }
    private void ActivateMember(int index)
    {
        partyHPs[partyMemberIndex] = playerHP;
        if (techniques != null)
        {
            var departing = partyFighters[partyMemberIndex];
            techniques.OnLeave(departing);
            partyMoveSlots[partyMemberIndex] = departing.Moves;
        }
        partyMemberIndex = index;
        if(techniques!=null){techniques.OnEnter(partyFighters[index]);partyHPs[index]=partyFighters[index].HP;}
        var member = stageRequest.Members[index]; var record = stageRequest.Growth[index];
        var data = stageRequest.Catalog.Species(member.id);
        playerMaxHP = partyMaxHPs[index]; playerHP = partyHPs[index]; playerSlots = partyMoveSlots[index];
        playerAttack = PokemonGrowthService.Stat(data.attack, record.level, record.breakthrough, grade: member.grade);
        playerDefense = PokemonGrowthService.Stat(data.defense, record.level, record.breakthrough, grade: member.grade);
        playerSpecialAttack = PokemonGrowthService.Stat(data.specialAttack, record.level, record.breakthrough, grade: member.grade);
        playerSpecialDefense = PokemonGrowthService.Stat(data.specialDefense, record.level, record.breakthrough, grade: member.grade);
        playerSpeed = PokemonGrowthService.Stat(data.speed, record.level, record.breakthrough, grade: member.grade);
        previewMoveIndex = 0;
        if (battleIntro != null) battleIntro.PrepareNextPartyMember(member);
        foreach(var label in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if(label.name == "PlayerNameText") label.text = member.displayName;
            if(label.name == "PlayerLevelText") label.text = "Lv." + record.level;
        }
        UpdateHPUI(); RefreshMoveButtons();
    }
    public void ShowPartyMenu()
    {
        if (!CanChooseCommand) return;
        if (techniques != null && !partyFighters[partyMemberIndex].CanSwitch)
        {
            battleMessageText.text = partyFighters[partyMemberIndex].LockedSlot != null
                ? "기술을 계속 사용하는 중이라 교체할 수 없다!" : "묶여 있어서 교체할 수 없다!";
            return;
        }
        if (stageRequest == null) { battleMessageText.text = "홈에서 파티를 편성한 뒤 도전하세요."; return; }
        EnsurePartyView();
        partyView.Show(stageRequest, partyHPs, partyMaxHPs, partyMemberIndex);
    }
    private void EnsurePartyView()
    {
        if (partyView == null)
        {
            partyView = gameObject.AddComponent<BattlePartyView>();
            partyView.Build(FindFirstObjectByType<Canvas>(), battleMessageText.font,
                () => { partyView.Hide(); battleMenu.ShowCommands(); }, ChoosePartyMember);
        }
    }
    private void ChoosePartyMember(int index)
    {
        if(choosingBatonMember)
        {
            if(index>=0 && index<partyHPs.Length && index!=partyMemberIndex && partyHPs[index]>0) batonMember=index;
            return;
        }
        if (!CanChooseCommand || index == partyMemberIndex || index < 0 || index >= partyHPs.Length || partyHPs[index] <= 0) return;
        partyView.Hide(); state = BattleState.ResolvingTurn;
        if (battleMenu != null) battleMenu.HideMenus();
        StartCoroutine(ResolveSwitch(index));
    }
    private IEnumerator ResolveSwitch(int index)
    {
        interruptedBySwitch = false;
        var enemyMove=ChooseEnemyMove();
        if (techniques != null) techniques.BeginTurn(partyFighters[partyMemberIndex], enemyFighter);
        bool pursuit=enemyMove?.Data.definition?.effectId==129;
        if(pursuit)
        {
            partyFighters[partyMemberIndex].Switching=true;
            yield return ExecuteMove(false,enemyMove);
            partyFighters[partyMemberIndex].Switching=false;
        }
        ActivateMember(index);
        battleMessageText.text = "가랏! " + GetPokemonName(true) + "!";
        if (battleIntro != null) yield return battleIntro.PlaySwitch(stageRequest.Members[partyMemberIndex]);
        yield return new WaitForSeconds(actionDelay);
        if(!pursuit && playerHP>0 && enemyHP>0)yield return ExecuteMove(false, enemyMove);
        yield return FinishTechniqueTurn();
        if (CheckBattleEnd()) yield break;
        BeginMoveSelection();
    }
    private void TransformIntoOpponent(bool isPlayer)
    {
        var source = isPlayer ? enemySlots : playerSlots;
        var copy = new MoveSlot[4];
        for (int i = 0; i < 4; i++)
        {
            var move = Instantiate(source[i].Data); runtimeMoves.Add(move); move.maxPP = 5;
            copy[i] = new MoveSlot(move);
        }
        if (isPlayer)
        {
            playerSlots = copy;
            if (partyMoveSlots != null) partyMoveSlots[partyMemberIndex] = copy;
            playerAttack = enemyAttack; playerDefense = enemyDefense;
            playerSpecialAttack = enemySpecialAttack; playerSpecialDefense = enemySpecialDefense; playerSpeed = enemySpeed;
        }
        else
        {
            enemySlots = copy; enemyAttack = playerAttack; enemyDefense = playerDefense;
            enemySpecialAttack = playerSpecialAttack; enemySpecialDefense = playerSpecialDefense; enemySpeed = playerSpeed;
        }
    }
    private void SaveBattleSketch(BattleFighter actor)
    {
        try
        {
            var store=new GachaSaveStore(System.IO.Path.Combine(Application.persistentDataPath,"gacha-local-v1.json"));
            var save=new GachaService(stageRequest.Settings.rules,stageRequest.Settings.pool,store.LoadOrCreate(stageRequest.Settings.rules.startingCurrency),new System.Random(),store.Save);
            new PokemonGrowthService(save,stageRequest.Catalog).RecordSketch(actor.SpeciesId,actor.SketchSlot,actor.SketchMoveId);
            actor.SketchMoveId=0;
        }
        catch(System.Exception error){Debug.LogException(error,this);}
    }
    private void OnDestroy()
    {
        foreach(var move in runtimeMoves) if(move != null) Destroy(move);
    }

    private void ReturnToHome()
    {
        if (changingStage) return;
        if (Application.CanStreamedLevelBeLoaded("Home")) { changingStage = true; SceneManager.LoadScene("Home"); }
    }
    private void NextStage()
    {
        if (changingStage || stageRequest == null || !stageRewardHandled) return;
        changingStage = true;
        try
        {
            var store = new GachaSaveStore(System.IO.Path.Combine(Application.persistentDataPath, "gacha-local-v1.json"));
            var current = store.LoadOrCreate(stageRequest.Settings.rules.startingCurrency);
            var save = new GachaService(stageRequest.Settings.rules, stageRequest.Settings.pool, current, new System.Random(), store.Save);
            var growth = new PokemonGrowthService(save, stageRequest.Catalog);
            var ids = new List<string>(); foreach(var member in stageRequest.Members) ids.Add(member.id);
            StageBattleRequest.Pending = StageBattleRequest.Create(stageRequest.Settings, save.State, growth, ids);
            SceneManager.LoadScene("Battle");
        }
        catch(System.Exception error)
        {
            changingStage = false;
            resultView.SetMessage("다음 스테이지로 이동하지 못했습니다. " + error.Message);
            Debug.LogException(error, this);
        }
    }

    private IEnumerator ResumeWithNextMember()
    {
        if (battleIntro != null) yield return battleIntro.PlaySwitch(stageRequest.Members[partyMemberIndex]);
        yield return new WaitForSeconds(actionDelay);
        BeginMoveSelection();
    }

    private void BeginMoveSelection()
    {
        if ((playerHP<=0 || enemyHP<=0) && CheckBattleEnd()) return;
        if (techniques != null && partyFighters[partyMemberIndex].LockedSlot != null)
        {
            // 꽃잎댄스 등의 연속 기술과 충전 기술의 다음 턴은 자동으로 처리합니다.
            state = BattleState.ResolvingTurn;
            RefreshMoveButtons();
            if (battleMenu != null) battleMenu.HideMenus();
            MoveSlot forcedSlot = techniques.ForcedSlot(partyFighters[partyMemberIndex]);
            StartCoroutine(ResolveTurn(forcedSlot, ChooseEnemyMove()));
            return;
        }
        state = BattleState.SelectingMove;
        battleMessageText.text =
            $"{KoreanText.WithParticle(GetPokemonName(true), "은", "는")} 무엇을 할까?";

        RefreshMoveButtons();

        if (battleMenu != null)
            battleMenu.ShowCommands();
    }

    private void RefreshMoveButtons()
    {
        bool selecting = state == BattleState.SelectingMove;
        bool hasUsableMove = HasUsableMove(playerSlots);

        for (int i = 0; i < moveButtons.Length; i++)
        {
            MoveSlot slot = playerSlots[i];

            TMP_Text label =
                moveButtons[i].GetComponentInChildren<TMP_Text>();

            if (label != null)
            {
                string moveName =
                    !hasUsableMove && i == 0
                    ? "턴 넘기기"
                    : slot.Data.moveName;

                string cursor = i == previewMoveIndex ? "> " : "  ";

                label.text = cursor + moveName;
            }

            moveButtons[i].interactable =
                selecting && (hasUsableMove ? UsableSlot(slot, true) : i == 0);
        }
    }

    public void PreviewMove(int moveIndex)
    {
        if (state != BattleState.SelectingMove ||
            playerSlots == null)
            return;

        if (moveIndex < 0 || moveIndex >= playerSlots.Length)
            return;

        previewMoveIndex = moveIndex;

        MoveSlot slot = playerSlots[moveIndex];
        MoveData move = slot.Data;

        bool passingTurn =
            !HasUsableMove(playerSlots) && moveIndex == 0;

        moveTypeText.text =
            passingTurn ? "-" : GetTypeName(move.type);

        if (passingTurn)
        {
            moveCategoryText.text = "-";
        }
        else
        {
            switch (move.category)
            {
                case MoveCategory.Physical:
                    moveCategoryText.text = "물리";
                    break;

                case MoveCategory.Special:
                    moveCategoryText.text = "특수";
                    break;

                default:
                    moveCategoryText.text = "변화";
                    break;
            }
        }

        movePPText.text = passingTurn
            ? "PP　-"
            : $"PP　{slot.CurrentPP} / {move.maxPP}";

        movePowerText.text =
            passingTurn || move.effect != MoveEffect.Damage
            ? "위력　-"
            : $"위력　{move.power}";

        moveAccuracyText.text =
            passingTurn || !move.requiresAccuracyCheck
            ? "명중률　-"
            : $"명중률　{move.accuracy}";

        RefreshMoveButtons();
    }

    public void PreviewFirstUsableMove()
    {
        if (playerSlots == null ||
            state != BattleState.SelectingMove)
            return;

        for (int i = 0; i < playerSlots.Length; i++)
        {
            if (UsableSlot(playerSlots[i], true))
            {
                PreviewMove(i);
                return;
            }
        }

        PreviewMove(0);
    }

    private string GetTypeName(MoveType type)
    {
        switch (type)
        {
            case MoveType.Normal: return "노말";
            case MoveType.Fire: return "불꽃";
            case MoveType.Water: return "물";
            case MoveType.Electric: return "전기";
            case MoveType.Grass: return "풀";
            case MoveType.Ice: return "얼음";
            case MoveType.Fighting: return "격투";
            case MoveType.Poison: return "독";
            case MoveType.Ground: return "땅";
            case MoveType.Flying: return "비행";
            case MoveType.Psychic: return "에스퍼";
            case MoveType.Bug: return "벌레";
            case MoveType.Rock: return "바위";
            case MoveType.Ghost: return "고스트";
            case MoveType.Dragon: return "드래곤";
            case MoveType.Dark: return "악";
            case MoveType.Steel: return "강철";
            case MoveType.Fairy: return "페어리";
            default: return "-";
        }
    }

    private void SetAllButtons(bool interactable)
    {
        if (moveButtons == null)
            return;

        foreach (Button button in moveButtons)
        {
            if (button != null)
                button.interactable = interactable;
        }
    }

    private void UpdateHPUI()
    {
        if (partyHPs != null) partyHPs[partyMemberIndex] = playerHP;
        playerHPText.text =
            $"{playerHP} / {playerMaxHP}";

        enemyHPText.text =
            $"{enemyHP} / {enemyMaxHP}";

        UpdateHPBar(playerHPFill, playerHP, playerMaxHP);
        UpdateHPBar(enemyHPFill, enemyHP, enemyMaxHP);
        if (infoHud != null) infoHud.Refresh(partyFighters, partyMemberIndex, enemyFighters, enemyIndex);
    }

    private string GetPokemonName(bool isPlayer)
    {
        if (battleIntro != null)
            return isPlayer ? battleIntro.PlayerPokemonName : battleIntro.EnemyPokemonName;

        return isPlayer ? "아군 포켓몬" : "상대 포켓몬";
    }

    private IEnumerator WaitForHPBars()
    {
        var playerBar = playerHPFill != null ? playerHPFill.GetComponent<BattleHpAnimator>() : null;
        var enemyBar = enemyHPFill != null ? enemyHPFill.GetComponent<BattleHpAnimator>() : null;
        while ((playerBar != null && playerBar.IsAnimating) || (enemyBar != null && enemyBar.IsAnimating))
            yield return null;
    }

    private void UpdateHPBar(Image fillImage, int currentHP, int maxHP)
    {
        if (fillImage == null) return;
        var animator = fillImage.GetComponent<BattleHpAnimator>();
        if (animator == null) animator = fillImage.gameObject.AddComponent<BattleHpAnimator>();
        object owner = this;
        if (techniques != null)
            owner = fillImage == playerHPFill ? partyFighters[partyMemberIndex] : enemyFighter;
        animator.Set(currentHP, maxHP, owner, hpHighSprite, hpMediumSprite, hpLowSprite);
    }
}

