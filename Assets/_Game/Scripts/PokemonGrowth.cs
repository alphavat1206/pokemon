using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;

[Serializable] public class PokemonGrowthRecord
{
    public string id;
    public int level = 1;
    public int breakthrough;
    public int levelExperienceSpent;
    public int experienceLedgerVersion; // 0: 구형 저장, 1: 실제 레벨업 사용량 추적
    public int[] moves = new int[4];
    public int[] individualValues = { 31, 31, 31, 31, 31, 31 };
    public List<int> sketchedMoves = new List<int>();
    public PokemonGrowthRecord Copy() => new PokemonGrowthRecord {
        id = id, level = level, breakthrough = breakthrough, levelExperienceSpent = levelExperienceSpent,
        experienceLedgerVersion = experienceLedgerVersion, moves = (int[])moves.Clone(),
        individualValues = individualValues == null ? new[] {31,31,31,31,31,31} : (int[])individualValues.Clone(),
        sketchedMoves = sketchedMoves == null ? new List<int>() : new List<int>(sketchedMoves) };
}
[Serializable] public class GrowthLearnMove { public int moveId; public int level; }
[Serializable] public class GrowthSpecies
{
    public string id;
    public int hp, attack, defense, specialAttack, specialDefense, speed;
    public GrowthLearnMove[] learnset;
    public float weight;
    public string[] types;
}
[Serializable] public class GrowthMove
{
    public int id;
    public string name, type, category;
    public int power, accuracy, pp;
    public int effectId, priority, target, effectChance;
    public GrowthMoveMeta meta;
    public GrowthStatChange[] statChanges;
}
[Serializable] public class GrowthStatChange { public int stat, change; }
[Serializable] public class GrowthMoveMeta
{
    public int min_hits, max_hits, min_turns, max_turns, drain, healing, crit_rate;
    public int ailment_id, ailment_chance, flinch_chance, stat_chance;
}
[Serializable] public class GrowthTypeMatch { public string attack, defense; public int factor; }
[Serializable] public class PokemonGrowthCatalog
{
    public GrowthSpecies[] species;
    public GrowthMove[] moves;
    public GrowthTypeMatch[] typeChart;
    public static PokemonGrowthCatalog Load()
    {
        TextAsset asset = Resources.Load<TextAsset>("PokemonGrowth/GrowthCatalog");
        if (asset == null) throw new InvalidOperationException("성장 데이터가 없습니다.");
        return JsonUtility.FromJson<PokemonGrowthCatalog>(asset.text);
    }
    public GrowthSpecies Species(string id)
    {
        foreach (var entry in species) if (entry.id == id) return entry;
        throw new InvalidOperationException("포켓몬 성장 데이터가 없습니다: " + id);
    }
    public bool IsMoveReady(int id)
    {
        var move = Move(id);
        return move.effectId == 0 || BattleTechniqueEngine.Supports(move.effectId);
    }
    public GrowthMove Move(int id)
    {
        foreach (var move in moves) if (move.id == id) return move;
        throw new InvalidOperationException("기술 데이터가 없습니다: " + id);
    }
}

