using UnityEngine;
using UnityEngine.UI;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;

namespace MedusaHorror.UI
{
    /// <summary>底部居中显示等级与经验条：升级时闪一下并提示解锁内容。</summary>
    public class ExpHud : MonoBehaviour
    {
        static ExpHud _instance;

        Canvas _canvas;
        Text _levelText;
        Text _xpText;
        Image _fill;
        Image _flash;
        float _flashT;
        bool _shown = true;
        int _lastLevel;
        float _lastXp = -1f;

        public static ExpHud Ensure()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("ExpHud");
            Object.DontDestroyOnLoad(go);
            _instance = go.AddComponent<ExpHud>();
            _instance.Build();
            return _instance;
        }

        public void SetShown(bool on)
        {
            _shown = on;
            if (_canvas != null) _canvas.gameObject.SetActive(on);
        }

        void OnEnable()
        {
            Progression.Changed += Refresh;
            Progression.LeveledUp += OnLevelUp;
        }

        void OnDisable()
        {
            Progression.Changed -= Refresh;
            Progression.LeveledUp -= OnLevelUp;
        }

        void OnLevelUp(int level)
        {
            _flashT = 0.9f;
            string extra = "";
            for (int i = 0; i < Progression.Unlocks.Length; i++)
            {
                var u = Progression.Unlocks[i];
                if (u.level == level) { extra = " · 解锁「" + u.name + "」" + u.desc; break; }
            }
            LootToast.Show("升级！ Lv " + level + extra);
            var a = AudioDirector.Instance;
            if (a != null) a.Play(SfxId.Pickup, 0.9f, 1.35f);
        }

        void Update()
        {
            if (!_shown) return;
            Refresh();

            if (_flashT > 0f)
            {
                _flashT = Mathf.Max(0f, _flashT - Time.deltaTime);
                if (_flash != null)
                {
                    var c = _flash.color;
                    c.a = _flashT * 0.5f;
                    _flash.color = c;
                }
            }
        }

        void Refresh()
        {
            if (_levelText == null || _fill == null) return;
            int lv = Progression.Level;
            float xp = Progression.Xp;
            // 读档和演示切换也会直接替换数据，只在数值变化时重建文字。
            if (lv == _lastLevel && xp == _lastXp) return;
            _lastLevel = lv;
            _lastXp = xp;
            float need = Progression.XpToNext;

            _levelText.text = "Lv " + lv;
            _xpText.text = lv >= Progression.MaxLevel
                ? "已满级"
                : Mathf.RoundToInt(xp) + " / " + Mathf.RoundToInt(need);
            float fraction = lv >= Progression.MaxLevel ? 1f : Mathf.Clamp01(xp / need);
            _fill.rectTransform.anchorMax = new Vector2(fraction, 1f);
        }

        void Build()
        {
            var go = new GameObject("ExpCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 90;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var font = CjkFont.Get();

            var panel = new GameObject("Experience", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var root = panel.rectTransform;
            root.SetParent(go.transform, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, 0f);
            root.anchoredPosition = new Vector2(0f, 24f);
            root.sizeDelta = new Vector2(480f, 72f);
            panel.color = MenuTheme.Hud;
            panel.raycastTarget = false;
            var green = new Color(.30f, .92f, .52f);
            _levelText = MakeText(root, font, 25, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.zero, new Vector2(18f, 48f), new Vector2(150f, 32f), green);
            _levelText.name = "Level";
            _levelText.fontStyle = FontStyle.Bold;
            _xpText = MakeText(root, font, 22, TextAnchor.MiddleRight,
                Vector2.zero, Vector2.zero, new Vector2(168f, 48f), new Vector2(294f, 32f), MenuTheme.Paper);
            _xpText.name = "ExperienceValue";

            var track = new GameObject("BarBg", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var bar = track.rectTransform;
            bar.SetParent(root, false);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = Vector2.right;
            bar.offsetMin = new Vector2(18f, 14f);
            bar.offsetMax = new Vector2(-18f, 26f);
            track.color = new Color(.09f, .28f, .18f);
            track.raycastTarget = false;

            _fill = new GameObject("BarFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var fill = _fill.rectTransform;
            fill.SetParent(bar, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.up;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            _fill.color = green;
            _fill.raycastTarget = false;

            var flashGo = new GameObject("Flash", typeof(RectTransform));
            flashGo.transform.SetParent(root, false);
            var lrt = flashGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            _flash = flashGo.AddComponent<Image>();
            _flash.color = new Color(.46f, 1f, .63f, 0f);
            _flash.raycastTarget = false;

            Refresh();
        }

        static Text MakeText(Transform parent, Font font, int size, TextAnchor anchor,
            Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sizeDelta, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            var t = go.AddComponent<Text>();
            t.raycastTarget = false;
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
