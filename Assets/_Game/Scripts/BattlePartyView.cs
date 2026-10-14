using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattlePartyView : MonoBehaviour
{
    private GameObject root;
    private Button backButton;
    private Button[] buttons = new Button[3];
    public void Build(Canvas canvas, TMP_FontAsset font, Action close, Action<int> select)
    {
        root = new GameObject("BattlePartyMenu", typeof(RectTransform), typeof(Image)); root.transform.SetParent(canvas.transform, false);
        var rect = root.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = new Color(.04f,.06f,.1f,.97f);
        for(int i=0;i<3;i++) { int index=i; buttons[i]=Button("Member"+i,new Vector2((i-1)*540,20),new Vector2(500,360),font,()=>select(index)); }
        backButton=Button("Back",new Vector2(0,-290),new Vector2(450,80),font,close);
        backButton.GetComponentInChildren<TMP_Text>().text="뒤로";
        root.SetActive(false);
    }
    public void Show(StageBattleRequest request,int[] hp,int[] maxHP,int active,bool allowBack=true)
    {
        backButton.gameObject.SetActive(allowBack);
        for(int i=0;i<3;i++)
        {
            bool exists=i<request.Members.Count;
            buttons[i].GetComponentInChildren<TMP_Text>().text=exists?
                $"{request.Members[i].displayName}\nLv.{request.Growth[i].level}\nHP {hp[i]} / {maxHP[i]}\n{(i==active?"전투 중":hp[i]<=0?"기절":"교체하기")}":"빈 슬롯";
            buttons[i].interactable=exists && i!=active && hp[i]>0;
        }
        root.SetActive(true); root.transform.SetAsLastSibling();
    }
    public void Hide(){if(root!=null)root.SetActive(false);}
    private Button Button(string name,Vector2 pos,Vector2 size,TMP_FontAsset font,Action action)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));obj.transform.SetParent(root.transform,false);
        var r=obj.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
        obj.GetComponent<Image>().color=new Color(.14f,.25f,.32f);
        var label=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));label.transform.SetParent(obj.transform,false);
        var lr=label.GetComponent<RectTransform>();lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=lr.offsetMax=Vector2.zero;
        var text=label.GetComponent<TMP_Text>();text.font=font;text.fontSize=34;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
        var button=obj.GetComponent<Button>();GameAudio.Attach(button);button.onClick.AddListener(()=>action());return button;
    }
    private void OnDestroy(){if(root!=null)Destroy(root);}
}
