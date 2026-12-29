using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using MedusaHorror.Gameplay;
public static partial class Loft7 {
 public static void Sites(){
 EditorSceneManager.OpenScene(city);Physics.SyncTransforms();
 foreach(var g in Object.FindObjectsOfType<SkyportLift>())Debug.Log("PORT "+g.transform.position+" "+g.Landing);
 var relay=Object.Instantiate(Resources.Load<GameObject>("Transit/RelayTerminal"));
 foreach(var r in relay.GetComponentsInChildren<MeshRenderer>())Debug.Log("RELAY "+r.bounds);
 foreach(var p in new[]{V(-18,1,-58.5f),V(-27,1,-37),V(-24,1,-16),V(-21,1,-51),V(-3,1,-30),V(-12,1,-2),V(-77,1,-32),V(-39,1,48),V(54,1,16)}){
 string data="";
 foreach(var v in new[]{Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){
 for(float d=3;d>=.5f;d-=.5f){
 var q=p+v*d;var s=q-v*1.55f;
 if(!NeonExperience.FindFloor(q,out var t)||Vector3.Distance(q,t)>.4f||!NavMesh.SamplePosition(s,out var nav,.4f,NavMesh.AllAreas)||Physics.CheckCapsule(t+Vector3.up*.45f,t+Vector3.up*1.3f,.38f,~0,QueryTriggerInteraction.Ignore)||Physics.CheckCapsule(s+Vector3.up*.5f,s+Vector3.up*1.4f,.33f,~0,QueryTriggerInteraction.Ignore)||Physics.Linecast(s+Vector3.up,t+Vector3.up))continue;
 Physics.Raycast(t+Vector3.up,v,out var h,3);
 data+=t+" "+(h.collider?h.collider.name+" "+h.distance:"open")+" ";break;
 }}
 Debug.Log("SITES "+p+" "+data);}
 }}
