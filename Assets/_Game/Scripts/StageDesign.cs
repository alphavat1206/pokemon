using System;
using System.Collections.Generic;

public sealed class StageEnemy
{
    public GachaPokemon Pokemon;
    public int Level, Breakthrough;
    public int BonusPercent;
    public bool IsBoss;
}
public static class StageDesign
{
    public const int MaxStage = 150;
    public static int EnemyCount(int stage)
    {
        ValidateNumber(stage);
        return stage <= 20 ? 1 : stage <= 50 ? 2 : 3;
    }
    public static int BaseLevel(int stage)
    {
        ValidateNumber(stage);
        // 1~100의 기존 레벨은 유지하고 101~150에서 Lv.80부터 100까지 올립니다.
        return stage <= 100 ? 1 + (stage - 1) * 79 / 99 : 80 + (stage - 100) * 20 / 50;
    }
    public static bool IsBossStage(int stage) { ValidateNumber(stage); return stage % 10 == 0; }
    public static int NextStage(int highestClear)
    {
        if (highestClear >= MaxStage) throw new InvalidOperationException($"{MaxStage}스테이지를 모두 완료했습니다.");
        return Math.Max(1, highestClear + 1);
    }
    private static void ValidateNumber(int stage)
    {
        if (stage < 1 || stage > MaxStage) throw new ArgumentOutOfRangeException(nameof(stage));
    }
    private static int Total(GrowthSpecies species) => species.hp + species.attack + species.defense + species.specialAttack + species.specialDefense + species.speed;
    public static List<StageEnemy> Build(int stage, GachaPokemon[] pool, PokemonGrowthCatalog catalog)
    {
        ValidateNumber(stage);
        if (pool == null || pool.Length == 0) throw new InvalidOperationException("스테이지 포켓몬 후보가 없습니다.");
        // 신규 세대의 수집 추가가 기존 적 구성과 난이도를 바꾸지 않게 유지합니다.
        pool = PokemonGenerationCatalog.Filter(pool, 1);
        if (pool.Length == 0) throw new InvalidOperationException("1세대 스테이지 후보가 없습니다.");
        int count = EnemyCount(stage);
        var result = new List<StageEnemy>(); var used = new HashSet<string>();
        int tier = stage <= 30 ? 0 : stage <= 70 ? 1 : 2;
        for (int slot = 0; slot < count; slot++)
        {
            bool boss = IsBossStage(stage) && slot == count - 1;
            int grade = boss ? tier : stage <= 30 ? 0 : stage <= 70 ? (stage + slot) % 2 : 1;
            if (stage >= 80 && slot == count - 1) grade = boss && stage >= 90 ? 3 : 2;
            if (stage > 100)
            {
                if (stage <= 120) grade = slot == count - 1 ? 2 : 1;
                else if (stage <= 140) grade = slot == 0 ? 1 : 2;
                else grade = slot == count - 1 ? 3 : 2;
                if (boss) grade = 3;
            }
            GachaPokemon pokemon = null;
            if (stage == 100)
            {
                string[] finale = { "nidoking", "arcanine", "mewtwo" };
                pokemon = Array.Find(pool, p => p.id == finale[slot]);
            }
            else if (stage == MaxStage)
            {
                string[] finale = { "snorlax", "dragonite", "mewtwo" };
                pokemon = Array.Find(pool, p => p.id == finale[slot]);
            }
            if (pokemon == null)
            {
                int budget = stage <= 100 ? 260 + stage * 2 : 480 + (stage - 100) * 2;
                var candidates = new List<GachaPokemon>();
                foreach (var p in pool)
                {
                    int total = Total(catalog.Species(p.id));
                    if (!used.Contains(p.id) && (int)p.grade == grade && total <= budget + 60 && total >= budget - 90) candidates.Add(p);
                }
                if (candidates.Count == 0)
                    foreach (var p in pool) if (!used.Contains(p.id) && (int)p.grade == grade) candidates.Add(p);
                if (candidates.Count == 0)
                    foreach (var p in pool) if (!used.Contains(p.id)) candidates.Add(p);
                if (candidates.Count == 0) foreach(var p in pool)candidates.Add(p);
                candidates.Sort((a,b) => string.CompareOrdinal(a.id,b.id));
                pokemon = candidates[new Random(stage * 7919 + slot * 104729).Next(candidates.Count)];
            }
            used.Add(pokemon.id);
            result.Add(new StageEnemy { Pokemon = pokemon, Level = BaseLevel(stage),
                Breakthrough = 0,
                BonusPercent = boss ? 5 + Math.Max(0, stage - 100) / 10 : 0, IsBoss = boss });
        }
        return result;
    }
    public static int Scale(int stat, StageEnemy enemy) => checked(stat * (100 + enemy.BonusPercent) / 100);
}
