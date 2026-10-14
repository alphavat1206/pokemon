using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 전투 상태를 읽기만 합니다. HP/PP/상태 이상을 변경하지 않습니다.
public sealed class BattleInfoHud : MonoBehaviour
{
    private sealed class Side
    {
        public GameObject Root;
        public Image[] Types, Balls;
        public Outline[] Active;
        public Image Status;
        public TMP_Text StatusLabel, Volatile, Stages, Count;
    }
    private Side player, enemy;
    private readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
    private Texture2D ballTexture;
    private Sprite ballSprite;

    public void Build(RectTransform playerPanel, RectTransform enemyPanel, TMP_FontAsset font)
    {
        if (player != null || playerPanel == null || enemyPanel == null) return;
        MatchPlayerPanel(playerPanel, enemyPanel);
        // 정보 패널이 포켓몬 바닥보다 앞에서 그려지도록 합니다.
        playerPanel.SetAsLastSibling();
        enemyPanel.SetAsLastSibling();
        ballSprite = CreateBall();
        player = BuildSide(playerPanel, font, "PlayerBattleInfo");
        enemy = BuildSide(enemyPanel, font, "EnemyBattleInfo");
    }

    private Side BuildSide(RectTransform panel, TMP_FontAsset font, string name)
    {
        var side = new Side();
        // 양쪽 모두 같은 정보 패널과 배치를 사용합니다.
        side.Root = Rect(panel, name, new Vector2(16, 6),
            new Vector2(panel.rect.width - 32, 44), new Vector2(0, 1)).gameObject;
        var root = (RectTransform)side.Root.transform;
        side.Types = new Image[2];
        for (int i = 0; i < 2; i++) side.Types[i] = Image(root, "Type" + i, new Vector2(i * 46, 0), new Vector2(40, 40), Color.white);
        side.Status = Image(root, "Status", new Vector2(100, 4), new Vector2(88, 28), Color.clear);
        side.StatusLabel = Label(side.Status.rectTransform, "Text", Vector2.zero, new Vector2(88, 28), font, 22);
        side.StatusLabel.alignment = TextAlignmentOptions.Center;
        side.Volatile = Label(root, "Conditions", new Vector2(204, 2), new Vector2(270, 38), font, 22);
        side.Count = Label(root, "Remaining", new Vector2(-230, 0), new Vector2(105, 34), font, 22, new Vector2(1, 0));
        side.Balls = new Image[3]; side.Active = new Outline[3];
        for (int i = 0; i < 3; i++)
        {
            side.Balls[i] = Image(root, "Party" + i, new Vector2(-112 + i * 38, 4), new Vector2(30, 30), Color.white, new Vector2(1, 0));
            side.Balls[i].sprite = ballSprite;
            side.Active[i] = side.Balls[i].gameObject.AddComponent<Outline>();
            side.Active[i].effectColor = new Color(1, .84f, .25f);
            side.Active[i].effectDistance = new Vector2(2, -2);
        }
        side.Stages = Label(root, "StatStages", new Vector2(0, -panel.rect.height - 32), new Vector2(panel.rect.width - 32, 22), font, 21);
        return side;
    }

    private static void MatchPlayerPanel(RectTransform playerPanel, RectTransform enemyPanel)
    {
        var playerImage = playerPanel.GetComponent<Image>();
        var enemyImage = enemyPanel.GetComponent<Image>();
        if (playerImage != null && enemyImage != null)
        {
            playerImage.sprite = enemyImage.sprite;
            playerImage.type = enemyImage.type;
            playerImage.preserveAspect = enemyImage.preserveAspect;
        }
        playerPanel.sizeDelta = enemyPanel.sizeDelta;
        CopyLayout(playerPanel.Find("PlayerNameText"), enemyPanel.Find("EnemyNameText"));
        CopyLayout(playerPanel.Find("PlayerLevelText"), enemyPanel.Find("EnemyLevelText"));
        CopyLayout(playerPanel.Find("PlayerHPFill"), enemyPanel.Find("EnemyHPFill"));
        var numericHP = playerPanel.Find("PlayerHPText");
        if (numericHP != null) numericHP.gameObject.SetActive(false);
        foreach (Transform child in playerPanel)
        {
            string childName = child.name.ToLowerInvariant();
            if (childName.StartsWith("exp") || childName.Contains("experience")) child.gameObject.SetActive(false);
        }
    }

    private static void CopyLayout(Transform target, Transform source)
    {
        var destination = target as RectTransform;
        var template = source as RectTransform;
        if (destination == null || template == null) return;
        destination.anchorMin = template.anchorMin;
        destination.anchorMax = template.anchorMax;
        destination.pivot = template.pivot;
        destination.anchoredPosition = template.anchoredPosition;
        destination.sizeDelta = template.sizeDelta;
    }

    public void Refresh(BattleFighter[] allies, int allyIndex, BattleFighter[] opponents, int opponentIndex)
    {
        if (player == null) return;
        RefreshSide(player, allies, allyIndex);
        RefreshSide(enemy, opponents, opponentIndex);
    }

