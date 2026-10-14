using System;
using System.Collections.Generic;
using UnityEngine;

public static class BattleMoveFactory
{
    public static MoveData[] Create(PokemonGrowthCatalog catalog, PokemonGrowthRecord record, int maxHP, List<MoveData> owned)
    {
        var result = new MoveData[4];
        for (int i = 0; i < 4; i++)
        {
            var move = ScriptableObject.CreateInstance<MoveData>(); owned.Add(move); result[i] = move;
            int id = record.moves[i];
            if (id == 0) { move.moveName = "-"; move.effect = MoveEffect.Empty; continue; }
            var definition = BattleTechniqueEngine.ResolveHiddenPower(catalog.Move(id), record.individualValues);
            if (definition.effectId > 0 && !BattleTechniqueEngine.Supports(definition.effectId))
                throw new InvalidOperationException("기술 효과가 등록되지 않았습니다: " + definition.name);
            move.definition = definition;
            move.moveName = definition.name;
            move.type = (MoveType)Enum.Parse(typeof(MoveType), definition.type, true);
            move.category = definition.category == "물리" ? MoveCategory.Physical : definition.category == "특수" ? MoveCategory.Special : MoveCategory.Status;
            move.power = definition.power; move.maxPP = definition.pp; move.accuracy = definition.accuracy;
            move.requiresAccuracyCheck = definition.accuracy > 0;
            move.effect = definition.category != "변화" ? MoveEffect.Damage : MoveEffect.NoEffect;
            if (id == 105 || id == 135) { move.effect = MoveEffect.Heal; move.healAmount = Math.Max(1, maxHP / 2); }
            if (id == 144) move.effect = MoveEffect.Transform;
            if (id == 49 || id == 82 || id == 69 || id == 101)
            {
                move.effect = MoveEffect.FixedDamage;
                move.fixedDamage = id == 49 ? 20 : id == 82 ? 40 : record.level;
            }
        }
        return result;
    }
    public static PokemonGrowthRecord EnemyRecord(GrowthSpecies species, int level, PokemonGrowthCatalog catalog = null)
    {
        var record = new PokemonGrowthRecord { id = species.id, level = level };
        var available = new List<int>();
        foreach (var learned in species.learnset)
            if (learned.level <= level && (catalog == null || catalog.IsMoveReady(learned.moveId))) available.Add(learned.moveId);
        int start = Math.Max(0, available.Count - 4);
        for (int i = start; i < available.Count; i++) record.moves[i - start] = available[i];
        return record;
    }
}
