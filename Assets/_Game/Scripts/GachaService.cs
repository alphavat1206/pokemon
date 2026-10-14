using System;
using System.Collections.Generic;

[Serializable]
public class OwnedGachaPokemon
{
    public string id;
    public int count;
}

[Serializable]
public class GachaSaveData
{
    public int version = 1;
    public int currency;
    public int currencyUnit; // 0: 기존 재화, 1: 몬스터볼
    public long afkBallRemainder;
    public int highestMisses;
    public int legendaryMisses;
    public int uniqueMisses;
    public int totalDraws;
    public int selectedGeneration = 1;
    public List<OwnedGachaPokemon> owned = new List<OwnedGachaPokemon>();
    public int growthItems;
    public int highestStage;
    // 10/20/30... 보상 수령 기록입니다. 구형 데이터의 null은 미수령으로 취급합니다.
    public List<int> claimedStageMissions = new List<int>();
    public long afkLastUtc;
    public long afkRemainder;
    public List<string> party = new List<string>();
    public List<PokemonGrowthRecord> growth = new List<PokemonGrowthRecord>();

    public GachaSaveData Copy()
    {
        GachaSaveData copy = new GachaSaveData
        {
            version = version,
            currency = currency,
            currencyUnit = currencyUnit,
            afkBallRemainder = afkBallRemainder,
            highestMisses = highestMisses,
            legendaryMisses = legendaryMisses,
            uniqueMisses = uniqueMisses,
            totalDraws = totalDraws
        };
        copy.selectedGeneration = selectedGeneration == 2 ? 2 : 1;
        copy.growthItems = growthItems;
        copy.highestStage = highestStage;
        if (claimedStageMissions != null) copy.claimedStageMissions = new List<int>(claimedStageMissions);
        copy.afkLastUtc = afkLastUtc;
        copy.afkRemainder = afkRemainder;
        if (party != null) copy.party = new List<string>(party);
        if (growth != null)
            foreach (PokemonGrowthRecord record in growth) copy.growth.Add(record.Copy());
        foreach (OwnedGachaPokemon item in owned)
            copy.owned.Add(new OwnedGachaPokemon { id = item.id, count = item.count });
        return copy;
    }
}

// 추첨과 재화/보유 목록 갱신을 담당하며 UI와 파일 경로는 알지 못합니다.
public class GachaService
{
    private readonly GachaRules rules;
    private readonly GachaPokemon[] pool;
    private readonly Random random;
    private GachaPokemon[] drawPool;
    private readonly Action<GachaSaveData> persist;
    public GachaSaveData State { get; private set; }
    public static int GradeCount => Enum.GetValues(typeof(GachaGrade)).Length;
    public int SelectedGeneration => State.selectedGeneration;
    public void SelectGeneration(int generation)
    {
        var candidates = PokemonGenerationCatalog.Filter(pool, generation);
        ValidateConfiguration(rules, candidates);
        if (generation == SelectedGeneration) return;
        UpdateGrowth(next => next.selectedGeneration = generation);
        drawPool = candidates;
    }
    public bool HasGenerationCandidates()
    {
        for (int grade = 0; grade < GradeCount; grade++)
            if ((rules.GetGradeWeight((GachaGrade)grade) > 0 || grade == (int)GachaGrade.Legendary || grade == (int)GachaGrade.Unique) &&
                !Array.Exists(drawPool, p => (int)p.grade == grade)) return false;
        return true;
    }
    public double NextHighestProbability => rules.GetNextLegendaryProbability(State.legendaryMisses, State.uniqueMisses);

    public GachaService(GachaRules rules, GachaPokemon[] pool,
        GachaSaveData state, Random random, Action<GachaSaveData> persist)
    {
        ValidateConfiguration(rules, pool);
        ValidateState(state);
        this.rules = rules;
        this.pool = pool;
        State = state.Copy();
        drawPool = PokemonGenerationCatalog.Filter(pool, SelectedGeneration);
        this.random = random ?? throw new ArgumentNullException(nameof(random));
        this.persist = persist ?? throw new ArgumentNullException(nameof(persist));
    }

    public bool CanDraw(int count)
    {
        return count >= 1 && count <= 10 && HasGenerationCandidates() &&
            (long)rules.costPerDraw * count <= State.currency;
    }

    public GachaGrade GradeOf(string id)
    {
        foreach (GachaPokemon pokemon in pool)
            if (pokemon.id == id) return pokemon.grade;
        throw new InvalidOperationException("포켓몬 등급을 찾을 수 없습니다: " + id);
    }

    // 성장 갱신도 저장 성공 후에만 확정합니다.
    public void UpdateGrowth(Action<GachaSaveData> update)
    {
        GachaSaveData next = State.Copy();
        update(next);
        ValidateState(next);
        persist(next);
        State = next;
    }

