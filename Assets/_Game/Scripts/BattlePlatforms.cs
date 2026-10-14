using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BattlePlatforms : MonoBehaviour
{
    private readonly List<Sprite> generated = new List<Sprite>();
    public void Build(Canvas canvas)
    {
        // PNG는 화면 전체 좌표에 놓인 그림이므로 Sprite 영역만 잘라 사용합니다.
        foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
        {
            // plains_a는 원본 아래 경계에서 잘려 있으므로 온전한 plains_b를 크게 사용합니다.
            if (image.name == "PlayerImage") Add(image, "PlayerPlatform", "plains_b", new Rect(152, 42, 128, 36), new Vector2(620, 174));
            if (image.name == "EnemyImage") Add(image, "EnemyPlatform", "plains_b", new Rect(152, 42, 128, 36), new Vector2(500, 141));
        }
    }
    private void Add(Image pokemon, string name, string asset, Rect bounds, Vector2 size)
    {
        if (pokemon.transform.parent.Find(name) != null) return;
        Texture2D texture = Resources.Load<Texture2D>("BattlePlatforms/" + asset);
        if (texture == null) { Debug.LogError("배틀 바닥 이미지가 없습니다: " + asset, this); return; }
        texture.filterMode = FilterMode.Point;
        Sprite sprite = Sprite.Create(texture, bounds, new Vector2(.5f, .5f));
        generated.Add(sprite);
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(pokemon.transform.parent, false);
        var source = pokemon.rectTransform;
        var rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = source.anchorMin; rect.anchorMax = source.anchorMax; rect.pivot = new Vector2(.5f,.5f);
        rect.anchoredPosition = source.anchoredPosition + new Vector2(0, -source.sizeDelta.y * .32f);
        rect.sizeDelta = size;
        var image = obj.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
        obj.transform.SetSiblingIndex(pokemon.transform.GetSiblingIndex());
    }
    private void OnDestroy() { foreach(var sprite in generated) if(sprite != null)Destroy(sprite); }
}
