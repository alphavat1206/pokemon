using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 시작 연출만 담당합니다. 실제 전투 시작은 BattleController가 결정합니다.
public class BattleIntro : MonoBehaviour
{
    [Header("화면 연결")]
    [SerializeField] private Image playerImage;
    [SerializeField] private Image enemyImage;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private GameObject playerInfoPanel;
    [SerializeField] private GameObject enemyInfoPanel;

    [Header("트레이너 이미지")]
    [SerializeField] private Sprite playerTrainerSprite;
    [SerializeField] private Sprite enemyTrainerSprite;
    [SerializeField] private Vector2 trainerSize = new Vector2(256, 384);

    [Header("포켓몬 이미지")]
    [SerializeField] private Sprite playerPokemonSprite;
    [SerializeField] private Sprite enemyPokemonSprite;
    [SerializeField] private string playerPokemonName = "피카츄";
    [SerializeField] private string enemyPokemonName = "이상해씨";

    public string PlayerPokemonName => playerPokemonName;
    public string EnemyPokemonName => enemyPokemonName;

    public void ConfigurePokemon(GachaPokemon player, GachaPokemon enemy)
    {
        playerPokemonName = player.displayName;
        enemyPokemonName = enemy.displayName;
        playerPokemonSprite = player.backSprite != null ? player.backSprite : player.sprite;
        enemyPokemonSprite = enemy.sprite;
    }

    public void ShowNextPartyMember(GachaPokemon player)
    {
        playerPokemonName = player.displayName;
        playerPokemonSprite = player.backSprite != null ? player.backSprite : player.sprite;
        if (playerImage != null)
        {
            playerImage.sprite = playerPokemonSprite;
            playerImage.color = Color.white;
            playerImage.preserveAspect = true;
        }
    }

