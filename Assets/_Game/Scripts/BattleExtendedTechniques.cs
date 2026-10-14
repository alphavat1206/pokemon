using System;
using System.Collections.Generic;

public enum BattleWeather { None, Rain, Sun, Sand }

public sealed partial class BattleFighter
{
    public string SpeciesId;
    public int BaseAttack;
    // HP / 공격 / 방어 / 스피드 / 특공 / 특방 순서. 기존 저장은 31로 호환합니다.
    public int[] IndividualValues = { 31, 31, 31, 31, 31, 31 };
    public int LastSpecialDamage, BideTurns, BideDamage, RolloutStep, HitIndex, PresentPower;
    public int EncoreTurns, EncoreMove, PerishTurns, LockOnTurns, StallCount;
    public int SketchMoveId, SketchSlot = -1;
    public bool Protect, Endure, Curse, DestinyBond, Identified, DefenseCurled, Switching, TemporaryMoves;
    public BattleFighter TrapSource, BindSource, LockOnTarget;
    public string LastHitType;
    public void ClearExtendedVolatiles()
    {
        LastSpecialDamage = BideTurns = BideDamage = RolloutStep = EncoreTurns = EncoreMove = PerishTurns = LockOnTurns = StallCount = 0;
        Protect = Endure = Curse = DestinyBond = Identified = DefenseCurled = Switching = false;
        TrapSource = BindSource = LockOnTarget = null; LastHitType = null;
        if (TemporaryMoves) { Moves = OriginalMoves; TemporaryMoves = false; }
    }
}

public sealed class BatonPassState
{
    public int[] Stages;
    public int SubstituteHP, ConfusionTurns, PerishTurns, CriticalBoost;
    public bool LeechSeed, Curse;
    public int LockOnTurns;
    public BattleFighter LockOnTarget;
}

