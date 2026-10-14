using System;
using System.Text;

public static class BattleInfoText
{
    public static string StatusName(BattleAilment ailment)
    {
        switch (ailment)
        {
            case BattleAilment.Sleep: return "잠듦";
            case BattleAilment.Poison: return "독";
            case BattleAilment.Burn: return "화상";
            case BattleAilment.Paralysis: return "마비";
            case BattleAilment.Freeze: return "얼음";
            default: return "";
        }
    }
    public static string StageText(int[] stages)
    {
        if (stages == null) return "";
        string[] names = { "", "", "공격", "방어", "특공", "특방", "스피드", "명중", "회피" };
        var text = new StringBuilder();
        for (int i = 2; i < Math.Min(stages.Length, names.Length); i++)
        {
            if (stages[i] == 0) continue;
            if (text.Length > 0) text.Append("  ");
            text.Append(stages[i] > 0 ? "<color=#91E89A>" : "<color=#FF9E90>");
            text.Append(names[i]).Append(stages[i] > 0 ? " +" : " ").Append(stages[i]).Append("</color>");
        }
        return text.ToString();
    }

}