    public void PrepareNextPartyMember(GachaPokemon player)
    {
        playerPokemonName = player.displayName;
        playerPokemonSprite = player.backSprite != null ? player.backSprite : player.sprite;
    }
    public IEnumerator PlaySwitch(GachaPokemon player)
    {
        if (playerImage == null) { PrepareNextPartyMember(player); yield break; }
        var rect = playerImage.rectTransform;
        Vector3 scale = rect.localScale;
        Color color = playerImage.color;
        float elapsed = 0;
        GameAudio.Play("switch");
        while (elapsed < .25f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / .25f);
            rect.localScale = scale * Mathf.Lerp(1, .08f, t);
            playerImage.color = new Color(1, 1, 1, color.a * (1 - t));
            yield return null;
        }
        ShowNextPartyMember(player);
        elapsed = 0;
        while (elapsed < .4f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / .4f);
            rect.localScale = scale * Mathf.Lerp(.08f, 1, Mathf.SmoothStep(0, 1, t));
            playerImage.color = new Color(1, 1, 1, t);
            yield return null;
        }
        rect.localScale = scale;
        playerImage.color = Color.white;
    }

    public void PrepareEnemy(GachaPokemon enemy)
    {
        enemyPokemonName = enemy.displayName;
        enemyPokemonSprite = enemy.sprite;
    }
    public IEnumerator PlayEnemySwitch(GachaPokemon enemy)
    {
        PrepareEnemy(enemy);
        if(enemyImage == null)yield break;
        var rect=enemyImage.rectTransform;
        Vector3 original=rect.localScale;
        float time=0;
        while(time<.25f)
        {
            time+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(time/.25f);
            rect.localScale=original*Mathf.Lerp(1,.08f,t);enemyImage.color=new Color(1,1,1,1-t);yield return null;
        }
        enemyImage.sprite=enemy.sprite;enemyImage.preserveAspect=true;time=0;GameAudio.Play("switch");
        while(time<.4f)
        {
            time+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(time/.4f);
            rect.localScale=original*Mathf.Lerp(.08f,1,Mathf.SmoothStep(0,1,t));enemyImage.color=new Color(1,1,1,t);yield return null;
        }
        rect.localScale=original;enemyImage.color=Color.white;
    }

    [Header("연출 시간 (초)")]
    [SerializeField, Min(0)] private float enterDuration = 0.55f;
    [SerializeField, Min(0)] private float trainerHoldDuration = 1f;
    [SerializeField, Min(0)] private float exitDuration = 0.4f;
    [SerializeField, Min(0)] private float pokemonAppearDuration = 0.35f;
    [SerializeField, Min(0)] private float pokemonHoldDuration = 0.8f;

    public IEnumerator PlayIntro()
    {
        // 연결이 빠졌으면 오류를 안내하고 연출만 건너뜁니다.
        if (playerImage == null || enemyImage == null ||
            playerImage == enemyImage ||
            playerTrainerSprite == null || enemyTrainerSprite == null ||
            playerPokemonSprite == null || enemyPokemonSprite == null)
        {
            Debug.LogWarning("BattleIntro: 이미지 및 스프라이트 연결을 확인하세요.", this);
            yield break;
        }

        RectTransform playerRect = playerImage.rectTransform;
        RectTransform enemyRect = enemyImage.rectTransform;

        // 현재 씬의 포켓몬 위치와 크기를 기억합니다.
        Vector2 playerHome = playerRect.anchoredPosition;
        Vector2 enemyHome = enemyRect.anchoredPosition;
        Vector2 playerSize = playerRect.sizeDelta;
        Vector2 enemySize = enemyRect.sizeDelta;
        Vector3 playerScale = playerRect.localScale;
        Vector3 enemyScale = enemyRect.localScale;

        bool playerInfoWasActive = playerInfoPanel != null && playerInfoPanel.activeSelf;
        bool enemyInfoWasActive = enemyInfoPanel != null && enemyInfoPanel.activeSelf;
        SetInfoVisible(false, false);

        // 동일한 UI Image에 먼저 트레이너 스프라이트를 표시합니다.
        PrepareImage(playerImage, playerTrainerSprite);
        PrepareImage(enemyImage, enemyTrainerSprite);
        playerRect.sizeDelta = trainerSize;
        enemyRect.sizeDelta = trainerSize;

        Vector2 playerOutside = GetOutsidePosition(playerRect, playerHome, -1);
        Vector2 enemyOutside = GetOutsidePosition(enemyRect, enemyHome, 1);

        playerRect.anchoredPosition = playerOutside;
        enemyRect.anchoredPosition = enemyOutside;
        SetMessage("상대 트레이너가 승부를 걸어왔다!");

        // 두 트레이너를 동시에 등장시키고, 모두 도착할 때까지 기다립니다.
        yield return SlidePair(playerRect, enemyRect,
            playerOutside, enemyOutside, playerHome, enemyHome, enterDuration);
        yield return new WaitForSecondsRealtime(trainerHoldDuration);

        yield return SlidePair(playerRect, enemyRect,
            playerHome, enemyHome, playerOutside, enemyOutside, exitDuration);

        // 트레이너가 빠진 뒤 이미지를 포켓몬으로 교체합니다.
        PrepareImage(playerImage, playerPokemonSprite);
        PrepareImage(enemyImage, enemyPokemonSprite);
        playerRect.sizeDelta = playerSize;
        enemyRect.sizeDelta = enemySize;
        playerRect.anchoredPosition = playerHome;
        enemyRect.anchoredPosition = enemyHome;
        playerRect.localScale = playerScale * 0.05f;
        enemyRect.localScale = enemyScale * 0.05f;

        SetMessage($"가랏! {playerPokemonName}!\n상대는 {KoreanText.WithParticle(enemyPokemonName, "을", "를")} 내보냈다!");
        yield return AppearPair(playerRect, enemyRect, playerScale, enemyScale);

        // 포켓몬 등장 후 원래 활성화되어 있던 정보창을 다시 표시합니다.
        SetInfoVisible(playerInfoWasActive, enemyInfoWasActive);
        yield return new WaitForSecondsRealtime(pokemonHoldDuration);
    }

    private void PrepareImage(Image image, Sprite sprite)
    {
        image.gameObject.SetActive(true);
        image.sprite = sprite;
        image.color = Color.white;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private Vector2 GetOutsidePosition(RectTransform rect, Vector2 home, int direction)
    {
        RectTransform parent = rect.parent as RectTransform;
        float parentWidth = parent != null ? parent.rect.width : 1920f;
        float distance = parentWidth + Mathf.Abs(rect.rect.width * rect.localScale.x);
        return home + Vector2.right * direction * distance;
    }

    private IEnumerator SlidePair(RectTransform player, RectTransform enemy,
        Vector2 playerFrom, Vector2 enemyFrom,
        Vector2 playerTo, Vector2 enemyTo, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            player.anchoredPosition = Vector2.Lerp(playerFrom, playerTo, eased);
            enemy.anchoredPosition = Vector2.Lerp(enemyFrom, enemyTo, eased);
            yield return null;
        }

        // 시간이 0인 경우에도 마지막에는 정확한 목표 위치에 놓습니다.
        player.anchoredPosition = playerTo;
        enemy.anchoredPosition = enemyTo;
    }

    private IEnumerator AppearPair(RectTransform player, RectTransform enemy,
        Vector3 playerScale, Vector3 enemyScale)
    {
        float elapsed = 0f;

        while (elapsed < pokemonAppearDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / pokemonAppearDuration);
            float scale = Mathf.Lerp(0.05f, 1f, Mathf.SmoothStep(0f, 1f, t));
            player.localScale = playerScale * scale;
            enemy.localScale = enemyScale * scale;
            yield return null;
        }

        player.localScale = playerScale;
        enemy.localScale = enemyScale;
    }

    private void SetMessage(string text)
    {
        if (messageText != null)
            messageText.text = text;
    }

    private void SetInfoVisible(bool playerVisible, bool enemyVisible)
    {
        if (playerInfoPanel != null)
            playerInfoPanel.SetActive(playerVisible);
        if (enemyInfoPanel != null)
            enemyInfoPanel.SetActive(enemyVisible);
    }
}