public sealed partial class BattleTechniqueEngine
{
    public BattleWeather Weather { get; private set; }
    public int WeatherTurns { get; private set; }
    public bool SwitchUser { get; private set; }
    public string WeatherLabel => Weather == BattleWeather.None ? "" : (Weather == BattleWeather.Rain ? "비" : Weather == BattleWeather.Sun ? "쾌청" : "모래바람") + " " + WeatherTurns + "턴";
    private readonly int[] spikes = new int[2], safeguard = new int[2];
    private readonly BattleFighter[][] teams = new BattleFighter[2][];
    private readonly BattleFighter[] active = new BattleFighter[2];
    private readonly FutureAttack[] future = new FutureAttack[2];
    private sealed class FutureAttack { public int Turns; public BattleFighter Source; public GrowthMove Move; }
    public void BindTeams(BattleFighter[] allies, BattleFighter[] enemies) { teams[0] = allies; teams[1] = enemies; }
    private BattleFighter[] Team(BattleFighter actor) => teams[actor.Side] ?? new[] { actor };
    public static bool ExtendedSupports(int effect)
    {
        switch (effect)
        {
            case 25: case 27: case 59: case 70: case 74: case 83: case 89: case 91: case 92: case 93: case 94: case 95: case 96: case 99: case 100: case 101: case 102: case 103: case 105: case 107: case 110: case 112: case 113: case 114: case 115: case 116: case 117: case 118: case 119: case 123: case 125: case 126: case 128: case 129: case 130: case 133: case 136: case 137: case 138: case 139: case 140: case 141: case 144: case 145: case 147: case 149: case 155: return true;
            default: return false;
        }
    }
    private static bool ExtendedDamage(int effect)
    {
        switch (effect)
        {
            case 70: case 74: case 93: case 100: case 102: case 105: case 118: case 123: case 126: case 129: case 130: case 136: case 139: case 140: case 141: case 145: case 147: case 155: return true;
            default: return false;
        }
    }
    public MoveSlot ForcedSlot(BattleFighter actor)
    {
        if (actor.LockedSlot != null) return actor.LockedSlot;
        if (actor.EncoreTurns > 0)
            foreach (var slot in actor.Moves)
                if (slot.Data.definition?.id == actor.EncoreMove && slot.CanUse) return slot;
        return null;
    }
    private bool ExtendedUsable(BattleFighter actor, MoveSlot slot)
    {
        if (slot == null) return false;
        if (actor.EncoreTurns > 0)
        {
            MoveSlot forced = ForcedSlot(actor);
            if (forced != null && slot != forced) return false;
        }
        return true;
    }
    private void BeginExtendedTurn(BattleFighter a, BattleFighter b)
    {
        foreach (var unit in new[] { a, b })
        {
            active[unit.Side] = unit;
            unit.Protect = unit.Endure = false; unit.LastSpecialDamage = 0;
            if (unit.TrapSource != null && (unit.TrapSource.HP <= 0 || active[unit.TrapSource.Side] != unit.TrapSource)) unit.TrapSource = null;
            if (unit.BindSource != null && (unit.BindSource.HP <= 0 || active[unit.BindSource.Side] != unit.BindSource)) { unit.BindSource = null; unit.BindTurns = 0; }
        }
    }
    private bool NeedsCharge(GrowthMove move) => move.effectId == 76 || move.effectId == 146 || move.effectId == 257 || (move.effectId == 152 && Weather != BattleWeather.Sun);
    private void CancelRolling(BattleFighter actor)
    {
        if (actor.RolloutStep > 0) { actor.RolloutStep = 0; actor.LockedSlot = null; actor.ChargedMove = null; }
    }
    private bool HandleBide(BattleFighter actor, BattleFighter target)
    {
        if (actor.BideTurns <= 0) return false;
        actor.BideTurns--;
        if (actor.BideTurns > 0) { Say(actor.Name + "은 공격을 참고 있다!"); return true; }
        actor.LockedSlot = null; actor.ChargedMove = null;
        if (actor.BideDamage == 0) Say("되돌려 줄 피해가 없어 실패했다!");
        else
        {
            int before = target.HP;
            Hurt(target, actor.BideDamage * 2, false);
            AfterHit(actor, target, catalog.Move(117), before, false);
            Say("참았던 피해를 되돌려 주었다!");
        }
        actor.BideDamage = 0; return true;
    }
    private bool IsProtected(BattleFighter actor, BattleFighter target, GrowthMove move)
    {
        if (!target.Protect || move.target == 7 || move.target == 4 || move.effectId == 26 || move.effectId == 110 || move.effectId == 115 || move.effectId == 113 || move.effectId == 149) return false;
        Say(target.Name + "은 공격으로부터 몸을 지켰다!"); CancelRolling(actor); return true;
    }
    private static bool CanMetronomeCall(GrowthMove move) => move.effectId != 84 && move.effectId != 10 && move.effectId != 83 && move.effectId != 96 &&
        move.effectId != 99 && move.effectId != 145 && move.effectId != 90 && move.effectId != 27 && move.effectId != 117;
    private static bool BypassesSubstitute(GrowthMove move) => SoundMove(move) || move.effectId == 83 || move.effectId == 96 || move.effectId == 91 || move.effectId == 101 || move.effectId == 114 || move.effectId == 144;
    private static bool SoundMove(GrowthMove move) => move.id == 45 || move.id == 46 || move.id == 47 || move.id == 48 || move.id == 103 || move.id == 173 || move.id == 195 || move.id == 215;
    private bool ExtendedApply(BattleFighter actor, BattleFighter target, GrowthMove move)
    {
        switch (move.effectId)
        {
            case 25: case 59: ApplyStages(target, move, actor); return true;
            case 27:
                actor.BideTurns = 2; actor.BideDamage = 0; actor.LockedSlot = actor.ExecutingSlot; actor.ChargedMove = move;
                Say("공격을 참기 시작했다!"); return true;
            case 83: case 96: CopyTechnique(actor, target, move.effectId == 96); return true;
            case 89:
                int hp = target.HP; Hurt(target, Math.Max(1, actor.Level * Roll(5, 15) / 10), false);
                AfterHit(actor, target, move, hp, false); return true;
            case 91:
                MoveSlot last = FindSlot(target, target.LastMove?.id ?? 0);
                if (last == null || !last.CanUse || target.LastMove.effectId == 91 || target.LastMove.effectId == 96 || target.LockedSlot != null) Say("앙코르가 실패했다!");
                else { target.EncoreMove = target.LastMove.id; target.EncoreTurns = 3; Say("같은 기술을 반복하게 되었다!"); } return true;
            case 92:
                int average = (actor.HP + target.HP) / 2;
                actor.HP = Math.Min(actor.MaxHP, average); target.HP = Math.Min(target.MaxHP, average); Say("서로의 체력을 나누었다!"); return true;
            case 94:
                if (target.LastMove == null && actor.LastHitType == null) { Say("변경할 타입의 기준이 없다!"); return true; }
                string attackType = actor.LastHitType ?? target.LastMove.type;
                var choices = new List<string>();
                foreach (string type in new[] { "normal", "fire", "water", "electric", "grass", "ice", "fighting", "poison", "ground", "flying", "psychic", "bug", "rock", "ghost", "dragon", "dark", "steel", "fairy" })
                    if (!actor.HasType(type) && TypeFactor(attackType, type) < 1) choices.Add(type);
                if (choices.Count == 0) Say("텍스처2가 실패했다!");
                else { actor.Type = choices[random.Next(choices.Count)]; actor.Types = new[] { actor.Type }; Say("상대 기술을 견디는 타입으로 바뀌었다!"); } return true;
            case 95: actor.LockOnTarget = target; actor.LockOnTurns = 2; Say("상대에게 조준을 맞췄다!"); return true;
            case 99:
                if (actor.DestinyBond) { actor.DestinyBond = false; Say("길동무를 연속으로 사용할 수 없다!"); }
                else { actor.DestinyBond = true; Say("상대를 길동무로 삼으려 한다!"); } return true;
            case 101:
                var used = FindSlot(target, target.LastMove?.id ?? 0);
                if (used == null || used.CurrentPP == 0) Say("원한이 실패했다!");
                else { used.DrainPP(4); Say("상대 기술의 PP가 줄었다!"); } return true;
            case 103:
                foreach (var ally in Team(actor))
                    if (ally.HP > 0) { ally.Ailment = BattleAilment.None; ally.SleepTurns = 0; }
                Say("아군의 상태 이상을 치료했다!"); return true;
            case 107:
                if (target.TrapSource != null) Say("상대는 이미 교체가 막혀 있다!");
                else { target.TrapSource = actor; Say("상대가 도망칠 수 없게 되었다!"); } return true;
            case 110:
                if (actor.HasType("ghost"))
                {
                    if (target.Curse) Say("이미 저주를 받고 있다!");
                    else { actor.HP = Math.Max(0, actor.HP - Math.Max(1, actor.MaxHP / 2)); target.Curse = true; Say("상대에게 저주를 걸었다!"); }
                }
                else { ChangeStage(actor, 6, -1); ChangeStage(actor, 2, 1); ChangeStage(actor, 3, 1); } return true;
            case 112: case 117:
                bool success = Chance(100.0 / Math.Pow(3, actor.StallCount)); actor.StallCount++;
                if (!success) Say("연속 방어가 실패했다!");
                else if (move.effectId == 112) { actor.Protect = true; Say("공격에 대비해 몸을 지켰다!"); }
                else { actor.Endure = true; Say("쓰러지지 않고 버틸 준비를 했다!"); } return true;
            case 113:
                if (spikes[target.Side] >= 3) Say("압정은 더 쌓을 수 없다!");
                else { spikes[target.Side]++; Say("상대 진영에 압정을 뿌렸다!"); } return true;
            case 114: target.Identified = true; Say("상대의 정체를 꿰뚫어 보았다!"); return true;
            case 115:
                if (actor.PerishTurns == 0) actor.PerishTurns = 4;
                if (target.PerishTurns == 0) target.PerishTurns = 4;
                Say("멸망의 카운트가 시작되었다!"); return true;
            case 116: SetWeather(BattleWeather.Sand); return true;
            case 119:
                ChangeStage(target, 2, 2);
                if (target.ConfusionTurns == 0 && safeguard[target.Side] == 0) { target.ConfusionTurns = Roll(2, 5); Say("상대가 혼란에 빠졌다!"); } return true;
            case 125: safeguard[actor.Side] = 5; Say("신비의부적이 아군을 감쌌다!"); return true;
            case 128:
                bool replacement = false;
                foreach (var ally in Team(actor)) if (ally != actor && ally.HP > 0) replacement = true;
                if (replacement) { SwitchUser = true; Say("다음 포켓몬에게 효과를 넘긴다!"); }
                else Say("배턴을 받을 포켓몬이 없다!"); return true;
            case 133:
                Heal(actor, Weather == BattleWeather.Sun ? actor.MaxHP * 2 / 3 : Weather == BattleWeather.None ? actor.MaxHP / 2 : actor.MaxHP / 4); return true;
            case 137: SetWeather(BattleWeather.Rain); return true;
            case 138: SetWeather(BattleWeather.Sun); return true;
            case 144: actor.Stages = (int[])target.Stages.Clone(); actor.CriticalBoost = target.CriticalBoost; Say("상대의 능력 변화를 복사했다!"); return true;
            case 149:
                if (future[target.Side] != null) Say("이미 미래의 공격이 예고되어 있다!");
                else
                {
                    var snapshot = new BattleFighter { Name = actor.Name, Level = actor.Level, Side = actor.Side, HP = actor.HP, MaxHP = actor.MaxHP, Type = actor.Type,
                        Types = actor.Types == null ? null : (string[])actor.Types.Clone(), Stats = (int[])actor.Stats.Clone(), Stages = (int[])actor.Stages.Clone(), Ailment = actor.Ailment };
                    future[target.Side] = new FutureAttack { Turns = 3, Source = snapshot, Move = move }; Say("미래의 공격을 예고했다!");
                } return true;
        }
        return false;
    }
    private void SetWeather(BattleWeather weather) { Weather = weather; WeatherTurns = 5; Say("날씨가 " + WeatherLabel + "로 바뀌었다!"); }
    private static MoveSlot FindSlot(BattleFighter actor, int id)
    {
        if (id == 0 || actor.Moves == null) return null;
        foreach (var slot in actor.Moves) if (slot.Data.definition?.id == id) return slot;
        return null;
    }
    private void CopyTechnique(BattleFighter actor, BattleFighter target, bool permanent)
    {
        GrowthMove copied = target.LastMove;
        if (copied == null || copied.id == 165 || copied.id == 166 || (!permanent && (copied.id == 102 || copied.id == 118)) || actor.Transformed || FindSlot(actor, copied.id) != null)
        { Say("복사할 수 있는 기술이 없다!"); return; }
        int index = Array.IndexOf(actor.Moves, actor.ExecutingSlot);
        if (index < 0) { Say("기술 슬롯을 찾지 못했다!"); return; }
        var source = FindSlot(target, copied.id);
        if (source == null) { Say("상대의 기술을 찾지 못했다!"); return; }
        MoveSlot copy = clone(source); copy.Data.definition = ResolveMoveType(actor, copied); copy.Data.moveName = copied.name;
        copy.Data.type = (MoveType)Enum.Parse(typeof(MoveType), copy.Data.definition.type, true);
        copy.Data.maxPP = permanent ? copied.pp : 5;
        copy = new MoveSlot(copy.Data);
        actor.Moves = (MoveSlot[])actor.Moves.Clone(); actor.Moves[index] = copy;
        if (permanent)
        {
            actor.OriginalMoves = (MoveSlot[])actor.OriginalMoves.Clone(); actor.OriginalMoves[index] = copy;
            actor.SketchMoveId = copied.id; actor.SketchSlot = index; Say("스케치로 " + copied.name + "을 배웠다!");
        }
        else { actor.TemporaryMoves = true; Say("흉내내기로 " + copied.name + "을 복사했다!"); }
    }
    private GrowthMove ResolveMoveType(BattleFighter actor, GrowthMove move) => ResolveHiddenPower(move, actor.IndividualValues);
    public static GrowthMove ResolveHiddenPower(GrowthMove move, int[] values)
    {
        if (move.effectId != 136) return move;
        int bits = 0;
        for (int i = 0; i < 6; i++) bits |= (((values != null && values.Length == 6 ? values[i] : 31) & 1) << i);
        string type = new[] { "fighting", "flying", "poison", "ground", "rock", "bug", "ghost", "steel", "fire", "water", "grass", "electric", "psychic", "ice", "dragon", "dark" }[bits * 15 / 63];
        return new GrowthMove { id = move.id, name = move.name, type = type, category = move.category, power = move.power, accuracy = move.accuracy, pp = move.pp,
            effectId = move.effectId, priority = move.priority, target = move.target, effectChance = move.effectChance, meta = move.meta, statChanges = move.statChanges };
    }
    private int ExtendedPower(BattleFighter actor, BattleFighter target, GrowthMove move, int power)
    {
        switch (move.effectId)
        {
            case 100:
                int ratio = actor.HP * 48 / Math.Max(1, actor.MaxHP);
                return ratio <= 1 ? 200 : ratio <= 4 ? 150 : ratio <= 9 ? 100 : ratio <= 16 ? 80 : ratio <= 32 ? 40 : 20;
            case 123: return actor.PresentPower;
            case 105: return Math.Max(1, power) * (actor.HitIndex + 1);
            case 118: return power * (1 << Math.Min(4, actor.RolloutStep)) * (actor.DefenseCurled ? 2 : 1);
            case 129: return power * (target.Switching ? 2 : 1);
            case 155:
                var members = BeatUpMembers(actor); var member = members[Math.Min(actor.HitIndex, members.Count - 1)];
                return Math.Max(1, member.BaseAttack / 10 + 5);
            default: return power;
        }
    }
    private List<BattleFighter> BeatUpMembers(BattleFighter actor)
    {
        var result = new List<BattleFighter>(); foreach (var ally in Team(actor)) if (ally.HP > 0 && ally.Ailment == BattleAilment.None) result.Add(ally);
        return result;
    }
    private double WeatherDamage(GrowthMove move)
    {
        if (move.effectId == 152 && (Weather == BattleWeather.Rain || Weather == BattleWeather.Sand)) return .5;
        if (Weather == BattleWeather.Rain) return move.type == "water" ? 1.5 : move.type == "fire" ? .5 : 1;
        if (Weather == BattleWeather.Sun) return move.type == "fire" ? 1.5 : move.type == "water" ? .5 : 1;
        return 1;
    }
    private void AfterHit(BattleFighter actor, BattleFighter target, GrowthMove move, int beforeHP, bool substitute)
    {
        int actual = Math.Max(0, beforeHP - target.HP);
        if (actual > 0)
        {
            target.LastHitType = move.type;
            if (move.category == "특수") target.LastSpecialDamage += actual;
            if (target.BideTurns > 0) target.BideDamage += actual;
        }
        if (target.HP == 0 && beforeHP > 0 && target.DestinyBond) { actor.HP = 0; Say("길동무로 함께 쓰러졌다!"); }
        if (actual > 0 || substitute)
        {
            if (move.effectId == 130)
            {
                actor.LeechSeed = false; actor.BindTurns = 0; actor.BindSource = null; spikes[actor.Side] = 0;
                ChangeStage(actor, 6, 1); Say("회전하며 씨와 압정을 제거했다!");
            }
        }
    }
    private void ExtendedSecondary(BattleFighter actor, BattleFighter target, GrowthMove move)
    {
        if (!Chance(move.effectChance)) return;
        switch (move.effectId)
        {
            case 70: case 74: ApplyStages(target, move, actor); break;
            case 93: case 147: target.Flinch = true; break;
            case 126: Ailment(target, BattleAilment.Burn, move); break;
            case 139: ChangeStage(actor, 3, 1); break;
            case 140: ChangeStage(actor, 2, 1); break;
            case 141: for (int stat = 2; stat <= 6; stat++) ChangeStage(actor, stat, 1); break;
        }
    }
    private void FinishRolling(BattleFighter actor, GrowthMove move)
    {
        if (move.effectId != 118) return;
        actor.RolloutStep++;
        if (actor.RolloutStep < 5 && actor.ExecutingSlot.CanUse && actor.HP > 0) { actor.LockedSlot = actor.ExecutingSlot; actor.ChargedMove = move; }
        else { actor.RolloutStep = 0; actor.LockedSlot = null; actor.ChargedMove = null; }
    }
    public void OnEnter(BattleFighter unit)
    {
        active[unit.Side] = unit;
        if (spikes[unit.Side] > 0 && !unit.HasType("flying"))
        {
            int damage = unit.MaxHP / (spikes[unit.Side] == 1 ? 8 : spikes[unit.Side] == 2 ? 6 : 4);
            unit.HP = Math.Max(0, unit.HP - Math.Max(1, damage)); Say(unit.Name + "은 압정을 밟았다!");
        }
    }
    public void OnLeave(BattleFighter unit)
    {
        foreach (var team in teams)
            if (team != null) foreach (var member in team)
            {
                if (member.LockOnTarget == unit) { member.LockOnTarget = null; member.LockOnTurns = 0; }
                if (member.TrapSource == unit) member.TrapSource = null;
                if (member.BindSource == unit) { member.BindSource = null; member.BindTurns = 0; }
            }
        unit.LeaveBattlefield(); active[unit.Side] = null;
    }
    public BatonPassState CaptureBaton(BattleFighter actor) => new BatonPassState { Stages = (int[])actor.Stages.Clone(), SubstituteHP = actor.SubstituteHP,
        ConfusionTurns = actor.ConfusionTurns, PerishTurns = actor.PerishTurns, CriticalBoost = actor.CriticalBoost, LeechSeed = actor.LeechSeed, Curse = actor.Curse, LockOnTurns = actor.LockOnTurns, LockOnTarget = actor.LockOnTarget };
    public void ReceiveBaton(BattleFighter target, BatonPassState pass)
    {
        target.Stages = (int[])pass.Stages.Clone(); target.SubstituteHP = pass.SubstituteHP; target.ConfusionTurns = pass.ConfusionTurns;
        target.PerishTurns = pass.PerishTurns; target.CriticalBoost = pass.CriticalBoost; target.LeechSeed = pass.LeechSeed; target.Curse = pass.Curse; target.LockOnTurns = pass.LockOnTurns; target.LockOnTarget = pass.LockOnTarget;
    }
    private void ExtendedResidual(BattleFighter unit)
    {
        if (unit.HP > 0 && unit.Curse) { unit.HP = Math.Max(0, unit.HP - Math.Max(1, unit.MaxHP / 4)); Say(unit.Name + "은 저주의 피해를 받았다!"); }
        if (unit.HP > 0 && Weather == BattleWeather.Sand && !unit.HasType("rock") && !unit.HasType("ground") && !unit.HasType("steel"))
        { unit.HP = Math.Max(0, unit.HP - Math.Max(1, unit.MaxHP / 16)); Say(unit.Name + "은 모래바람에 휩쓸렸다!"); }
        if (unit.PerishTurns > 0 && unit.HP > 0)
        {
            unit.PerishTurns--;
            if (unit.PerishTurns == 0) { unit.HP = 0; Say(unit.Name + "은 멸망의노래로 쓰러졌다!"); }
            else Say(unit.Name + "의 멸망 카운트 " + unit.PerishTurns);
        }
        if (unit.EncoreTurns > 0) unit.EncoreTurns--;
        if (unit.LockOnTurns > 0 && --unit.LockOnTurns == 0) unit.LockOnTarget = null;
        unit.Switching = false;
    }
    private void EndExtendedTurn(BattleFighter a, BattleFighter b)
    {
        ExtendedResidual(a); ExtendedResidual(b);
        foreach (var unit in new[] { a, b })
        {
            var attack = future[unit.Side];
            if (attack != null && --attack.Turns == 0)
            {
                future[unit.Side] = null;
                if (unit.HP > 0)
                {
                    double factor = TypeFactor(attack.Move.type, unit);
                    if (factor == 0) Say("미래예지는 효과가 없었다!");
                    else { Hurt(unit, Damage(attack.Source, unit, attack.Move, false), false); Say("미래예지가 적중했다!"); }
                }
            }
        }
        for (int side = 0; side < 2; side++) if (safeguard[side] > 0) safeguard[side]--;
        if (WeatherTurns > 0 && --WeatherTurns == 0) { Weather = BattleWeather.None; Say("날씨가 원래대로 돌아왔다!"); }
    }
}
