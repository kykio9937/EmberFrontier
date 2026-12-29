using UnityEngine;
using System.Collections;
using MedusaHorror.Core;
using MedusaHorror.Player;
using UnityEngine.UI;
namespace MedusaHorror.Gameplay
{
 public sealed class ResidenceLift:MonoBehaviour,IInteractable
 {
    public ResidenceLift other;
    public Transform a,b;
    public Vector3 landing;
    public bool upper;
    public static bool Riding {get;private set;}
    public bool CanInteract=>!Riding&&!SceneLoader.IsLoading;
    bool Owned=>SaveSystem.Data.houses.Contains(NeonExperience.ApartmentId);
    public string Hint=>upper?"一层 · 整备街":Owned?"住宅电梯 · 七层 7B":"请先在旁边的终端购买 7B";
    void Awake(){
        foreach(var c in GetComponentsInChildren<Collider>())
            if(c.transform!=transform)c.enabled=false;
    }
    public void Interact(){
        if(!CanInteract||InputReader.blocked)return;
        if(!upper&&!Owned){LootToast.Show(Hint);return;}
        var p=FindObjectOfType<ThirdPersonController>();
        if(p&&p.enabled&&p.TryGetComponent<CharacterController>(out var cc)&&cc.enabled)StartCoroutine(Ride(p,cc));
    }
    IEnumerator Fade(ResidenceLift lift,CanvasGroup cover,bool enter){
        var x=lift.a.localPosition;var y=lift.b.localPosition;
        AudioDirector.Instance?.Play(SfxId.DoorOpen,.7f,1);
        for(float t=0;t<1;t+=Time.unscaledDeltaTime*1.45f){
            float f=Mathf.SmoothStep(0,1,t);
            cover.alpha=enter?f:1-f;
            var v=Vector3.right*(.46f*Mathf.SmoothStep(0,1,Mathf.Clamp01((cover.alpha-.65f)/.35f)));
            lift.a.localPosition=x+v;lift.b.localPosition=y-v;
            yield return null;
        }
        lift.a.localPosition=x;lift.b.localPosition=y;cover.alpha=enter?1:0;
    }
    IEnumerator Ride(ThirdPersonController p,CharacterController cc){
        var overlay=new GameObject("住宅电梯",typeof(Canvas),typeof(CanvasGroup));
        var canvas=overlay.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;
        var cover=overlay.GetComponent<CanvasGroup>();cover.alpha=0;
        var bg=new GameObject("Fade",typeof(Image)).GetComponent<Image>();bg.color=new Color(.012f,.022f,.045f);
        var label=new GameObject("Floor",typeof(Text)).GetComponent<Text>();
        label.font=MedusaHorror.UI.CjkFont.Get();label.fontSize=32;label.alignment=TextAnchor.MiddleCenter;
        foreach(var r in new[]{bg.rectTransform,label.rectTransform}){
            r.SetParent(overlay.transform,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.sizeDelta=Vector2.zero;
        }
        Riding=true;InputReader.blocked=true;p.enabled=false;cc.enabled=false;
        try{
            yield return Fade(this,cover,true);
            for(int i=1;i<=7;i++){
                label.text="整备街    /    住宅电梯     "+(upper?8-i:i)+" F";
                if(i==4){p.transform.position=other.landing;p.SetYaw(upper?90:-90);p.ResetVerticalMotion();}
                yield return new WaitForSecondsRealtime(.23f);
            }
            yield return Fade(other,cover,false);
        }finally{
            if(cc)cc.enabled=true;if(p)p.enabled=true;
            InputReader.blocked=false;Riding=false;Destroy(overlay);
        }
    }
 }
}
