using UnityEngine;
using UnityEngine.UI;

public class BattleCommandMenu : MonoBehaviour
{
    [SerializeField] private GameObject commandMenu;
    [SerializeField] private GameObject moveMenu;
    [SerializeField] private GameObject messageTextObject;
    [SerializeField] private BattleController battleController;
    private void Start()
    {
        Transform back = moveMenu.transform.Find("BackButton");
        if (back != null && back.TryGetComponent(out Button backButton))
        {
            backButton.onClick = new Button.ButtonClickedEvent();
            backButton.onClick.AddListener(ShowCommands);
            var label = backButton.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (label != null)
            {
                label.text = "뒤로";
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            }
            back.GetComponent<RectTransform>().sizeDelta = new Vector2(150, 65);
        }
        foreach (Button button in commandMenu.GetComponentsInChildren<Button>(true))
        {
            if (button.name == "BagButton" || button.name == "RunButton") { button.gameObject.SetActive(false); continue; }
            if (button.name == "FightButton" || button.name == "PartyButton")
            {
                var rect = button.GetComponent<RectTransform>();
                bool fight = button.name == "FightButton";
                rect.anchorMin = new Vector2(.05f, fight ? .54f : .06f);
                rect.anchorMax = new Vector2(.95f, fight ? .94f : .46f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var label = button.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (label != null)
                {
                    label.text = fight ? "싸운다" : "포켓몬";
                    label.alignment = TMPro.TextAlignmentOptions.Center;
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                }
            }
            if (button.name == "PartyButton")
            {
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(() => battleController.ShowPartyMenu());
            }
        }
    }

    public void ShowCommands()
    {
        if (!battleController.CanChooseCommand) return;
        commandMenu.SetActive(true);
        moveMenu.SetActive(false);
        messageTextObject.SetActive(true);
    }

    public void ShowMoves()
    {
        commandMenu.SetActive(false);
        moveMenu.SetActive(true);
        messageTextObject.SetActive(false);

        battleController.PreviewFirstUsableMove();
    }

    public void HideMenus()
    {
        commandMenu.SetActive(false);
        moveMenu.SetActive(false);
        messageTextObject.SetActive(true);
    }
}
