public class MoveSlot
{
    public MoveData Data { get; }

    public int CurrentPP { get; private set; }

    public bool CanUse => Data.effect != MoveEffect.Empty && CurrentPP > 0;

    public MoveSlot(MoveData data)
    {
        Data = data;
        CurrentPP = data.effect == MoveEffect.Empty ? 0 : data.maxPP;
    }

    public int DrainPP(int amount)
    {
        int spent = System.Math.Min(CurrentPP, System.Math.Max(0, amount));
        CurrentPP -= spent; return spent;
    }
    public bool TryConsumePP()
    {
        if (!CanUse)
            return false;

        CurrentPP--;
        return true;
    }
}
