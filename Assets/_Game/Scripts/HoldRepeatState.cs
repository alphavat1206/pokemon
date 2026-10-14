// 입력 이벤트와 별도로 반복 시간/클릭 중복 방지를 관리합니다.
public sealed class HoldRepeatState
{
    public bool IsHeld { get; private set; }
    public bool HasRepeated { get; private set; }
    private float nextTime;
    public void Begin(float now, float delay)
    {
        IsHeld = true;
        HasRepeated = false;
        nextTime = now + delay;
    }
    public bool Tick(float now, float interval)
    {
        if (!IsHeld || now < nextTime) return false;
        HasRepeated = true;
        nextTime = now + interval;
        return true;
    }
    public void Stop() => IsHeld = false;
}
