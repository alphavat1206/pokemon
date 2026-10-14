using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PartyFormationView : MonoBehaviour
{
    private GameObject root;
    private TMP_FontAsset font;
    private GachaSettings settings;
    private GachaService save;
    private PokemonGrowthService growth;
    private readonly List<string> selected = new List<string>();
    private Button[] slotButtons = new Button[3];
    private Button complete;
    private TMP_Text heading, message;
    private RectTransform content;
    private ScrollRect scroll;
    private Action<List<string>> onComplete;
    private readonly List<GameObject> cards = new List<GameObject>();
    public void Build(Canvas canvas, TMP_FontAsset fontAsset, GachaSettings config, GachaService service,
        PokemonGrowthService growthService, Action close, Action<List<string>> completeAction)
    {
        font = fontAsset; settings = config; save = service; growth = growthService; onComplete = completeAction;
        root = Box(canvas.transform, "PartyFormation", Vector2.zero, Vector2.zero, new Color(.045f,.065f,.095f)).gameObject;
        var full = root.GetComponent<RectTransform>(); full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one; full.offsetMin = full.offsetMax = Vector2.zero;
        root.GetComponent<Image>().raycastTarget = true;
        heading = Text(root.transform, "Title", "", new Vector2(-340,455), new Vector2(1150,80),46);
        MakeButton(root.transform, "Back", "홈으로",new Vector2(745,455),new Vector2(280,70),close);
        for(int i=0;i<3;i++)
        {
            int index=i;
            slotButtons[i]=MakeButton(root.transform,"Slot"+i,"",new Vector2((i-1)*510,300),new Vector2(480,150),()=>{
                if(index<selected.Count){selected.RemoveAt(index);Refresh();}
            });
        }
        Text(root.transform,"Hint","카드를 누르면 추가 · 위 슬롯을 누르면 해제 · 1번 슬롯이 선두",new Vector2(0,175),new Vector2(1750,60),28);
        var area=Box(root.transform,"OwnedScroll",new Vector2(0,-115),new Vector2(1720,510),new Color(.08f,.10f,.15f));area.raycastTarget=true;
        scroll=area.gameObject.AddComponent<ScrollRect>();
        var viewport=new GameObject("Viewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D));viewport.transform.SetParent(area.transform,false);
        var vr=viewport.GetComponent<RectTransform>();vr.anchorMin=Vector2.zero;vr.anchorMax=Vector2.one;vr.offsetMin=vr.offsetMax=Vector2.zero;viewport.GetComponent<Image>().color=Color.clear;
        content=new GameObject("OwnedCards",typeof(RectTransform)).GetComponent<RectTransform>();content.SetParent(viewport.transform,false);
        content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);
        var grid=content.gameObject.AddComponent<GridLayoutGroup>();grid.cellSize=new Vector2(220,195);grid.spacing=new Vector2(20,20);grid.padding=new RectOffset(30,30,20,20);grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=7;
        scroll.content=content;scroll.viewport=vr;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=40;
        complete=MakeButton(root.transform,"StartStage","",new Vector2(480,-455),new Vector2(740,90),()=>onComplete(new List<string>(selected)));
        message=Text(root.transform,"Message","",new Vector2(-410,-455),new Vector2(880,90),28);
        root.SetActive(false);
    }
    public void Show()
    {
        selected.Clear();selected.AddRange(PartyFormation.Restore(settings.pool,save.State));
        root.SetActive(true);root.transform.SetAsLastSibling();Refresh();
        Canvas.ForceUpdateCanvases();scroll.StopMovement();scroll.verticalNormalizedPosition=1;
    }
    public void Hide()=>root.SetActive(false);
    public void SetMessage(string value)=>message.text=value;
    private void Toggle(string id)
    {
        if(selected.Contains(id))selected.Remove(id);
        else if(selected.Count<3)selected.Add(id);
        else {message.text="최대 3마리까지 편성할 수 있습니다.";return;}
        Refresh();
    }
    private void Refresh()
    {
        int stage=StageDesign.NextStage(save.State.highestStage);
        heading.text=$"스테이지 {stage}{(StageDesign.IsBossStage(stage)?" · 보스":"")} · 적 {StageDesign.EnemyCount(stage)}마리 · 파티 {selected.Count}/3";
        for(int i=0;i<3;i++)
        {
            string value=$"{i+1}번 · 비어 있음";
            if(i<selected.Count)
            {
                var p=Array.Find(settings.pool,e=>e.id==selected[i]);var g=growth.Read(p.id);
                int combatLevel = Math.Min(g.level, growth.LevelCap);
                value=$"{i+1}번{(i==0?" · 선두":"")}\n{p.displayName} · 전투 Lv.{combatLevel}";
                if (g.level > combatLevel) value += $" (보유 Lv.{g.level})";
            }
            slotButtons[i].GetComponentInChildren<TMP_Text>().text=value;
            slotButtons[i].interactable=i<selected.Count;
        }
        foreach(var card in cards){card.SetActive(false);Destroy(card);}cards.Clear();
        var entries=PokemonCollectionModel.Build(settings.pool,save.State);int count=0;
        foreach(var entry in entries)
        {
            if(!entry.IsOwned)continue;
            var p=entry.Pokemon;string id=p.id;bool inParty=selected.Contains(id);
            var card=MakeButton(content,"Member_"+id,"",Vector2.zero,new Vector2(220,195),()=>Toggle(id));
            card.image.color=inParty?new Color(.18f,.38f,.38f):new Color(.12f,.18f,.27f);
            card.GetComponentInChildren<TMP_Text>().gameObject.SetActive(false);
            var image=Box(card.transform,"Sprite",new Vector2(0,25),new Vector2(140,140),Color.white);image.sprite=p.sprite;image.preserveAspect=true;image.enabled=p.sprite!=null;
            Text(card.transform,"Name",p.displayName,new Vector2(0,-55),new Vector2(210,40),27);
            Text(card.transform,"Level",$"Lv.{growth.ReadForBattle(id).level} · {(inParty?"편성됨":GachaService.GradeName(p.grade))}",new Vector2(0,-85),new Vector2(210,30),22);
            cards.Add(card.gameObject);count++;
        }
        int rows=(count+6)/7;content.sizeDelta=new Vector2(0,Math.Max(510,40+rows*195+Math.Max(0,rows-1)*20));
        complete.GetComponentInChildren<TMP_Text>().text=$"편성 완료 · 스테이지 {stage} 도전";
        complete.interactable=selected.Count>0;
        message.text=count==0?"보유 포켓몬이 없습니다. 뽑기로 동료를 얻으세요.":
            $"전투 레벨 상한 Lv.{growth.LevelCap}\n{growth.LevelCapHint}";
    }
    private Image Box(Transform parent,string name,Vector2 pos,Vector2 size,Color color)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(Image));obj.transform.SetParent(parent,false);
        var r=obj.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
        var image=obj.GetComponent<Image>();image.color=color;image.raycastTarget=false;return image;
    }
    private TMP_Text Text(Transform parent,string name,string value,Vector2 pos,Vector2 size,float fontSize)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));obj.transform.SetParent(parent,false);
        var r=obj.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
        var text=obj.GetComponent<TMP_Text>();text.font=font;text.fontSize=fontSize;text.text=value;text.color=Color.white;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;return text;
    }
    private Button MakeButton(Transform parent,string name,string value,Vector2 pos,Vector2 size,Action action)
    {
        var image=Box(parent,name,pos,size,new Color(.16f,.27f,.34f));image.raycastTarget=true;
        var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image; GameAudio.Attach(button);Text(image.transform,"Label",value,Vector2.zero,size,30);button.onClick.AddListener(()=>action());return button;
    }
    private void OnDestroy(){if(root!=null)Destroy(root);}
}
