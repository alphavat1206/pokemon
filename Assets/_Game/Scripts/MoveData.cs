using UnityEngine;

// 기술의 물리 / 특수 / 변화 분류입니다.
public enum MoveCategory
{
    Physical,
    Special,
    Status
}

// 이번에 실제로 구현할 기술 효과입니다.
public enum MoveEffect
{
    Damage,
    Heal,
    Empty,
    NoEffect,
    Transform,
    FixedDamage
}

// 속성 
public enum MoveType
{
    Normal,
    Fire,
    Water,
    Electric,
    Grass,
    Ice,
    Fighting,
    Poison,
    Ground,
    Flying,
    Psychic,
    Bug,
    Rock,
    Ghost,
    Dragon,
    Dark,
    Steel,
    Fairy
}

[CreateAssetMenu(
    fileName = "NewMove",
    menuName = "Game Data/Move")]
public class MoveData : ScriptableObject
{
    public string moveName;
    public MoveType type = MoveType.Normal;

    public MoveCategory category = MoveCategory.Physical;
    public MoveEffect effect = MoveEffect.Damage;

    [Min(0)]
    public int power = 40;

    public bool requiresAccuracyCheck = true;

    [Range(0, 100)]
    public int accuracy = 100;

    [Min(1)]
    public int maxPP = 20;

    [Min(0)]
    public int healAmount = 0;
    public int fixedDamage = 0;
    [System.NonSerialized] public GrowthMove definition;
}
