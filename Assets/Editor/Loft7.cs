using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using MedusaHorror.Gameplay;
public static partial class Loft7{
 const string city="Assets/Scenes/W4_NeonStreet.unity",loft="Assets/Loft7B/Night7B.unity",lift="Assets/SkyportArt/Office Collection 2/Prefabs/Elevator.prefab";
 public static void Survey(){
 EditorSceneManager.OpenScene(loft);
 Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(lift));
 foreach(var r in Object.FindObjectsOfType<MeshRenderer>())Debug.Log("MEAS "+r.name+" "+r.bounds+" "+r.transform.position);
 EditorSceneManager.OpenScene(city);
 foreach(Transform t in GameObject.Find("PlayerHouse").transform)Debug.Log("OLD "+t.name+" "+string.Join(",",t.GetComponents<Component>().Select(x=>x.GetType().Name)));
 foreach(var r in Object.FindObjectsOfType<MeshRenderer>())if(r.bounds.Intersects(new Bounds(new Vector3(-32,2,-58),new Vector3(9,4,10))))Debug.Log("SITE "+r.name+" "+r.bounds);
 }}
