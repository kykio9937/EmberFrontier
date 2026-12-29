using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using MedusaHorror.Gameplay;
public static partial class Loft7 {
 static Vector3 offset=new Vector3(-42,22,-66);
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static GameObject Art(string path,Transform parent,Vector3 pos,float yaw=0){
 var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path),parent);
 go.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));return go;}
 static ResidenceLift Lift(Transform parent,Vector3 pos,float yaw,Vector3 landing,bool upper){
 var g=Art(lift,parent,pos,yaw);g.name=upper?"7F · 7B":"1F · 整备街住宅电梯";
 var l=g.AddComponent<ResidenceLift>();l.upper=upper;l.landing=landing;
 l.a=g.transform.Find("Door A");l.b=g.transform.Find("Door B");
 var box=g.AddComponent<BoxCollider>();box.center=V(0,.4f,.14f);box.size=V(1.43f,2.15f,.2f);
 return l;}
 public static void Install(){
 var scene=EditorSceneManager.OpenScene(city);
 var old=GameObject.Find("PlayerHouse");
 if(!old||!old.transform.Find("HouseWallW"))throw new System.Exception("Requires original W4");
 var tenant=old.transform.Find("HouseTenant");tenant.SetParent(null,true);
 var parts=old.GetComponentsInChildren<QuestPickup>();
 foreach(var part in parts)part.transform.SetParent(null,true);
 var travel=old.GetComponentInChildren<FastTravelPoint>();travel.transform.SetParent(null,true);
 Object.DestroyImmediate(old);
 foreach(var r in Object.FindObjectsOfType<MeshRenderer>())if(r.name.StartsWith("Shop_05")&&Vector3.Distance(r.bounds.center,V(-34.84f,2,-57.56f))<1.5f)r.gameObject.SetActive(false);
 var home=new GameObject("PlayerHouse").transform;
 home.gameObject.AddComponent<HouseBuildMode>().houseId=NeonExperience.ApartmentId;
 var room=EditorSceneManager.OpenScene(loft,OpenSceneMode.Additive);
 foreach(var g in room.GetRootGameObjects()){
 if(g.GetComponent<Camera>()||(g.TryGetComponent<Light>(out var sun)&&sun.type==LightType.Directional)||g.name.Contains("WaterPro"))continue;
 SceneManager.MoveGameObjectToScene(g,scene);
 if(PrefabUtility.IsPartOfPrefabInstance(g))PrefabUtility.UnpackPrefabInstance(g,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
 g.transform.SetParent(home,true);}
 EditorSceneManager.CloseScene(room,true);
 foreach(var c in home.GetComponentsInChildren<Camera>())Object.DestroyImmediate(c.gameObject);
 foreach(var col in home.GetComponentsInChildren<Collider>())Object.DestroyImmediate(col);
 var rs=home.GetComponentsInChildren<MeshRenderer>();
 GameObject Find(string n)=>rs.First(r=>r&&r.name==n).gameObject;
 foreach(var r in rs){
 r.gameObject.isStatic=false;
 if(r.name=="Floor"){r.name="HouseFloor";r.transform.SetParent(home,true);r.gameObject.AddComponent<BoxCollider>();continue;}
 if(r.name=="Door")continue;
 if(r.name.StartsWith("Wall ")||r.name=="Stairs"||r.name.StartsWith("Floor structure")||r.name.StartsWith("Fence")||r.name=="door frame"||r.name.StartsWith("door ")||r.name.StartsWith("Window")||r.name=="Ceiling")r.gameObject.AddComponent<MeshCollider>();
 else if(r.bounds.size.y>.3f&&r.bounds.size.x>.25f&&r.bounds.size.z>.25f&&!r.name.Contains("lamp"))r.gameObject.AddComponent<BoxCollider>();
 }
 var doors=rs.Where(r=>r.name=="Door").OrderByDescending(r=>r.bounds.center.z).ToArray();
 doors[0].gameObject.SetActive(false);
 var entry=doors[1].gameObject;entry.transform.SetParent(home,true);entry.name="HouseDoor";
 entry.AddComponent<BoxCollider>();
 var door=entry.AddComponent<DoorInteractable>();door.openAngle=95;door.closedHint="7B · 开门";door.openedHint="7B · 关门";door.Lock();
 doors[2].gameObject.AddComponent<BoxCollider>();doors[2].gameObject.AddComponent<DoorInteractable>();
 Find("Bed").AddComponent<HouseSavePoint>();
 Find("Cabinet").AddComponent<HouseStorage>();
 var light=Find("Switch");light.AddComponent<BoxCollider>().size=Vector3.one*.25f;
 light.AddComponent<ResidenceLights>().lights=home.GetComponentsInChildren<Light>().Where(x=>x.type==LightType.Spot||x.name=="Coffee").ToArray();
 void Shop(string id,string label,int cost,GameObject art,Vector3 pos){
 var node=new GameObject(label);node.transform.SetParent(home);node.transform.position=pos;
 var box=node.AddComponent<BoxCollider>();box.isTrigger=true;box.size=V(.65f,.85f,.6f);
 var s=node.AddComponent<FurnitureShop>();s.furnitureId=id;s.furnitureName=label;s.price=cost;s.furnitureObject=art;art.SetActive(false);}
 Shop("sofa","加座沙发",150,Find("Sofa 2 (3)"),V(8.15f,.6f,10.87f));
 var shelf=Object.Instantiate(Find("Cabinet"),home);Object.DestroyImmediate(shelf.GetComponent<HouseStorage>());shelf.transform.position=V(13.7f,.4f,9.85f);
 Shop("shelf","陈列柜",200,shelf,V(13.65f,.65f,9.85f));
 var gun=Art("Assets/Art/Weapons/Gun/PlayerSciFiGun.prefab",home,V(13.95f,1.55f,7.47f));
 var gr=gun.GetComponentsInChildren<Renderer>();var bounds=gr[0].bounds;foreach(var r in gr)bounds.Encapsulate(r.bounds);
 if(bounds.size.x>bounds.size.z)gun.transform.Rotate(0,90,0);
 gun.transform.localScale*=1.35f/Mathf.Max(bounds.size.x,bounds.size.z);
 bounds=gr[0].bounds;foreach(var r in gr)bounds.Encapsulate(r.bounds);gun.transform.position+=V(13.89f,1.55f,7.47f)-bounds.center;
 travel.transform.SetParent(home,true);travel.transform.position=V(13.64f,.7f,5.7f);
 tenant.SetParent(home,true);tenant.position=V(13.52f,.04f,8.8f);tenant.rotation=Quaternion.Euler(0,-90,0);
 for(int i=0;i<parts.Length;i++){
 var part=parts[i];part.transform.SetParent(home,true);part.transform.position=V(12.65f,.22f,8-i*1.45f);
 Object.DestroyImmediate(part.GetComponent<MeshRenderer>());Object.DestroyImmediate(part.GetComponent<MeshFilter>());
 var prop=Object.Instantiate(Find("TV Remote"),part.transform);prop.transform.localPosition=Vector3.zero;prop.transform.localScale*=3;
 }
 home.position=offset;
 var lobby=new GameObject("整备街 · 住宅入口").transform;
 var low=Lift(lobby,V(-36,1.58f,-57.5f),90,V(-34.35f,1.07f,-57.5f),false);
 var high=Lift(home,offset+V(13, .65f,13.51f),180,offset+V(13.12f,.09f,12.24f),true);
 low.other=high;high.other=low;
 var terminal=Art("Assets/Resources/Transit/DispatchTerminal.prefab",lobby,V(-35.1f,.94f,-56.05f),90);
 var hp=terminal.AddComponent<HousePurchase>();hp.door=door;
 if(!terminal.GetComponentInChildren<Collider>()){var box=terminal.AddComponent<BoxCollider>();box.center=Vector3.up*.7f;box.size=V(.5f,1.4f,.5f);}
 foreach(var r in terminal.GetComponentsInChildren<Renderer>())Debug.Log("PURCHASE "+r.bounds);
 Adjust();
 if(!low.a||!high.b)throw new System.Exception("lift");
 if(!EditorSceneManager.SaveScene(scene,city))throw new System.Exception("save");
 Debug.Log("INSTALLED");
 Audit();}
 public static void Audit(){
 EditorSceneManager.OpenScene(city);Physics.SyncTransforms();
 var home=GameObject.Find("PlayerHouse").transform;
 foreach(var p in new[]{V(-34.35f,1.07f,-57.5f),V(-34,1,-56),offset+V(13.12f,.09f,12.24f),offset+V(11,.1f,12.24f)}){
 Debug.Log("CHECK "+p+" "+string.Join(",",Physics.OverlapCapsule(p+Vector3.up*.33f,p+Vector3.up*1.45f,.28f).Select(c=>c.name))+" floor "+string.Join(",",Physics.RaycastAll(p+Vector3.up*.3f,Vector3.down,1).Select(h=>h.collider.name)));}
 foreach(var col in Physics.OverlapBox(offset+V(10.3f,2.7f,8),V(3.65f,2.57f,5.2f)).Where(c=>!c.transform.IsChildOf(home)).Take(8))Debug.Log("INTRUSION "+col.name);
 Debug.Log("SAVED "+Object.FindObjectsOfType<ResidenceLift>().Length+" "+Object.FindObjectOfType<HousePurchase>().door.name);
 }
}

