using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Kenney의 CC0 빛/별 텍스처를 UI Image로 움직이는 효과입니다.
public class GachaUniqueEffects : MonoBehaviour
{
    private GameObject root;
    private Image lightRing;
    private Image flare;
    private Image flash;
    private Image outerRing;
    private readonly List<Image> rays = new List<Image>();
    private bool legendary;
    private float charge;
    private float impact;
    private readonly List<Image> stars = new List<Image>();
    private readonly List<Sprite> generatedSprites = new List<Sprite>();
    private float elapsed;
    private Color typeColor;

    public void Build(Transform parent)
    {
        if (root != null) return;
        root = new GameObject("UniqueEffects", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        root.transform.SetAsFirstSibling();
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1920, 1080);
        lightRing = MakeImage("LightRing", LoadSprite("light"), new Vector2(950, 950));
        flare = MakeImage("Flare", LoadSprite("flare"), new Vector2(1300, 600));
        outerRing = MakeImage("LegendaryOuterRing", LoadSprite("light"), new Vector2(1250, 1250));
        Sprite raySprite = LoadSprite("flare");
        for (int i = 0; i < 12; i++)
            rays.Add(MakeImage("LegendaryRay_" + i, raySprite, new Vector2(1500, 26)));
        Sprite starSprite = LoadSprite("star");
        for (int i = 0; i < 32; i++)
            stars.Add(MakeImage("Star_" + i, starSprite, Vector2.one * (24 + i % 4 * 12)));
        flash = MakeImage("SoftFlash", null, new Vector2(1920, 1080));
        StopEffect();
    }

    public void Begin(MoveType type, bool isLegendary = false)
    {
        elapsed = 0;
        charge = impact = 0;
        legendary = isLegendary;
        outerRing.gameObject.SetActive(legendary);
        foreach (Image ray in rays) ray.gameObject.SetActive(legendary);
        for (int i = 0; i < stars.Count; i++) stars[i].gameObject.SetActive(legendary || i < 16);
        typeColor = TypeColor(type);
        root.SetActive(true);
        SetPulse(0);
    }

    public void SetPulse(float progress)
    {
        charge = Mathf.Clamp01(progress);
        float pulse = Mathf.Sin(charge * Mathf.PI);
        flash.color = new Color(typeColor.r, typeColor.g, typeColor.b, pulse * (legendary ? 0.38f : 0.22f));
        flare.color = new Color(typeColor.r, typeColor.g, typeColor.b, 0.25f + pulse * (legendary ? 0.65f : 0.4f));
        flare.rectTransform.localScale = Vector3.one * (0.7f + pulse * 0.5f);
    }

    public void PlayImpact()
    {
        if (legendary) impact = 1;
    }

    public void StopEffect()
    {
        if (root != null) root.SetActive(false);
    }

    private void Update()
    {
        if (root == null || !root.activeSelf) return;
        elapsed += Time.unscaledDeltaTime;
        impact = Mathf.Max(0, impact - Time.unscaledDeltaTime * 1.5f);
        if (legendary)
        {
            Color gold = new Color(1, 0.76f, 0.25f);
            outerRing.rectTransform.localRotation = Quaternion.Euler(0, 0, -elapsed * 28);
            outerRing.rectTransform.localScale = Vector3.one * (1.1f - charge * 0.25f + impact * 0.65f);
            outerRing.color = new Color(gold.r, gold.g, gold.b, 0.35f + charge * 0.25f);
            for (int i = 0; i < rays.Count; i++)
            {
                rays[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i * 15 + elapsed * 12);
                rays[i].rectTransform.localScale = Vector3.one * (0.55f + charge * 0.5f + impact * 0.4f);
                rays[i].color = new Color(gold.r, gold.g, gold.b,
                    0.12f + charge * 0.2f + impact * 0.3f);
            }
            flash.color = new Color(1, 0.94f, 0.78f,
                Mathf.Max(Mathf.Sin(charge * Mathf.PI) * 0.38f, impact * 0.55f));
        }
        lightRing.rectTransform.localRotation = Quaternion.Euler(0, 0, elapsed * (legendary ? 35 : 16));
        lightRing.rectTransform.localScale = Vector3.one * (0.95f + Mathf.Sin(elapsed * 2) * 0.07f);
        lightRing.color = new Color(typeColor.r, typeColor.g, typeColor.b, 0.3f);
        for (int i = 0; i < stars.Count; i++)
        {
            float angle = i * Mathf.PI * 2 / (legendary ? stars.Count : 16) + elapsed * (i % 2 == 0 ? 0.08f : -0.06f);
            float radius = (290 + i % 4 * 95) * (legendary ? 1.15f - charge * 0.35f + impact * 0.8f : 1);
            stars[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.55f);
            float pulse = (Mathf.Sin(elapsed * 2.5f + i * 1.7f) + 1) * 0.5f;
            stars[i].color = new Color(1, 0.9f, 0.6f, 0.15f + pulse * 0.65f);
            stars[i].rectTransform.localScale = Vector3.one * (0.55f + pulse * 0.6f);
        }
    }

    public static Color TypeColor(MoveType type)
    {
        switch (type)
        {
            case MoveType.Fire: return new Color(1, 0.4f, 0.22f);
            case MoveType.Water: return new Color(0.3f, 0.65f, 1);
            case MoveType.Electric: return new Color(1, 0.85f, 0.2f);
            case MoveType.Grass: return new Color(0.4f, 0.9f, 0.4f);
            case MoveType.Ice: return new Color(0.55f, 0.95f, 1);
            case MoveType.Psychic: return new Color(1, 0.45f, 0.75f);
            case MoveType.Ghost: case MoveType.Dark: return new Color(0.65f, 0.45f, 1);
            case MoveType.Fairy: return new Color(1, 0.65f, 0.9f);
            default: return new Color(1, 0.78f, 0.35f);
        }
    }

    private Sprite LoadSprite(string name)
    {
        Texture2D texture = Resources.Load<Texture2D>("GachaFX/" + name);
        if (texture == null) return null;
        texture.filterMode = FilterMode.Bilinear;
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        generatedSprites.Add(sprite);
        return sprite;
    }

    private Image MakeImage(string name, Sprite sprite, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(root.transform, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        Image image = obj.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.color = Color.clear;
        // 텍스처가 아직 반영되지 않았다면 흰 사각형 대신 해당 효과만 숨깁니다.
        if (sprite == null && name != "SoftFlash") image.enabled = false;
        return image;
    }

    private void OnDestroy()
    {
        foreach (Sprite sprite in generatedSprites)
            if (sprite != null) Destroy(sprite);
        if (root != null) Destroy(root);
    }
}
