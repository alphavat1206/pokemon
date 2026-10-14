using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleResultView : MonoBehaviour
{
    private GameObject root;
    public void Show(Canvas canvas, TMP_FontAsset font, int stage, bool canContinue, Action next, Action home, bool finalClear = false, bool rewardSaved = false, int extraBalls = 0)
    {
        if (root != null) return;
        root = new GameObject("StageClearMenu", typeof(RectTransform), typeof(Image)); root.transform.SetParent(canvas.transform, false);
        var full = root.GetComponent<RectTransform>(); full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one; full.offsetMin = full.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = new Color(.035f,.055f,.095f,.96f);
        Text("Title", stage > 0 ? $"스테이지 {stage} 클리어!" : "승리!", new Vector2(0,190), new Vector2(1500,140),64,font);
        if (stage > 0 && rewardSaved)
            Text("Rewards", $"클리어 보상 · 경험치 아이템 {PokemonGrowthService.StageExperienceReward(stage)}개 / 몬스터볼 {PokemonGrowthService.StageBallReward(stage) + extraBalls}개",
                new Vector2(0,125), new Vector2(1550,60),30,font);
        Text("Message",finalClear ? $"{StageDesign.MaxStage}스테이지를 모두 완료했습니다!" : canContinue ? "진행과 보상을 저장했습니다. 다음 모험을 선택하세요." : "다음 스테이지를 준비하지 못했습니다. 홈에서 진행을 확인하세요.",
            new Vector2(0,55),new Vector2(1550,100),30,font);
        Button("NextStage",finalClear ? "모든 스테이지 완료" : "다음 스테이지",new Vector2(-390,-130),font,next).interactable=canContinue;
        Button("ReturnHome","홈으로",new Vector2(390,-130),font,home);
        root.transform.SetAsLastSibling();
    }
    public void SetMessage(string value) { if(root!=null)root.transform.Find("Message").GetComponent<TMP_Text>().text=value; }
    private void Text(string name,string value,Vector2 pos,Vector2 size,float fontSize,TMP_FontAsset font)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));obj.transform.SetParent(root.transform,false);
        var r=obj.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
        var text=obj.GetComponent<TMP_Text>();text.font=font;text.fontSize=fontSize;text.text=value;text.color=Color.white;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
    }
    private Button Button(string name,string value,Vector2 pos,TMP_FontAsset font,Action action)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));obj.transform.SetParent(root.transform,false);
        var r=obj.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=new Vector2(700,120);
        obj.GetComponent<Image>().color=new Color(.16f,.29f,.37f);
        var label=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));label.transform.SetParent(obj.transform,false);
        var lr=label.GetComponent<RectTransform>();lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=lr.offsetMax=Vector2.zero;
        var text=label.GetComponent<TMP_Text>();text.font=font;text.fontSize=42;text.text=value;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
        var button=obj.GetComponent<Button>();button.onClick.AddListener(()=>action());GameAudio.Attach(button);return button;
    }
    private void OnDestroy(){if(root!=null)Destroy(root);}
}
