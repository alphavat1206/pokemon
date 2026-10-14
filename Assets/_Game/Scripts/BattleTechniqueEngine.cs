using System;
using System.Collections.Generic;

public enum BattleAilment { None, Sleep, Poison, Burn, Paralysis, Freeze }

// 전투 중 상태입니다. 교체해도 HP/PP/주요 상태 이상은 유지합니다.
public sealed partial class BattleFighter
{
    public string Name, Type;
    public string OriginalType;
    public string[] Types, OriginalTypes;
    public int[] OriginalStats;
    public int Side;
    public int HP, MaxHP, Level;
    public float Weight;
    public int[] Stats = new int[9];
    public int[] Stages = new int[9];
    public MoveSlot[] Moves, OriginalMoves;
    public BattleAilment Ailment;
    public int SleepTurns, ConfusionTurns, BindTurns, DisableTurns, DisabledMove;
    public int ReflectTurns, LightTurns, MistTurns, SubstituteHP, CriticalBoost;
    public bool Flinch, Recharge, LeechSeed, Rage, Underground, Transformed;
    public int LastPhysicalDamage;
    public GrowthMove LastMove;
    public MoveSlot LockedSlot;
    public MoveSlot ExecutingSlot;
    public GrowthMove ChargedMove;
    public int RampageTurns;
    public bool HasType(string type) => Types != null && Types.Length > 0 ? Array.IndexOf(Types, type) >= 0 : Type == type;
    public bool CanSwitch => LockedSlot == null && ((BindTurns == 0 && (TrapSource == null || TrapSource.HP <= 0)) || HasType("ghost"));
    public double Value(int stat)
    {
        double value = Stats[stat] * BattleTechniqueEngine.StageMultiplier(Stages[stat]);
        if (stat == 2 && Ailment == BattleAilment.Burn) value *= .5;
        if (stat == 6 && Ailment == BattleAilment.Paralysis) value *= .5;
        return Math.Max(1, value);
    }
    public void LeaveBattlefield()
    {
        ClearExtendedVolatiles();
        Array.Clear(Stages, 0, Stages.Length);
        ConfusionTurns = BindTurns = DisableTurns = DisabledMove = SubstituteHP = CriticalBoost = 0;
        Flinch = Recharge = LeechSeed = Rage = Underground = false;
        LockedSlot = null; ChargedMove = null; RampageTurns = 0; LastMove = null; LastPhysicalDamage = 0;
        if (Transformed) { Moves = OriginalMoves; Transformed = false; }
        if (OriginalStats != null) Stats = (int[])OriginalStats.Clone();
        if (OriginalType != null) Type = OriginalType;
        if (OriginalTypes != null) Types = (string[])OriginalTypes.Clone();
    }
}

