using System;
using System.Collections.Generic;

public static class PartyFormation
{
    public const int MaxMembers = 3;
    public static void Validate(IList<string> ids, GachaPokemon[] pool, GachaSaveData state)
    {
        if (ids == null || ids.Count == 0 || ids.Count > MaxMembers)
            throw new InvalidOperationException("파티는 1~3마리로 편성하세요.");
        var unique = new HashSet<string>();
        foreach (string id in ids)
        {
            if (string.IsNullOrWhiteSpace(id) || !unique.Add(id))
                throw new InvalidOperationException("같은 종류는 한 번만 편성할 수 있습니다.");
            if (Array.Find(pool, p => p.id == id) == null || !state.owned.Exists(p => p.id == id && p.count > 0))
                throw new InvalidOperationException("보유한 포켓몬만 편성할 수 있습니다.");
        }
    }
    public static List<string> Restore(GachaPokemon[] pool, GachaSaveData state)
    {
        var ids = new List<string>();
        if (state.party == null) return ids;
        foreach (string id in state.party)
            if (ids.Count < MaxMembers && !ids.Contains(id) && Array.Find(pool, p => p.id == id) != null &&
                state.owned.Exists(p => p.id == id && p.count > 0)) ids.Add(id);
        return ids;
    }
}

// 씬 이동 직전에 결정한 전투 정보를 전달합니다. 보유/성장 저장은 별도 파일입니다.
public sealed class StageBattleRequest
{
    public int Stage;
    public GachaSettings Settings;
    public List<GachaPokemon> Members;
    public List<PokemonGrowthRecord> Growth;
    public PokemonGrowthCatalog Catalog;
    public GachaPokemon Enemy;
    public List<StageEnemy> Enemies;
    public static StageBattleRequest Pending;

    public static StageBattleRequest Create(GachaSettings settings, GachaSaveData state, PokemonGrowthService growth, IList<string> ids)
    {
        PartyFormation.Validate(ids, settings.pool, state);
        var request = new StageBattleRequest {
            Stage = StageDesign.NextStage(state.highestStage), Settings = settings, Catalog = growth.Catalog,
            Members = new List<GachaPokemon>(), Growth = new List<PokemonGrowthRecord>() };
        foreach (string id in ids)
        {
            request.Members.Add(Array.Find(settings.pool, p => p.id == id));
            request.Growth.Add(growth.ReadForBattle(id));
        }
        request.Enemies = StageDesign.Build(request.Stage, settings.pool, growth.Catalog);
        request.Enemy = request.Enemies[0].Pokemon;
        return request;
    }
}
