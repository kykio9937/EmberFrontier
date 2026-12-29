using System.Collections;
using UnityEngine;
using MedusaHorror.Player;

namespace MedusaHorror.Gameplay
{
    public sealed class ResidenceStairs : MonoBehaviour, IInteractable
    {
        public bool upper;
        public Transform pivot;
        public string Hint => upper ? "沿旋梯下楼" : "沿旋梯去卧室";
        public bool CanInteract => !InputReader.blocked;

        public void Interact()
        {
            var player = FindObjectOfType<ThirdPersonController>();
            if (!CanInteract || !player || !player.enabled) return;
            var controller = player.GetComponent<CharacterController>();
            if (controller && controller.enabled) StartCoroutine(Climb(player,controller));
        }

        IEnumerator Climb(ThirdPersonController player,CharacterController controller)
        {
            var start = player.transform.position;
            var end = pivot.position + (upper ? new Vector3(.4f,.07f,1.55f) : new Vector3(-1.4f,3.02f,-.82f));
            InputReader.blocked = true;
            controller.enabled = player.enabled = false;
            try
            {
                for(float time=0;time<1;time+=Time.deltaTime/3.4f)
                {
                    float t = Mathf.Clamp01((time-.16f)/.68f);
                    if(upper)t=1-t;
                    float angle = -12+265*t;
                    var step = pivot.position + Quaternion.Euler(0,angle,0)*Vector3.forward*.73f + Vector3.up*(.08f+2.91f*t);
                    var pos = Vector3.Lerp(start,step,Mathf.SmoothStep(0,1,time/.16f));
                    player.transform.position = Vector3.Lerp(pos,end,Mathf.SmoothStep(0,1,(time-.84f)/.16f));
                    player.SetYaw(Mathf.LerpAngle(player.transform.eulerAngles.y,angle+(upper?-90:90),Time.deltaTime*8));
                    yield return null;
                }
                player.transform.position=end;
                player.SetYaw(upper?0:-90);
                player.ResetVerticalMotion();
            }
            finally
            {
                if(controller)controller.enabled=true;
                if(player)player.enabled=true;
                InputReader.blocked=false;
            }
        }
    }
}
