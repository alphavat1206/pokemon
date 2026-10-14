using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class BattleActionEffects : MonoBehaviour
{
    private Image player, enemy;
    public void Bind(Canvas canvas)
    {
        if (canvas == null) return;
        foreach (var image in canvas.GetComponentsInChildren<Image>(true))
        {
            if (image.name == "PlayerImage") player = image;
            if (image.name == "EnemyImage") enemy = image;
        }
    }
    public IEnumerator Play(bool isPlayer, MoveData move, bool acted, int actorBefore, int actorAfter, int targetBefore, int targetAfter, bool statusChanged, System.Action onImpact)
    {
        Image actor = isPlayer ? player : enemy;
        Image target = isPlayer ? enemy : player;
        if (acted && move != null)
        {
            GameAudio.Play("attack");
            if (move.category == MoveCategory.Physical) yield return Lunge(actor, target);
            else yield return Flash(actor, new Color(.65f, .8f, 1), .16f, false);
        }
        // 공격 동작이 끝난 시점에 HP 바를 움직이기 시작합니다.
        onImpact?.Invoke();
        if (targetAfter < targetBefore)
        {
            GameAudio.Play("hit");
            yield return Flash(target, new Color(1, .4f, .4f), .25f, true);
        }
        else if (statusChanged)
        {
            GameAudio.Play("confirm");
            yield return Flash(target, new Color(.85f, .5f, 1), .25f, false);
        }
        if (actorAfter > actorBefore)
        {
            GameAudio.Play("heal");
            yield return Flash(actor, new Color(.35f, 1, .55f), .3f, false);
        }
        if (targetAfter > targetBefore)
        {
            GameAudio.Play("heal");
            yield return Flash(target, new Color(.35f, 1, .55f), .3f, false);
        }
        if (actorAfter < actorBefore)
        {
            GameAudio.Play("hit");
            yield return Flash(actor, new Color(1, .4f, .4f), .2f, true);
        }
        if (targetBefore > 0 && targetAfter <= 0) yield return Faint(target);
        if (actorBefore > 0 && actorAfter <= 0) yield return Faint(actor);
    }
    private IEnumerator Lunge(Image actor, Image target)
    {
        if (actor == null || target == null) yield break;
        var rect = actor.rectTransform; Vector2 origin = rect.anchoredPosition;
        Vector2 direction = (target.rectTransform.anchoredPosition - origin).normalized;
        for (float elapsed = 0; elapsed < .22f; elapsed += Time.deltaTime)
        {
            rect.anchoredPosition = origin + direction * (Mathf.Sin(elapsed / .22f * Mathf.PI) * 38);
            yield return null;
        }
        rect.anchoredPosition = origin;
    }
    private IEnumerator Flash(Image image, Color tint, float duration, bool shake)
    {
        if (image == null) yield break;
        Color original = image.color; Vector2 origin = image.rectTransform.anchoredPosition;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float pulse = Mathf.Abs(Mathf.Sin(elapsed / duration * Mathf.PI * 3));
            image.color = Color.Lerp(original, tint, pulse);
            if (shake) image.rectTransform.anchoredPosition = origin + new Vector2(Mathf.Sin(elapsed * 90) * 7, 0);
            yield return null;
        }
        image.color = original; image.rectTransform.anchoredPosition = origin;
    }
    private IEnumerator Faint(Image image)
    {
        if (image == null) yield break;
        Color original = image.color; Vector2 origin = image.rectTransform.anchoredPosition;
        for (float elapsed = 0; elapsed < .3f; elapsed += Time.deltaTime)
        {
            float t = Mathf.Clamp01(elapsed / .3f);
            image.color = new Color(original.r, original.g, original.b, original.a * (1 - t));
            image.rectTransform.anchoredPosition = origin + new Vector2(0, -35 * t);
            yield return null;
        }
        image.color = new Color(original.r, original.g, original.b, 0);
        image.rectTransform.anchoredPosition = origin;
    }
}
