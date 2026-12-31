using UnityEngine;
using UnityEngine.UI;
using MedusaHorror.Gameplay;
namespace MedusaHorror.UI
{
    public sealed class TrainingEntranceGuide:MonoBehaviour
    {
        readonly Vector3[] corners = new Vector3[4];
        int lastDistance = -1;
        Transform target;Transform player;Text label;
        void Start()
        {
            foreach(var p in FindObjectsOfType<WorldTravelPoint>())if(p.trainingHub)target=p.transform;
            if(target==null){Destroy(gameObject);return;}
            var canvas=new GameObject("TrainingGuideCanvas",typeof(Canvas),typeof(CanvasScaler));canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=119;var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            label=W2ChoicePanel.Label(canvas.transform,"",Vector2.zero,new Vector2(300,60),21);label.alignment=TextAnchor.MiddleCenter;label.color=MenuTheme.Ember;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .94f);
            shadow.effectDistance = new Vector2(1f, -2f);
        }
        void AvoidPanel(RectTransform panel, Vector2 half, ref Vector3 point)
        {
            if (!panel || !panel.gameObject.activeInHierarchy) return;
            // 两个面板均使用 Overlay 画布，按实际屏幕矩形避让，兼容地图折叠。
            panel.GetWorldCorners(corners);
            if (point.y + half.y >= corners[0].y && point.y - half.y <= corners[2].y)
                point.x = Mathf.Max(point.x, corners[2].x + half.x);
        }

        void LateUpdate()
        {
            if(target==null||label==null||Camera.main==null)return;
            if(player==null){var controller=FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();if(controller==null)return;player=controller.transform;}
            var point=Camera.main.WorldToScreenPoint(target.position+Vector3.up*3);var parent=(RectTransform)label.transform.parent;
            if(point.z<0){point.x=Screen.width-point.x;point.y=Screen.height*.75f;}
            var half = (label.rectTransform.rect.size * .5f + Vector2.one * 12f) * label.canvas.scaleFactor;
            point.y = Mathf.Clamp(point.y, half.y, Screen.height - half.y);
            if (LevelMinimap.Instance) AvoidPanel(LevelMinimap.Instance.Panel, half, ref point);
            if (QuestHud.Instance) AvoidPanel(QuestHud.Instance.Panel, half, ref point);
            point.x = Mathf.Clamp(point.x, half.x, Screen.width - half.x);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,point,null,out var local);label.rectTransform.anchoredPosition=local;
            int distance = Mathf.RoundToInt(Vector3.Distance(player.position, target.position));
            if (distance != lastDistance)
            {
                lastDistance = distance;
                label.text = "训练入口 · 医院 / W0\n" + distance + " 米";
            }
            label.enabled=!MedusaHorror.Player.InputReader.blocked;
        }
    }
}