    public GachaPokemon[] Draw(int count)
    {
        if (!CanDraw(count))
            throw new InvalidOperationException("뽑기에 필요한 몬스터볼이 부족합니다.");

        // 실제 상태 대신 복사본을 변경해서 저장 실패 시 결과를 지급하지 않습니다.
        GachaSaveData next = State.Copy();
        next.currency -= checked(rules.costPerDraw * count);
        GachaPokemon[] results = new GachaPokemon[count];

        for (int i = 0; i < count; i++)
        {
            GachaGrade grade = RollGrade(next.legendaryMisses, next.uniqueMisses);
            GachaPokemon pokemon = RollPokemon(grade);
            results[i] = pokemon;

            // 구형 저장 필드는 남겨 두되 천장 누적은 더 이상 하지 않습니다.
            next.highestMisses = 0;
            next.uniqueMisses = grade == GachaGrade.Unique ? 0 : checked(next.uniqueMisses + 1);
            next.legendaryMisses = grade == GachaGrade.Legendary
                ? 0 : checked(next.legendaryMisses + 1);
            next.totalDraws = checked(next.totalDraws + 1);

            OwnedGachaPokemon owned = next.owned.Find(item => item.id == pokemon.id);
            if (owned == null)
                next.owned.Add(new OwnedGachaPokemon { id = pokemon.id, count = 1 });
            else
                owned.count = checked(owned.count + 1);
        }

        // 저장에 성공한 경우에만 재화와 획득 결과를 확정합니다.
        persist(next);
        State = next;
        return results;
    }

    public void AddCurrency(int amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        GachaSaveData next = State.Copy();
        next.currency = checked(next.currency + amount);
        persist(next);
        State = next;
    }

    private GachaGrade RollGrade(int legendaryMisses, int uniqueMisses)
    {
        if (rules.IsLegendaryGuaranteed(legendaryMisses))
            return GachaGrade.Legendary;
        // 동시에 도달하면 레전드리 먼저, 유니크 천장은 다음 뽑기로 이월합니다.
        if (rules.IsUniqueGuaranteed(uniqueMisses)) 
            return GachaGrade.Unique;

        double roll = random.NextDouble() * rules.TotalWeight;
        double cumulative = 0;

        for (int i = 0; i < GradeCount; i++)
        {
            GachaGrade grade = (GachaGrade)i;
            cumulative += rules.GetGradeWeight(grade);
            if (roll < cumulative)
                return grade;
        }

        // 부동소수점 경계에서도 가중치가 있는 마지막 등급을 반환합니다.
        for (int i = GradeCount - 1; i >= 0; i--)
            if (rules.GetGradeWeight((GachaGrade)i) > 0)
                return (GachaGrade)i;
        throw new InvalidOperationException("뽑기 가중치가 없습니다.");
    }

    private GachaPokemon RollPokemon(GachaGrade grade)
    {
        // 같은 등급의 포켓몬은 모두 동일한 확률로 선택합니다.
        List<GachaPokemon> candidates = new List<GachaPokemon>();
        foreach (GachaPokemon pokemon in drawPool)
        {
            if (pokemon.grade == grade) candidates.Add(pokemon);
        }
        int index = (int)(random.NextDouble() * candidates.Count);
        return candidates[index];
    }

    public static bool MigrateMonsterBalls(GachaSaveData state)
    {
        ValidateState(state);
        if (state.currencyUnit == 1) return false;
        state.currency /= 100;
        state.currencyUnit = 1;
        return true;
    }

