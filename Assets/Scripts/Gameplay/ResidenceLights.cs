using UnityEngine;
namespace MedusaHorror.Gameplay
{
 public sealed class ResidenceLights:MonoBehaviour,IInteractable
 {
    public Light[] lights;
    public bool CanInteract=>lights.Length>0;
    public string Hint=>lights[0].enabled?"切换夜灯":"打开室内灯";
    public void Interact(){bool on=!lights[0].enabled;foreach(var l in lights)l.enabled=on;}
 }
}
