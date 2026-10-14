using UnityEngine;
using UnityEngine.EventSystems;

public class MoveButtonPreview :
    MonoBehaviour,
    IPointerEnterHandler,
    ISelectHandler
{
    [SerializeField] private BattleController battleController;

    [SerializeField, Range(0, 3)]
    private int moveIndex;

    public void OnPointerEnter(PointerEventData eventData)
    {
        battleController.PreviewMove(moveIndex);
    }

    public void OnSelect(BaseEventData eventData)
    {
        battleController.PreviewMove(moveIndex);
    }
}