    public static void ValidateState(GachaSaveData state)
    {
        if (state == null || state.version != 1 || state.currency < 0 ||
            state.highestMisses < 0 || state.totalDraws < state.highestMisses ||
            state.legendaryMisses < 0 || state.totalDraws < state.legendaryMisses ||
            state.uniqueMisses < 0 || state.totalDraws < state.uniqueMisses || state.owned == null ||
            state.selectedGeneration < 0 || state.selectedGeneration > 2)
            throw new InvalidOperationException("뽑기 저장 데이터가 올바르지 않습니다.");

        if (state.growthItems < 0) throw new InvalidOperationException("경험치 아이템 수가 올바르지 않습니다.");
        if (state.highestStage < 0 || state.highestStage > 10000 || state.afkLastUtc < 0 ||
            state.afkRemainder < 0 || state.afkRemainder >= 3600 ||
            state.afkBallRemainder < 0 || state.afkBallRemainder >= 3600 ||
            state.currencyUnit < 0 || state.currencyUnit > 1)
            throw new InvalidOperationException("방치 보상 저장 데이터가 올바르지 않습니다.");
        var missionStages = new HashSet<int>();
        if (state.claimedStageMissions != null)
            foreach (int stage in state.claimedStageMissions)
                if (!StageMissionService.IsMilestone(stage) || stage > state.highestStage || !missionStages.Add(stage))
                    throw new InvalidOperationException("미션 수령 기록이 올바르지 않습니다.");
        var growthIds = new HashSet<string>();
        if (state.party != null)
        {
            var partyIds = new HashSet<string>();
            if (state.party.Count > 3) throw new InvalidOperationException("파티는 최대 3마리입니다.");
            foreach (string id in state.party)
                if (string.IsNullOrWhiteSpace(id) || !partyIds.Add(id))
                    throw new InvalidOperationException("파티 저장 데이터가 올바르지 않습니다.");
        }
        if (state.growth != null)
            foreach (var record in state.growth)
            {
                if (record == null || string.IsNullOrWhiteSpace(record.id) || !growthIds.Add(record.id) ||
                    record.level < 1 || record.level > PokemonGrowthService.MaxLevel ||
                    record.breakthrough < 0 || record.breakthrough > PokemonGrowthService.MaxBreakthrough ||
                    record.levelExperienceSpent < 0 || record.experienceLedgerVersion < 0 || record.experienceLedgerVersion > 1 ||
                    (record.experienceLedgerVersion == 1 && record.level == 1 && record.levelExperienceSpent != 0) ||
                    (record.experienceLedgerVersion == 1 && record.level > 1 && record.levelExperienceSpent < record.level - 1) ||
                    record.moves == null || record.moves.Length != 4)
                    throw new InvalidOperationException("포켓몬 성장 저장 데이터가 올바르지 않습니다.");
                if (record.individualValues != null)
                {
                    if (record.individualValues.Length != 6) throw new InvalidOperationException("개체값 저장 형식이 올바르지 않습니다.");
                    foreach(int value in record.individualValues) if(value<0 || value>31) throw new InvalidOperationException("개체값 범위가 올바르지 않습니다.");
                }
                if (record.sketchedMoves != null)
                {
                    var sketched = new HashSet<int>();
                    foreach (int move in record.sketchedMoves)
                        if (record.id != "smeargle" || move<=0 || move==165 || move==166 || !sketched.Add(move))
                            throw new InvalidOperationException("스케치 저장 기록이 올바르지 않습니다.");
                }
                var moveIds = new HashSet<int>();
                foreach (int move in record.moves)
                    if (move < 0 || (move != 0 && !moveIds.Add(move)))
                        throw new InvalidOperationException("선택 기술 저장 데이터가 올바르지 않습니다.");
            }

        HashSet<string> ids = new HashSet<string>();
        foreach (OwnedGachaPokemon pokemon in state.owned)
        {
            if (pokemon == null || string.IsNullOrWhiteSpace(pokemon.id) ||
                pokemon.count <= 0 || !ids.Add(pokemon.id))
                throw new InvalidOperationException("보유 포켓몬 저장 데이터가 올바르지 않습니다.");
        }
    }

    public static void ValidateConfiguration(GachaRules rules, GachaPokemon[] pool)
    {
        if (rules == null || rules.costPerDraw <= 0 || rules.startingCurrency < 0 || rules.legendaryGuaranteedDraw < 1 || rules.uniqueGuaranteedDraw < 1 ||
            !WeightValid(rules.rareWeight) || !WeightValid(rules.epicWeight) ||
            !WeightValid(rules.uniqueWeight) || !WeightValid(rules.legendaryWeight) || !WeightValid(rules.mythicWeight) ||
            !WeightValid(rules.TotalWeight) || rules.TotalWeight <= 0 || pool == null)
            throw new InvalidOperationException("뽑기 확률과 비용 설정을 확인하세요.");

        bool[] grades = new bool[GradeCount];

        HashSet<string> ids = new HashSet<string>();

        foreach (GachaPokemon pokemon in pool)
        {
            if (pokemon == null || string.IsNullOrWhiteSpace(pokemon.id) ||
                string.IsNullOrWhiteSpace(pokemon.displayName) ||
                (int)pokemon.grade < 0 || (int)pokemon.grade >= grades.Length || !ids.Add(pokemon.id))
                throw new InvalidOperationException("뽑기 포켓몬 ID와 등급을 확인하세요.");
            grades[(int)pokemon.grade] = true;
        }
        for (int i = 0; i < grades.Length; i++)
            if ((rules.GetGradeWeight((GachaGrade)i) > 0 || i == (int)GachaGrade.Legendary || i == (int)GachaGrade.Unique) && !grades[i])
                throw new InvalidOperationException(GradeName((GachaGrade)i) + " 후보가 최소 1종 필요합니다.");
    }

    private static bool WeightValid(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;
    }

    public static string GradeName(GachaGrade grade)
    {
        return
            grade == GachaGrade.Mythic ? "신화" :
            grade == GachaGrade.Legendary ? "레전드리" :
            grade == GachaGrade.Unique ? "유니크" :
            grade == GachaGrade.Epic ? "에픽" : "레어";
    }
}