    private void RefreshSide(Side side, BattleFighter[] team, int index)
    {
        bool valid = team != null && index >= 0 && index < team.Length;
        side.Root.SetActive(valid);
        if (!valid) return;
        BattleFighter fighter = team[index];
        string[] types = fighter.Types != null && fighter.Types.Length > 0 ? fighter.Types : new[] { fighter.Type };
        for (int i = 0; i < side.Types.Length; i++)
        {
            Sprite icon = i < types.Length ? TypeIcon(types[i]) : null;
            side.Types[i].gameObject.SetActive(icon != null);
            side.Types[i].sprite = icon;
        }
        string status = StatusName(fighter.Ailment);
        side.Status.gameObject.SetActive(status.Length > 0);
        side.Status.color = StatusColor(fighter.Ailment);
        side.StatusLabel.text = status;
        var conditions = new List<string>();
        if (fighter.ConfusionTurns > 0) conditions.Add("혼란");
        if (fighter.LeechSeed) conditions.Add("씨뿌리기");
        if (fighter.BindTurns > 0) conditions.Add("묶임");
        if (fighter.SubstituteHP > 0) conditions.Add("대타");
        if (fighter.Protect) conditions.Add("방어");
        if (fighter.Endure) conditions.Add("버티기");
        if (fighter.Curse) conditions.Add("저주");
        if (fighter.DestinyBond) conditions.Add("길동무");
        if (fighter.TrapSource != null) conditions.Add("교체 봉쇄");
        if (fighter.EncoreTurns > 0) conditions.Add("앙코르");
        if (fighter.PerishTurns > 0) conditions.Add("멸망 " + fighter.PerishTurns);
        string temporary = string.Join(" · ", conditions);
        side.Volatile.text = temporary;
        string statText = StageText(fighter.Stages);
        side.Stages.text = statText;
        int alive = 0;
        foreach (var member in team) if (member.HP > 0) alive++;
        side.Count.text = $"남음 {alive}/{team.Length}";
        for (int i = 0; i < 3; i++)
        {
            bool present = i < team.Length;
            side.Balls[i].color = !present ? new Color(.5f, .5f, .5f, .2f) : team[i].HP <= 0 ? new Color(.4f, .4f, .4f, .45f) : Color.white;
            side.Active[i].enabled = present && i == index && team[i].HP > 0;
        }
    }

    private Sprite TypeIcon(string type)
    {
        if (string.IsNullOrEmpty(type)) return null;
        if (!icons.TryGetValue(type, out var sprite))
        {
            sprite = Resources.Load<Sprite>("GachaTypes/" + type);
            icons[type] = sprite;
        }
        return sprite;
    }

    public static string StatusName(BattleAilment ailment) => BattleInfoText.StatusName(ailment);

    private static Color StatusColor(BattleAilment ailment)
    {
        switch (ailment)
        {
            case BattleAilment.Poison: return new Color(.58f, .25f, .69f);
            case BattleAilment.Burn: return new Color(.8f, .25f, .16f);
            case BattleAilment.Paralysis: return new Color(.65f, .5f, .1f);
            case BattleAilment.Freeze: return new Color(.15f, .48f, .66f);
            default: return new Color(.4f, .42f, .5f);
        }
    }
    public static string StageText(int[] stages) => BattleInfoText.StageText(stages);

    private Sprite CreateBall()
    {
        ballTexture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        ballTexture.filterMode = FilterMode.Point;
        var pixels = new Color[256];
        for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
        {
            float distance = (x - 7.5f) * (x - 7.5f) + (y - 7.5f) * (y - 7.5f);
            if (distance > 49) continue;
            pixels[y * 16 + x] = distance > 34 || y == 7 || y == 8 ? new Color(.12f, .12f, .16f) : y > 8 ? new Color(.9f, .22f, .25f) : new Color(.92f, .93f, .91f);
            if (x >= 6 && x <= 9 && y >= 6 && y <= 9) pixels[y * 16 + x] = Color.white;
        }
        ballTexture.SetPixels(pixels); ballTexture.Apply();
        return Sprite.Create(ballTexture, new Rect(0, 0, 16, 16), new Vector2(.5f, .5f), 16);
    }
    private static RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size, Vector2 anchor)
    {
        var obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = Vector2.zero; rect.anchoredPosition = pos; rect.sizeDelta = size;
        return rect;
    }
    private static Image Image(Transform parent, string name, Vector2 pos, Vector2 size, Color color, Vector2? anchor = null)
    {
        var rect = Rect(parent, name, pos, size, anchor ?? Vector2.zero);
        var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.preserveAspect = true; image.raycastTarget = false; return image;
    }
    private static TMP_Text Label(Transform parent, string name, Vector2 pos, Vector2 size, TMP_FontAsset font, int fontSize, Vector2? anchor = null)
    {
        var rect = Rect(parent, name, pos, size, anchor ?? Vector2.zero);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = fontSize;
        text.enableAutoSizing = true; text.fontSizeMin = 14; text.fontSizeMax = fontSize;
        text.alignment = TextAlignmentOptions.MidlineLeft; text.color = Color.white; text.raycastTarget = false; return text;
    }
    private void OnDestroy()
    {
        if (player != null) Destroy(player.Root);
        if (enemy != null) Destroy(enemy.Root);
        if (ballSprite != null) Destroy(ballSprite);
        if (ballTexture != null) Destroy(ballTexture);
    }
}

