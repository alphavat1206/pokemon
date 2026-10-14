using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class BattleHpAnimator : MonoBehaviour
{
    private Image image;
    private object owner;
    private float goal;
    private Coroutine runningAnimation;
    private Sprite high, medium, low;
    public bool IsAnimating => runningAnimation != null;

    public void Set(int hp, int maxHP, object currentOwner, Sprite highSprite, Sprite mediumSprite, Sprite lowSprite)
    {
        if (image == null) image = GetComponent<Image>();
        high = highSprite; medium = mediumSprite; low = lowSprite;
        float next = Mathf.Clamp01(hp / (float)Mathf.Max(1, maxHP));
        // 처음 표시하거나 다른 포켓몬으로 교체할 때는 현재 체력을 즉시 표시합니다.
        if (owner == null || !ReferenceEquals(owner, currentOwner) || !gameObject.activeInHierarchy)
        {
            if (runningAnimation != null) StopCoroutine(runningAnimation);
            runningAnimation = null; owner = currentOwner; goal = next; Draw(next); return;
        }
        if (Mathf.Approximately(goal, next)) return;
        goal = next;
        if (runningAnimation != null) StopCoroutine(runningAnimation);
        runningAnimation = StartCoroutine(Animate(image.fillAmount, next));
    }
    private IEnumerator Animate(float from, float to)
    {
        float elapsed = 0;
        while (elapsed < .45f)
        {
            elapsed += Time.deltaTime;
            Draw(Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, elapsed / .45f)));
            yield return null;
        }
        Draw(to); runningAnimation = null;
    }
    private void Draw(float ratio)
    {
        image.fillAmount = ratio;
        Sprite sprite = ratio <= .2f ? low : ratio <= .5f ? medium : high;
        if (sprite != null) image.sprite = sprite;
    }
    private void OnDisable()
    {
        if (runningAnimation != null) StopCoroutine(runningAnimation);
        runningAnimation = null;
        if (image != null) Draw(goal);
    }
}

