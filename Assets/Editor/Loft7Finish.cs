using UnityEngine;
using UnityEditor.SceneManagement;
using System.Linq;
using MedusaHorror.Gameplay;
public static partial class Loft7 {
 public static void Finish(){
 var scene=EditorSceneManager.OpenScene(city);
 Adjust();
 if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("save");
 Audit();
 var cam=new GameObject().AddComponent<Camera>();
 cam.fieldOfView=72;cam.nearClipPlane=.04f;
 var rt=new RenderTexture(960,540,24);cam.targetTexture=rt;
 void Shot(string name,Vector3 p,float yaw){
 cam.transform.SetPositionAndRotation(p,Quaternion.Euler(5,yaw,0));cam.Render();
 RenderTexture.active=rt;var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
 tex.ReadPixels(new Rect(0,0,960,540),0,0);
 System.IO.File.WriteAllBytes("../SkyWork/"+name+".jpg",tex.EncodeToJPG(90));}
 Shot("Lobby",V(-32,2.55f,-57),-90);
 Shot("Room",offset+V(9,1.55f,12.8f),161);
 Shot("Window",offset+V(9,1.55f,9),0);
 Shot("Hall",offset+V(13,1.55f,10),0);
 Shot("Cab",offset+V(13,1.55f,12.7f),178);
 for(int i=0;i<24;i++){
 var pt=offset+V(10.47f,4.1f,6.48f)+Quaternion.Euler(0,i*15,0)*Vector3.forward*.76f;
 Debug.Log("STAIR "+i+" "+string.Join(",",Physics.RaycastAll(pt,Vector3.down,5).Select(h=>h.collider.name+":"+h.point.y)));}
 }
 static void Adjust(){
 Physics.SyncTransforms();
 foreach(var c in Physics.OverlapSphere(V(-34.35f,1.5f,-57.5f),.4f))if(c.name=="Shop_05 (5)")c.gameObject.SetActive(false);
 var hp=Object.FindObjectOfType<HousePurchase>();
 hp.transform.localScale=V(.19f,1,1);
 hp.GetComponent<BoxCollider>().size=V(4.6f,1.25f,.5f);
 hp.door.openAngle=-95;
 hp.transform.position=V(-36.03f,1.35f,-55.78f);
 var entrance=hp.transform.parent.GetComponentInChildren<ResidenceLift>();
 entrance.transform.position=V(-36.17f,1.58f,-57.67f);
 entrance.landing=V(-34.55f,1.07f,-57.67f);
 entrance.other.landing=offset+V(13,.09f,12.26f);
 var lobby=hp.transform.parent;
 if(!lobby.Find("入口照明")){
 var lamp=new GameObject("入口照明").AddComponent<Light>();
 lamp.transform.SetParent(lobby);lamp.transform.position=V(-34.65f,3.18f,-57.2f);
 lamp.type=LightType.Point;lamp.color=new Color(.42f,.75f,1);lamp.range=4;lamp.intensity=3;
 }
 var home=GameObject.Find("PlayerHouse").transform;
 foreach(var lift in Object.FindObjectsOfType<ResidenceLift>()){
 var anim=lift.GetComponent<Animation>();if(anim)Object.DestroyImmediate(anim);
 foreach(var c in lift.GetComponentsInChildren<Collider>())if(c.transform!=lift.transform)Object.DestroyImmediate(c);
 }
 home.Find("HouseTenant").position=offset+V(13.58f,.04f,10.99f);
 foreach(var c in home.GetComponentsInChildren<BoxCollider>())if(c.name=="Blanket")c.enabled=false;
 var stair=home.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="Stairs");
 stair.GetComponent<MeshCollider>().enabled=true;
 var old=home.Find("旋梯通行");if(old)Object.DestroyImmediate(old.gameObject);
 var route=new GameObject("旋梯通行").transform;route.SetParent(home,false);
 route.localPosition=V(10.47f,0,6.48f);
 foreach(bool upper in new[]{false,true}){
 var node=new GameObject(upper?"下楼":"卧室").transform;node.SetParent(route,false);
 node.localPosition=upper?V(-.91f,3.65f,-.51f):V(.12f,.8f,1.05f);
 var trigger=node.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=V(.78f,1.45f,.75f);
 var stairs=node.gameObject.AddComponent<ResidenceStairs>();stairs.upper=upper;stairs.pivot=route;
 }
 var travel=home.GetComponentInChildren<FastTravelPoint>();
 Debug.Log("TRAVEL "+travel.name+" "+travel.GetComponentsInChildren<Renderer>().Length);
 foreach(var r in travel.GetComponentsInChildren<Renderer>())Debug.Log("KIOSK "+r.bounds);
 
 foreach(var r in hp.transform.parent.GetComponentsInChildren<MeshRenderer>())Debug.Log("LOBBY "+r.name+" "+r.bounds);
 }
}
