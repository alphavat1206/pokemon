using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 클릭과 터치 길게 누르기를 함께 지원하는 Button입니다.
public class HoldRepeatButton : Button
{
    [SerializeField, Min(0)] private float holdDelay = 0.45f;
    [SerializeField, Min(0.05f)] private float repeatInterval = 0.18f;
    private readonly HoldRepeatState repeat = new HoldRepeatState();
    private int pointerId;

    public override void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || repeat.IsHeld) return;
        base.OnPointerDown(eventData);
        if (!IsActive() || !IsInteractable()) return;
        pointerId = eventData.pointerId;
        repeat.Begin(Time.unscaledTime, holdDelay);
    }
    public override void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerId) return;
        repeat.Stop();
        base.OnPointerUp(eventData);
    }
    public override void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerId) return;
        // 길게 눌러 이미 실행했으면 뗄 때 추가로 한 번 더 실행하지 않습니다.
        if (repeat.HasRepeated) return;
        base.OnPointerClick(eventData);
    }
    public override void OnPointerExit(PointerEventData eventData)
    {
        if (eventData.pointerId == pointerId) repeat.Stop();
        base.OnPointerExit(eventData);
    }
    public void StopRepeating() => repeat.Stop();
    private void Update()
    {
        if (!repeat.IsHeld) return;
        if (!IsActive() || !IsInteractable()) { repeat.Stop(); return; }
        if (repeat.Tick(Time.unscaledTime, repeatInterval)) onClick.Invoke();
    }
    protected override void OnDisable()
    {
        repeat.Stop();
        base.OnDisable();
    }
    private void OnApplicationFocus(bool focus) { if (!focus) repeat.Stop(); }
    private void OnApplicationPause(bool paused) { if (paused) repeat.Stop(); }
}
