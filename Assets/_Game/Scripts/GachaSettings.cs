using System;
using UnityEngine;
using UnityEngine.Serialization;

// 숫자를 유지해서 기존 설정/저장의 등급 순서와 호환합니다.
public enum GachaGrade { Rare = 0, Epic = 1, Unique = 2, Legendary = 3, Mythic = 4 }

[Serializable]
public class GachaRules
{
    [Min(1)] public int costPerDraw = 1;
    [Min(0)] public int startingCurrency = 20;
    [Min(0)] public double rareWeight = 80;
    [Min(0)] public double epicWeight = 19;
    [Min(0)] public double uniqueWeight = 0.8;
    [Min(0)] public double legendaryWeight = 0.1;
    [Min(0)] public double mythicWeight = 0.1;
    [Min(1)] public int legendaryGuaranteedDraw = 200;
    [Min(1)] public int uniqueGuaranteedDraw = 100;
    public double TotalWeight => rareWeight + epicWeight + uniqueWeight + legendaryWeight + mythicWeight;

    public double GetGradeWeight(GachaGrade grade)
    {
        switch (grade)
        {
            case GachaGrade.Rare: return rareWeight;
            case GachaGrade.Epic: return epicWeight;
            case GachaGrade.Unique: return uniqueWeight;
            case GachaGrade.Legendary: return legendaryWeight;
            case GachaGrade.Mythic: return mythicWeight;
            default: throw new ArgumentOutOfRangeException(nameof(grade));
        }
    }

    public bool IsLegendaryGuaranteed(int misses)
    {
        return misses >= legendaryGuaranteedDraw - 1;
    }

    public bool IsUniqueGuaranteed(int misses) => misses >= uniqueGuaranteedDraw - 1;

    // 두 등급의 천장은 독립적입니다. 같은 뽑기에 도달하면 레전드리가 우선입니다.
    public double GetGradeProbability(GachaGrade grade, int misses = 0, int uniqueMisses = 0)
    {
        if (IsLegendaryGuaranteed(misses))
            return grade == GachaGrade.Legendary ? 1 : 0;
        if (IsUniqueGuaranteed(uniqueMisses))
            return grade == GachaGrade.Unique ? 1 : 0;
        return GetGradeWeight(grade) / TotalWeight;
    }
    public double GetNextLegendaryProbability(int misses, int uniqueMisses = 0)
    {
        return GetGradeProbability(GachaGrade.Legendary, misses, uniqueMisses);
    }

}

[Serializable]
public class GachaPokemon
{
    public string id;
    public string displayName;
    public Sprite sprite;
    public Sprite backSprite;
    public GachaGrade grade;
    public MoveType type = MoveType.Normal;

    public string TypeName => PokemonTypeNames.Get(type);
}

public static class PokemonTypeNames
{
    private static readonly string[] names =
    {
        "노말", "불꽃", "물", "전기", "풀", "얼음", "격투", "독", "땅",
        "비행", "에스퍼", "벌레", "바위", "고스트", "드래곤", "악", "강철", "페어리"
    };

    public static string Get(MoveType type)
    {
        int index = (int)type;
        return index >= 0 && index < names.Length ? names[index] : "알 수 없음";
    }
}

[CreateAssetMenu(fileName = "GachaSettings", menuName = "Game Data/Gacha Settings")]
public class GachaSettings : ScriptableObject
{
    public GachaRules rules = new GachaRules();
    public GachaPokemon[] pool = new GachaPokemon[0];
}