public sealed partial class BattleTechniqueEngine
{
    private readonly PokemonGrowthCatalog catalog;
    private readonly Random random;
    private readonly Func<MoveSlot, MoveSlot> clone;
    public int PayDayCoins { get; private set; }
    public bool ForceTargetSwitch { get; private set; }
    public string LastMessage { get; private set; }
    private readonly int[] reflect = new int[2], light = new int[2], mist = new int[2];
    public BattleTechniqueEngine(PokemonGrowthCatalog catalog, Random random, Func<MoveSlot, MoveSlot> clone)
    {
        this.catalog = catalog; this.random = random; this.clone = clone;
    }
    public static double StageMultiplier(int stage) => stage >= 0 ? (2.0 + stage) / 2 : 2.0 / (2 - stage);
    private static double AccuracyMultiplier(int stage) => stage >= 0 ? (3.0 + stage) / 3 : 3.0 / (3 - stage);
    private bool Chance(double percent) => percent >= 100 || random.NextDouble() * 100 < percent;
    private int Roll(int min, int max) => random.Next(min, max + 1);
    private void Say(string value) { LastMessage += (LastMessage.Length == 0 ? "" : "\n") + value; }
    public bool Usable(BattleFighter actor, MoveSlot slot) => ExtendedUsable(actor, slot) && (actor.LockedSlot != null ? slot == actor.LockedSlot :
        (slot.CanUse && (actor.DisableTurns == 0 || slot.Data.definition == null || slot.Data.definition.id != actor.DisabledMove)));
    public void BeginTurn(BattleFighter a, BattleFighter b)
    {
        BeginExtendedTurn(a, b);
        a.Flinch = b.Flinch = false;
        a.LastPhysicalDamage = b.LastPhysicalDamage = 0;
    }
    public bool ActsFirst(BattleFighter a, MoveSlot sa, BattleFighter b, MoveSlot sb)
    {
        int pa = (a.LockedSlot ?? sa)?.Data.definition?.priority ?? 0;
        int pb = (b.LockedSlot ?? sb)?.Data.definition?.priority ?? 0;
        return pa != pb ? pa > pb : a.Value(6) >= b.Value(6);
    }
    public void Perform(BattleFighter actor, BattleFighter target, MoveSlot requested)
    {
        LastMessage = ""; ForceTargetSwitch = SwitchUser = false;
        var intended = ForcedSlot(actor) ?? requested;
        var intendedMove = intended?.Data.definition;
        if (intendedMove?.effectId != 99) actor.DestinyBond = false;
        if (intendedMove?.effectId != 112 && intendedMove?.effectId != 117) actor.StallCount = 0;
        if (actor.Ailment == BattleAilment.Freeze && intendedMove?.effectId == 126)
        { actor.Ailment = BattleAilment.None; Say(actor.Name + "의 얼음이 녹았다!"); }
        if (actor.HP <= 0) return;
        if (actor.Flinch) { CancelRolling(actor); Say(actor.Name + "은 풀죽어서 움직이지 못했다!"); return; }
        if (actor.Recharge) { actor.Recharge = false; Say(actor.Name + "은 반동으로 쉬고 있다!"); return; }
        if (actor.Ailment == BattleAilment.Sleep)
        {
            if (actor.SleepTurns > 0)
            {
                actor.SleepTurns--;
                if (intendedMove?.effectId != 93) { CancelRolling(actor); Say(actor.Name + "은 잠들어 있다!"); return; }
            }
            else { actor.Ailment = BattleAilment.None; Say(actor.Name + "은 잠에서 깼다!"); }
        }
        if (actor.Ailment == BattleAilment.Freeze)
        {
            if (!Chance(20)) { CancelRolling(actor); Say(actor.Name + "은 얼어서 움직이지 못했다!"); return; }
            actor.Ailment = BattleAilment.None; Say(actor.Name + "의 얼음이 녹았다!");
        }
        if (actor.Ailment == BattleAilment.Paralysis && Chance(25)) { CancelRolling(actor); Say(actor.Name + "은 몸이 저려 움직이지 못했다!"); return; }
        if (actor.ConfusionTurns > 0)
        {
            actor.ConfusionTurns--;
            if (Chance(33)) { actor.HP = Math.Max(0, actor.HP - Math.Max(1, (int)(20 * actor.Value(2) / actor.Value(3)))); CancelRolling(actor); Say(actor.Name + "은 혼란으로 자신을 공격했다!"); return; }
            if (actor.ConfusionTurns == 0) Say(actor.Name + "의 혼란이 풀렸다!");
        }
        if (HandleBide(actor, target)) return;
        bool locked = actor.LockedSlot != null;
        MoveSlot slot = ForcedSlot(actor) ?? requested;
        if (slot == null) { Say(actor.Name + "은 사용할 기술이 없어 행동을 넘겼다!"); return; }
        if (!locked && !Usable(actor, slot)) { Say("사슬묶기로 기술을 사용할 수 없다!"); return; }
        if ((!locked || actor.RolloutStep > 0) && !slot.TryConsumePP()) { Say("기술의 PP가 없다!"); return; }
        GrowthMove move = actor.ChargedMove ?? slot.Data.definition;
        actor.ExecutingSlot = slot;
        if (move == null) throw new InvalidOperationException("전투 기술 효과 데이터가 없습니다.");
        move = ResolveMoveType(actor, move);
        Say(actor.Name + "은 " + move.name + "을 사용했다!");
        bool releasingCharge = locked && actor.RampageTurns == 0 && actor.RolloutStep == 0;
        if (releasingCharge) { actor.LockedSlot = null; actor.ChargedMove = null; actor.Underground = false; }
        if (!locked && NeedsCharge(move))
        {
            actor.LockedSlot = slot; actor.ChargedMove = move; actor.Underground = move.effectId == 257;
            if (move.effectId == 146) ChangeStage(actor, 3, 1);
            Say(actor.Underground ? "땅속으로 숨었다!" : "힘을 모으고 있다!"); actor.LastMove = move; return;
        }
        if (move.effectId == 28 && actor.RampageTurns == 0) { actor.RampageTurns = Roll(2, 3); actor.LockedSlot = slot; actor.ChargedMove = move; }
        Apply(actor, target, move, 0);
        actor.LastMove = move;
        if (actor.RampageTurns > 0)
        {
            actor.RampageTurns--;
            if (actor.RampageTurns == 0) { actor.LockedSlot = null; actor.ChargedMove = null; actor.ConfusionTurns = Roll(2, 5); Say(actor.Name + "은 혼란에 빠졌다!"); }
        }
    }
    private bool Hit(BattleFighter actor, BattleFighter target, GrowthMove move)
    {
        if (move.target == 7 || move.target == 4 || move.effectId == 26 || move.effectId == 110) return true;
        if (actor.LockOnTarget == target && actor.LockOnTurns > 0)
            return move.effectId != 39 || actor.Level >= target.Level;
        if (target.Underground && move.effectId != 148) return false;
        if (move.effectId == 18 || move.accuracy == 0) return true;
        if (move.effectId == 39) return actor.Level >= target.Level && Chance(Math.Min(100, 30 + actor.Level - target.Level));
        double accuracy = move.id == 87 && Weather == BattleWeather.Rain ? 100 : move.id == 87 && Weather == BattleWeather.Sun ? 50 : move.accuracy;
        int evasion = target.Identified ? Math.Min(0, target.Stages[8]) : target.Stages[8];
        double chance = accuracy * AccuracyMultiplier(actor.Stages[7] - evasion);
        return random.NextDouble() * 100 < chance;
    }
    public double TypeFactor(string attack, string defense)
    {
        if (catalog.typeChart != null)
            foreach (var entry in catalog.typeChart) if (entry.attack == attack && entry.defense == defense) return entry.factor / 100.0;
        return 1;
    }
    public double TypeFactor(string attack, BattleFighter defense)
    {
        if (defense.Types == null || defense.Types.Length == 0)
            return defense.Identified && defense.Type == "ghost" && (attack == "normal" || attack == "fighting") ? 1 : TypeFactor(attack, defense.Type);
        double factor = 1;
        foreach (string type in defense.Types)
            factor *= defense.Identified && type == "ghost" && (attack == "normal" || attack == "fighting") ? 1 : TypeFactor(attack, type);
        return factor;
    }
    private void Apply(BattleFighter actor, BattleFighter target, GrowthMove move, int depth)
    {
        move = ResolveMoveType(actor, move);
        if (depth > 4) { Say("기술이 실패했다!"); return; }
        if (IsProtected(actor, target, move)) return;
        if (!Hit(actor, target, move))
        {
            CancelRolling(actor);
            Say("하지만 빗나갔다!");
            if (move.effectId == 46) actor.HP = Math.Max(0, actor.HP - Math.Max(1, actor.MaxHP / 2));
            if (move.effectId == 8) actor.HP = 0;
            return;
        }
        int effect = move.effectId;
        if(depth > 0 && NeedsCharge(move))
        {
            actor.LockedSlot=actor.ExecutingSlot; actor.ChargedMove=move; actor.Underground=effect==257;
            if(effect==146)ChangeStage(actor,3,1);
            Say("힘을 모으고 있다!");return;
        }
        if(depth > 0 && effect==28 && actor.RampageTurns==0)
        {actor.LockedSlot=actor.ExecutingSlot;actor.ChargedMove=move;actor.RampageTurns=Roll(2,3);}
        if (move.category == "변화" && move.target != 7 && move.target != 4 && target.SubstituteHP > 0 && effect != 26 && effect != 110 && effect != 115 && !BypassesSubstitute(move))
        { Say("대타가 기술을 막았다!"); return; }
        if (ExtendedApply(actor, target, move)) return;
        if (effect == 93 && actor.Ailment != BattleAilment.Sleep) { Say("잠들어 있어야 코골기를 사용할 수 있다!"); return; }
        if (effect == 123)
        {
            double gift = random.NextDouble();
            if (gift >= .8) { Heal(target, target.MaxHP / 4); return; }
            actor.PresentPower = gift < .4 ? 40 : gift < .7 ? 80 : 120;
        }
        switch (effect)
        {
            case 2: Ailment(target, BattleAilment.Sleep, move); return;
            case 11: case 12: case 17: case 19: case 20: case 24: case 51: case 52: case 53: case 55: case 60: case 61: case 109: case 317:
                ApplyStages(move.target == 7 ? actor : target, move, actor); return;
            case 26: Array.Clear(actor.Stages, 0, 9); Array.Clear(target.Stages, 0, 9); Say("모든 능력 변화가 사라졌다!"); return;
            case 29: ForceTargetSwitch = true; Say("상대를 교체하려 한다!"); return;
            case 31:
                var types = new List<string>(); foreach(var slot in actor.Moves) if(slot.Data.definition != null && slot.Data.definition.type != actor.Type) types.Add(slot.Data.definition.type);
                if(types.Count == 0) Say("기술이 실패했다!"); else { actor.Type = types[random.Next(types.Count)]; actor.Types = new[] { actor.Type }; Say("사용자의 타입이 바뀌었다!"); } return;
            case 33: Heal(actor, actor.MaxHP / 2); return;
            case 36: light[actor.Side] = 5; Say("빛의장막을 펼쳤다!"); return;
            case 38:
                if(actor.HP == actor.MaxHP) { Say("기술이 실패했다!"); return; }
                actor.HP = actor.MaxHP; actor.Ailment = BattleAilment.Sleep; actor.SleepTurns = 2; Say("체력을 모두 회복하고 잠들었다!"); return;
            case 47: mist[actor.Side] = 5; Say("흰안개가 능력치 저하를 막는다!"); return;
            case 48: actor.CriticalBoost = 2; Say("급소를 노리기 시작했다!"); return;
            case 50: if(safeguard[target.Side] > 0) { Say("신비의부적이 혼란을 막았다!"); return; } if(target.ConfusionTurns == 0) { target.ConfusionTurns = Roll(2,5); Say(target.Name + "은 혼란에 빠졌다!"); } else Say("이미 혼란 상태다!"); return;
            case 58:
                if(target.Transformed || target.SubstituteHP > 0 || actor.Transformed) { Say("변신이 실패했다!"); return; }
                actor.Stats = (int[])target.Stats.Clone(); actor.Stages = (int[])target.Stages.Clone(); actor.Type = target.Type;
                actor.Types = target.Types != null ? (string[])target.Types.Clone() : new[] { target.Type };
                actor.Moves = new MoveSlot[4]; for(int i=0;i<4;i++) actor.Moves[i] = clone(target.Moves[i]); actor.Transformed = true;
                Say("상대의 능력치와 기술을 복사했다!"); return;
            case 66: reflect[actor.Side] = 5; Say("리플렉터를 펼쳤다!"); return;
            case 67: Ailment(target, BattleAilment.Poison, move); return;
            case 68: if(move.type == "electric" && TypeFactor(move.type,target) == 0) Say("효과가 없다!"); else Ailment(target,BattleAilment.Paralysis,move); return;
            case 80:
                int cost = Math.Max(1,actor.MaxHP/4);
                if(actor.SubstituteHP > 0 || actor.HP <= cost) Say("대타를 만들 수 없다!");
                else { actor.HP -= cost; actor.SubstituteHP = cost; Say("대타를 만들었다!"); } return;
            case 84:
                var choices = new List<GrowthMove>(); foreach(var candidate in catalog.moves) if(CanMetronomeCall(candidate) && Supports(candidate.effectId)) choices.Add(candidate);
                var chosen = choices[random.Next(choices.Count)]; Say("손가락흔들기로 " + chosen.name + "이 나왔다!"); Apply(actor,target,chosen,depth+1); return;
            case 85:
                if(target.HasType("grass") || target.LeechSeed) Say("씨뿌리기가 실패했다!"); else { target.LeechSeed = true; Say("씨가 심어졌다!"); } return;
            case 86: Say("아무 일도 일어나지 않았다!"); return;
            case 87:
                if(target.LastMove == null || target.DisableTurns > 0) Say("사슬묶기가 실패했다!");
                else { target.DisabledMove = target.LastMove.id; target.DisableTurns = 4; Say(target.LastMove.name + "을 봉인했다!"); } return;
            case 10:
                if(target.LastMove == null || target.LastMove.effectId == 10) Say("따라할 기술이 없다!");
                else { Say(target.LastMove.name + "을 따라했다!"); Apply(actor,target,target.LastMove,depth+1); } return;
            case 157: actor.DefenseCurled = true; ApplyStages(actor, move, actor); return;
            case 154: Say("트레이너 전투에서는 순간이동할 수 없다!"); return;
        }
        if (!SupportedDamage(effect)) throw new InvalidOperationException("누락된 기술 효과: " + effect);
        if (effect == 9 && target.Ailment != BattleAilment.Sleep) { Say("상대가 잠들어 있지 않다!"); return; }
        double effectiveness = TypeFactor(move.type, target);
        if (effectiveness == 0) { CancelRolling(actor); Say("효과가 없다!"); if(effect==8)actor.HP=0; return; }
        bool scaledDamage = effect != 39 && effect != 41 && effect != 42 && effect != 88 && effect != 90 && effect != 131 && effect != 145;
        if (scaledDamage && effectiveness > 1) Say("효과가 굉장했다!");
        if (scaledDamage && effectiveness < 1) Say("효과가 별로였다!");
        if (effect == 155 && BeatUpMembers(actor).Count == 0) { Say("공격에 참여할 건강한 포켓몬이 없다!"); return; }
        int hits = 1;
        if(effect == 30) { double r=random.NextDouble(); hits=r<.35?2:r<.70?3:r<.85?4:5; }
        if(effect == 45 || effect == 78) hits=2;
        if(effect == 105) hits=3;
        if(effect == 155) hits=BeatUpMembers(actor).Count;
        int total = 0;
        for(int i=0;i<hits && target.HP>0;i++)
        {
            if (i > 0 && effect == 105 && !Hit(actor, target, move)) break;
            actor.HitIndex = i;
            bool critical = scaledDamage && Chance(CriticalChance(actor,move));
            int damage = Damage(actor,target,move,critical);
            bool doll = target.SubstituteHP > 0;
            int beforeHP = target.HP;
            if (effect == 102 && !doll) damage = Math.Min(damage, Math.Max(0, target.HP - 1));
            int dealt = Hurt(target,damage,move.category == "물리"); total += dealt;
            AfterHit(actor, target, move, beforeHP, doll);
            if(critical && dealt>0) Say("급소에 맞았다!");
            if(!doll && target.HP>0) Secondary(actor,target,move);
        }
        FinishRolling(actor, move);
        if(hits>1)Say("연속 공격이 적중했다!");
        if(effect==4 || effect==9) Heal(actor,Math.Max(1,total/2));
        if(effect==49 || effect==199) actor.HP=Math.Max(0,actor.HP-Math.Max(1,total/(effect==49?4:3)));
        if(effect==8) actor.HP=0;
        if(effect==81) actor.Recharge=true;
        if(effect==82) actor.Rage=true;
        if(effect==35) PayDayCoins=checked(PayDayCoins+actor.Level*5);
        if(effect==43 && target.HP>0) { target.BindTurns=Roll(4,5); target.BindSource=actor; Say("상대가 묶였다!"); }
    }
    private static bool SupportedDamage(int effect)
    {
        if (ExtendedDamage(effect)) return true;
        switch(effect)
        {
            case 1:case 3:case 4:case 5:case 6:case 7:case 8:case 9:case 18:case 28:case 30:case 32:case 35:case 37:case 39:case 41:case 42:case 43:case 44:case 45:case 46:case 49:case 69:case 71:case 73:case 76:case 77:case 78:case 81:case 82:case 88:case 90:case 104:case 131:case 146:case 148:case 150:case 151:case 152:case 153:case 197:case 199:case 257:case 261:return true;
            default:return false;
        }
    }
    public static bool Supports(int effect)
    {
        if(SupportedDamage(effect) || ExtendedSupports(effect))return true;
        switch(effect)
        {
            case 2:case 10:case 11:case 12:case 17:case 19:case 20:case 24:case 26:case 29:case 31:case 33:case 36:case 38:case 47:case 48:case 50:case 51:case 52:case 53:case 55:case 58:case 60:case 61:case 66:case 67:case 68:case 80:case 84:case 85:case 86:case 87:case 109:case 154:case 157:case 317:return true;
            default:return false;
        }
    }
    private double CriticalChance(BattleFighter actor,GrowthMove move)
    {
        int rank = actor.CriticalBoost+(move.meta?.crit_rate ?? 0);

        return rank>=3?100:rank==2?50:rank==1?12.5:(100/24.0);
    }
    private int Damage(BattleFighter actor,BattleFighter target,GrowthMove move,bool critical)
    {
        switch(move.effectId)
        {
            case 39:return target.HP;
            case 41:return Math.Max(1,target.HP/2);
            case 42:return 40;
            case 88:return actor.Level;
            case 90:return target.HasType("ghost") ? 0 : actor.LastPhysicalDamage*2;
            case 131:return 20;
            case 145:return target.HasType("dark") ? 0 : actor.LastSpecialDamage*2;
        }

        int power = move.power;
        int actorLevel = actor.Level;

        if(move.effectId==197)power=target.Weight<10?20:target.Weight<25?40:target.Weight<50?60:target.Weight<100?80:target.Weight<200?100:120;

        power = ExtendedPower(actor, target, move, power);
        bool physical=move.category == "물리";
        
        double attack = actor.Value(physical?2:4),defense=target.Value(physical?3:5);
        if (!physical && Weather == BattleWeather.Sand && target.HasType("rock")) defense *= 1.5;

        double levelFactor = Math.Floor(2 * actorLevel / 5.0 + 2);

        double temporaryDamage = Math.Floor(levelFactor * power * attack / defense);

        double damage = Math.Floor(temporaryDamage / 50.0) + 2;
        
        damage *= WeatherDamage(move);
        damage*=TypeFactor(move.type,target);
        
        if(actor.HasType(move.type))damage*=1.5;

        if (critical) damage *= 1.5;
        else if ((physical && reflect[target.Side] > 0) || (!physical && light[target.Side] > 0)) damage *= .5;
        
        if(move.effectId==148 && target.Underground)damage*=2;
        
        return Math.Max(1,(int)Math.Round(damage));
    }
    private int Hurt(BattleFighter target,int damage,bool physical)
    {
        if(damage<=0) { Say("기술이 실패했다!"); return 0; }
        if(target.SubstituteHP>0)
        {
            int dealt=Math.Min(damage,target.SubstituteHP);target.SubstituteHP=Math.Max(0,target.SubstituteHP-damage);
            if(target.SubstituteHP==0)Say("대타가 사라졌다!");return dealt;
        }
        if (target.Endure) damage = Math.Min(damage, Math.Max(0, target.HP - 1));
        int actual=Math.Min(damage,target.HP);target.HP-=actual;
        if(physical)target.LastPhysicalDamage+=actual;
        if(target.Rage && actual>0)ChangeStage(target,2,1);
        return actual;
    }
    private void Heal(BattleFighter actor,int amount)
    {
        if(actor.HP>=actor.MaxHP) { Say("체력이 이미 가득하다!");return; }
        actor.HP=Math.Min(actor.MaxHP,actor.HP+Math.Max(1,amount));Say(actor.Name+"의 체력이 회복되었다!");
    }
    private void ChangeStage(BattleFighter unit,int stat,int change)
    {
        int before=unit.Stages[stat];unit.Stages[stat]=Math.Max(-6,Math.Min(6,before+change));
        Say(unit.Name+(before==unit.Stages[stat]?"의 능력치는 더 변하지 않는다!":change>0?"의 능력치가 올랐다!":"의 능력치가 내려갔다!"));
    }
    private void ApplyStages(BattleFighter unit,GrowthMove move,BattleFighter source)
    {
        if(unit!=source && mist[unit.Side]>0) { Say("흰안개가 능력치 저하를 막았다!");return; }
        foreach(var change in move.statChanges ?? new GrowthStatChange[0])ChangeStage(unit,change.stat,change.change);
    }
    private void Ailment(BattleFighter target,BattleAilment ailment,GrowthMove move)
    {
        if(safeguard[target.Side]>0 || target.Ailment!=BattleAilment.None || (target.SubstituteHP>0 && !SoundMove(move)) ||
            (ailment==BattleAilment.Freeze && Weather==BattleWeather.Sun) ||
            (ailment==BattleAilment.Poison && (target.HasType("poison") || target.HasType("steel"))) ||
            (ailment==BattleAilment.Burn && target.HasType("fire")) || (ailment==BattleAilment.Freeze && target.HasType("ice")) ||
            (ailment==BattleAilment.Paralysis && target.HasType("electric")) ||
            ((move.id==77 || move.id==78 || move.id==79 || move.id==147) && target.HasType("grass")))
        { Say("상태 이상이 통하지 않았다!");return; }
        target.Ailment=ailment;
        if(ailment==BattleAilment.Sleep)target.SleepTurns=Roll(1,3);
        Say(target.Name+"은 "+StatusName(ailment)+" 상태가 되었다!");
    }
    public static string StatusName(BattleAilment status)
    {
        switch(status) { case BattleAilment.Sleep:return "수면";case BattleAilment.Poison:return "독";case BattleAilment.Burn:return "화상";case BattleAilment.Paralysis:return "마비";case BattleAilment.Freeze:return "얼음";default:return "정상"; }
    }
    private void Secondary(BattleFighter actor,BattleFighter target,GrowthMove move)
    {
        ExtendedSecondary(actor, target, move);
        int effect=move.effectId;int chance=move.effectChance;
        if(move.type=="fire" && target.Ailment==BattleAilment.Freeze) { target.Ailment=BattleAilment.None;Say("상대의 얼음이 녹았다!"); }
        if((effect==3 || effect==5 || effect==6 || effect==7 || effect==153 || effect==261 || effect==78) && Chance(chance))
            Ailment(target,effect==3||effect==78?BattleAilment.Poison:effect==5?BattleAilment.Burn:effect==6||effect==261?BattleAilment.Freeze:BattleAilment.Paralysis,move);
        if(effect==37 && Chance(chance))Ailment(target,(BattleAilment)new[]{(int)BattleAilment.Burn,(int)BattleAilment.Freeze,(int)BattleAilment.Paralysis}[random.Next(3)],move);
        if(effect==77 && Chance(chance) && target.ConfusionTurns==0 && safeguard[target.Side]==0) {target.ConfusionTurns=Roll(2,5);Say("상대가 혼란에 빠졌다!");}
        if((effect==32||effect==76||effect==151) && Chance(chance))target.Flinch=true;
        if((effect==69||effect==71||effect==73) && Chance(chance))ApplyStages(target,move,actor);
    }
    public void EndTurn(BattleFighter a,BattleFighter b)
    {
        LastMessage="";Residual(a,b);Residual(b,a);
        EndExtendedTurn(a,b);
        for(int i=0;i<2;i++) { if(reflect[i]>0)reflect[i]--;if(light[i]>0)light[i]--;if(mist[i]>0)mist[i]--; }
    }
    private void Residual(BattleFighter unit,BattleFighter other)
    {
        if (unit.BindSource != null && unit.BindSource.HP <= 0) { unit.BindSource = null; unit.BindTurns = 0; }
        if(unit.HP>0)
        {
            if(unit.Ailment==BattleAilment.Poison || unit.Ailment==BattleAilment.Burn)
            {unit.HP=Math.Max(0,unit.HP-Math.Max(1,unit.MaxHP/(unit.Ailment==BattleAilment.Burn?16:8)));Say(unit.Name+"은 "+StatusName(unit.Ailment)+" 피해를 받았다!");}
            if(unit.HP>0 && unit.LeechSeed)
            {
                int amount=Math.Min(unit.HP,Math.Max(1,unit.MaxHP/8));unit.HP-=amount;
                if(other.HP>0)other.HP=Math.Min(other.MaxHP,other.HP+amount);Say("씨뿌리기로 체력이 흡수되었다!");
            }
            if(unit.HP>0 && unit.BindTurns>0) {unit.HP=Math.Max(0,unit.HP-Math.Max(1,unit.MaxHP/8));Say(unit.Name+"은 묶인 피해를 받았다!");}
        }
        if(unit.BindTurns>0)unit.BindTurns--;
        if(unit.DisableTurns>0)unit.DisableTurns--;
        if(unit.ReflectTurns>0)unit.ReflectTurns--;
        if(unit.LightTurns>0)unit.LightTurns--;
        if(unit.MistTurns>0)unit.MistTurns--;
    }
}