public class PokemonGrowthService
{
    public const int MaxLevel = 100;
    public const int MaxBreakthrough = 5;
    private readonly GachaService save;
    public readonly PokemonGrowthCatalog Catalog;
    public int Items => save.State.growthItems;
    public int HighestStage => save.State.highestStage;
    public const int LevelUnlockInterval = 5;
    public int LevelCap => LevelCapForProgress(HighestStage);
    public int NextLevelUnlockStage => LevelCap >= MaxLevel ? 0 :
        Math.Min(StageDesign.MaxStage, (HighestStage / LevelUnlockInterval + 1) * LevelUnlockInterval);
    // 다음 구간의 적 레벨에 맞춥니다. 시작은 Lv.5, 145 클리어부터 Lv.100입니다.
    public static int LevelCapForProgress(int highestClear)
    {
        int progress = Math.Max(0, Math.Min(StageDesign.MaxStage, highestClear));
        int boundary = Math.Min(StageDesign.MaxStage, (progress / LevelUnlockInterval + 1) * LevelUnlockInterval);
        return Math.Min(MaxLevel, Math.Max(5, StageDesign.BaseLevel(boundary) + 1));
    }
    public string LevelCapHint => NextLevelUnlockStage == 0 ? "최대 레벨 해금 완료" :
        $"{NextLevelUnlockStage}스테이지 클리어 → 상한 Lv.{LevelCapForProgress(NextLevelUnlockStage)}";
    public int AfkExperiencePerHour => ExperiencePerHour(HighestStage);
    public static int ExperiencePerHour(int stage) => 1 + stage / 3;
    public int AfkBallsPerHour => BallsPerHour(HighestStage);
    public static int BallsPerHour(int stage) => 1 + stage / 5;
    public static int StageExperienceReward(int stage) => checked(2 + stage / 5);
    public static int StageBallReward(int stage) => 1 + stage / 10;
    // 기존 고양이돈받기 코인도 몬스터볼 단위로 바꿉니다.
    public static int PayDayBallReward(int coins) => coins / 100;
    public const long AfkLimitSeconds = 86400;
    public PokemonGrowthService(GachaService save, PokemonGrowthCatalog catalog)
    {
        this.save = save;
        Catalog = catalog;
    }
    public int OwnedCount(string id) => save.State.owned.Find(p => p.id == id)?.count ?? 0;
    public static int LevelCost(int level)
    {
        if (level < 1 || level >= MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
        return checked((int)Math.Ceiling(Math.Pow(1.06, level - 1)));
    }
    private static void PrepareExperienceLedger(PokemonGrowthRecord record)
    {
        if (record.experienceLedgerVersion == 1) return;
        // 구형 저장에는 사용량이 없으므로 당시 선형 비용으로 복원합니다.
        int spent = 0;
        for (int level = 1; level < record.level; level++)
            spent = checked(spent + 1 + (level - 1) / 5);
        record.levelExperienceSpent = spent;
        record.experienceLedgerVersion = 1;
    }
    public static int BreakthroughCost(int rank, GachaGrade grade)
    {
        if (rank < 0 || rank >= MaxBreakthrough) throw new ArgumentOutOfRangeException(nameof(rank));
        int multiplier;
        switch (grade)
        {
            case GachaGrade.Legendary or GachaGrade.Mythic : multiplier = 1; break;
            case GachaGrade.Unique: multiplier = 2; break;
            case GachaGrade.Epic: multiplier = 3; break;
            case GachaGrade.Rare: multiplier = 5; break;
            default: throw new ArgumentOutOfRangeException(nameof(grade));
        }
        return (rank + 1) * multiplier;
    }
    public static int GradeBonusPercent(GachaGrade grade)
    {
        switch (grade)
        {
            case GachaGrade.Rare: return 0;
            case GachaGrade.Epic: return 5;
            case GachaGrade.Unique: return 10;
            case GachaGrade.Legendary: return 15;
            case GachaGrade.Mythic: return 20;
            default: throw new ArgumentOutOfRangeException(nameof(grade));
        }
    }
    public static int Stat(int baseStat, int level, int rank, bool hp = false, GachaGrade grade = GachaGrade.Rare)
    {
        int value = 2 * baseStat * level / 100 + (hp ? level + 10 : 5);
        // 등급과 돌파를 각각 곱하고, 마지막에 한 번만 정수로 내립니다.
        long scaled = (long)value * (100 + GradeBonusPercent(grade)) * (100 + rank * 5);
        return checked((int)(scaled / 10000));
    }
    public PokemonGrowthRecord Read(string id)
    {
        Catalog.Species(id);
        var found = save.State.growth?.Find(p => p.id == id);
        if (found != null)
        {
            var copy = found.Copy(); PrepareExperienceLedger(copy); return copy;
        }
        return CreateLevelOne(id);
    }
    // 저장 기록의 복사본에만 상한을 적용하여 기존 레벨/환급량/장착 기록을 보존합니다.
    public PokemonGrowthRecord ReadForBattle(string id)
    {
        var record = Read(id);
        record.level = Math.Min(record.level, LevelCap);
        var learnset = Learnset(id);
        var available = new HashSet<int>();
        foreach (var learn in learnset)
            if (learn.level <= record.level && Catalog.IsMoveReady(learn.moveId)) available.Add(learn.moveId);
        var used = new HashSet<int>();
        var replace = new bool[4];
        for (int i = 0; i < 4; i++)
        {
            int moveId = record.moves[i];
            // 사용자가 비운 슬롯은 그대로 둡니다. 상한으로 잠긴 기술만 임시 교체합니다.
            if (moveId == 0) continue;
            if (available.Contains(moveId) && used.Add(moveId)) continue;
            record.moves[i] = 0;
            replace[i] = true;
        }
        for (int i = 0; i < 4; i++)
        {
            if (!replace[i]) continue;
            for (int j = learnset.Length - 1; j >= 0; j--)
            {
                int candidate = learnset[j].moveId;
                if (available.Contains(candidate) && used.Add(candidate))
                { record.moves[i] = candidate; break; }
            }
        }
        return record;
    }
    public bool CanLearn(string id, int moveId, int level)
    {
        foreach (var learn in Learnset(id))
            if (learn.moveId == moveId && learn.level <= level && Catalog.IsMoveReady(moveId)) return true;
        return false;
    }
    public GrowthLearnMove[] Learnset(string id)
    {
        var result = new List<GrowthLearnMove>(Catalog.Species(id).learnset);
        var stored = save.State.growth?.Find(p => p.id == id);
        if (stored?.sketchedMoves != null)
            foreach (int move in stored.sketchedMoves)
                if (!result.Exists(r => r.moveId == move)) result.Add(new GrowthLearnMove {moveId=move,level=1});
        result.Sort((a,b)=>a.level.CompareTo(b.level)); return result.ToArray();
    }
    public void RecordSketch(string id, int slot, int moveId)
    {
        if (id != "smeargle" || slot < 0 || slot >= 4 || moveId == 166 || moveId == 165)
            throw new InvalidOperationException("스케치 저장 조건이 올바르지 않습니다.");
        if (!Catalog.IsMoveReady(moveId)) throw new InvalidOperationException("스케치할 수 없는 기술입니다.");
        save.UpdateGrowth(next => {
            var record = Editable(next,id);
            if (record.sketchedMoves == null) record.sketchedMoves = new List<int>();
            if (!record.sketchedMoves.Contains(moveId)) record.sketchedMoves.Add(moveId);
            for (int i=0;i<4;i++) if (i!=slot && record.moves[i]==moveId) record.moves[i]=0;
            record.moves[slot]=moveId;
        });
    }
    private static int[] CreateIndividualValues(string id)
    {
        // 종류별 성장 기록 하나를 사용하는 현재 모델에 맞춰 최초 값을 안정적으로 생성합니다.
        uint seed=2166136261;
        foreach(char value in id) seed=unchecked((seed^value)*16777619);
        var random=new System.Random(unchecked((int)seed)); var values=new int[6];
        for(int i=0;i<values.Length;i++) values[i]=random.Next(32); return values;
    }
    private PokemonGrowthRecord CreateLevelOne(string id)
    {
        var fresh = new PokemonGrowthRecord { id = id, experienceLedgerVersion = 1, individualValues = CreateIndividualValues(id) };
        int slot = 0;
        foreach (var learn in Catalog.Species(id).learnset)
            if (learn.level <= 1 && slot < 4 && Catalog.IsMoveReady(learn.moveId)) fresh.moves[slot++] = learn.moveId;
        return fresh;
    }
    private PokemonGrowthRecord Editable(GachaSaveData next, string id)
    {
        if (!next.owned.Exists(p => p.id == id && p.count > 0))
            throw new InvalidOperationException("보유한 포켓몬만 성장시킬 수 있습니다.");
        var record = next.growth.Find(p => p.id == id);
        if (record == null) { record = Read(id); next.growth.Add(record); }
        PrepareExperienceLedger(record);
        return record;
    }
    public void LevelUp(string id)
    {
        save.UpdateGrowth(next => {
            var record = Editable(next, id);
            if (record.level >= MaxLevel) throw new InvalidOperationException("최대 레벨입니다.");
            if (record.level >= LevelCapForProgress(next.highestStage))
                throw new InvalidOperationException($"현재 레벨 상한은 Lv.{LevelCap}입니다. {LevelCapHint}");
            int cost = LevelCost(record.level);
            if (next.growthItems < cost) throw new InvalidOperationException("경험치 아이템이 부족합니다.");
            next.growthItems -= cost;
            record.levelExperienceSpent = checked(record.levelExperienceSpent + cost);
            record.level++;
        });
    }
    public int ResetRefund(string id) => Read(id).levelExperienceSpent;
    public int ResetLevel(string id)
    {
        int refund = 0;
        save.UpdateGrowth(next => {
            var record = Editable(next, id);
            if (record.level <= 1) throw new InvalidOperationException("이미 Lv.1인 포켓몬입니다.");
            refund = record.levelExperienceSpent;
            next.growthItems = checked(next.growthItems + refund);
            record.level = 1;
            record.levelExperienceSpent = 0;
            record.moves = CreateLevelOne(id).moves;
        });
        return refund;
    }

    public void Breakthrough(string id)
    {
        save.UpdateGrowth(next => {
            var record = Editable(next, id);
            if (record.breakthrough >= MaxBreakthrough) throw new InvalidOperationException("최대 돌파입니다.");
            int cost = BreakthroughCost(record.breakthrough, save.GradeOf(id));
            var owned = next.owned.Find(p => p.id == id);
            if (owned.count - 1 < cost) throw new InvalidOperationException("돌파에 사용할 중복 포켓몬이 부족합니다.");
            owned.count -= cost;
            record.breakthrough++;
        });
    }
    public void Equip(string id, int slot, int moveId)
    {
        if (slot < 0 || slot >= 4) throw new ArgumentOutOfRangeException(nameof(slot));
        save.UpdateGrowth(next => {
            var record = Editable(next, id);
            bool unlocked = moveId == 0;
            foreach (var learn in Learnset(id))
                if (learn.moveId == moveId && learn.level <= Math.Min(record.level, LevelCapForProgress(next.highestStage))) unlocked = true;
            if (!unlocked) throw new InvalidOperationException("아직 배울 수 없는 기술입니다.");
            if (moveId != 0 && !Catalog.IsMoveReady(moveId))
                throw new InvalidOperationException("이 기술의 전투 효과는 준비 중입니다.");
            // 다른 슬롯에 있는 기술을 고르면 두 슬롯을 교환합니다.
            for (int i = 0; i < 4; i++)
                if (i != slot && moveId != 0 && record.moves[i] == moveId)
                    record.moves[i] = record.moves[slot];
            record.moves[slot] = moveId;
        });
    }
    public void AddItems(int count)
    {
        if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
        save.UpdateGrowth(next => next.growthItems = checked(next.growthItems + count));
    }

    public void InitializeAfk(long now)
    {
        if (save.State.afkLastUtc == 0)
            save.UpdateGrowth(next => next.afkLastUtc = now);
    }
    public long AfkElapsed(long now) => Math.Min(AfkLimitSeconds, Math.Max(0, now - save.State.afkLastUtc));
    public int PendingAfk(long now)
    {
        if (save.State.afkLastUtc == 0) return 0;
        return (int)((AfkElapsed(now) * AfkExperiencePerHour + save.State.afkRemainder) / 3600);
    }
    public int PendingAfkBalls(long now)
    {
        if (save.State.afkLastUtc == 0) return 0;
        return checked((int)((AfkElapsed(now) * AfkBallsPerHour + save.State.afkBallRemainder) / 3600));
    }
    private static int SettleAfk(GachaSaveData next, long now)
    {
        if (next.afkLastUtc == 0) { next.afkLastUtc = now; return 0; }
        if (now < next.afkLastUtc) return 0;
        long elapsed = Math.Min(AfkLimitSeconds, now - next.afkLastUtc);
        long earned = elapsed * ExperiencePerHour(next.highestStage) + next.afkRemainder;
        int items = checked((int)(earned / 3600));
        next.growthItems = checked(next.growthItems + items);
        next.afkRemainder = earned % 3600;
        long ballEarned = elapsed * BallsPerHour(next.highestStage) + next.afkBallRemainder;
        next.currency = checked(next.currency + (int)(ballEarned / 3600));
        next.afkBallRemainder = ballEarned % 3600;
        next.afkLastUtc = now;
        return items;
    }
    public int ClaimAfk(long now)
    {
        int claimed = 0;
        save.UpdateGrowth(next => claimed = SettleAfk(next, now));
        return claimed;
    }
    // 스테이지 전투 승리 시 호출합니다. 이전 속도로 쌓인 보상을 먼저 정산합니다.
    public void RecordStageClear(int stage, long now, int bonusCoins = 0)
    {
        if (stage < 1 || stage > StageDesign.MaxStage) throw new ArgumentOutOfRangeException(nameof(stage));
        if (bonusCoins < 0) throw new ArgumentOutOfRangeException(nameof(bonusCoins));
        save.UpdateGrowth(next => {
            if (stage > next.highestStage + 1) throw new InvalidOperationException("이전 스테이지를 먼저 완료하세요.");
            if (stage <= next.highestStage) return;
            SettleAfk(next, now);
            next.highestStage = stage;
            next.growthItems = checked(next.growthItems + StageExperienceReward(stage));
            next.currency = checked(next.currency + StageBallReward(stage) + PayDayBallReward(bonusCoins));
        });
    }
}
