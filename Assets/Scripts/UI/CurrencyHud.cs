using UnityEngine;
using UnityEngine.UI;
using MedusaHorror.Core;

namespace MedusaHorror.UI
{
    /// <summary>
    /// 右上角信用点显示。任何场景都常驻，钱包变化即时刷新。
    /// </summary>
    public class CurrencyHud : MonoBehaviour
    {
        static CurrencyHud _inst;

        Text _text;
        Canvas _canvas;

        public static CurrencyHud Instance { get { return _inst; } }

        public static CurrencyHud Ensure()
        {
            if (_inst != null) return _inst;
            var go = new GameObject("CurrencyHud");
            _inst = go.AddComponent<CurrencyHud>();
            return _inst;
        }

        void Awake()
        {
            if (_inst != null && _inst != this) { Destroy(gameObject); return; }
            _inst = this;
            BuildUi();
            Wallet.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            Wallet.Changed -= Refresh;
            if (_inst == this) _inst = null;
        }

        void BuildUi()
        {
            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 55;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(canvasGo.transform, false);
            var prt = (RectTransform)panel.transform;
            prt.anchorMin = new Vector2(1f, 1f);
            prt.anchorMax = new Vector2(1f, 1f);
            prt.pivot = new Vector2(1f, 1f);
            prt.sizeDelta = new Vector2(248f, 52f);
            prt.anchoredPosition = new Vector2(-24f, -24f);
            var bg = panel.AddComponent<Image>();
            bg.color = MenuTheme.Hud;
            UiSkin.Apply(prt);
            var currency = new GameObject("Currency", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            currency.rectTransform.SetParent(prt, false);
            currency.rectTransform.anchorMin = currency.rectTransform.anchorMax = new Vector2(0, .5f);
            currency.rectTransform.anchoredPosition = new Vector2(28, 0);
            currency.rectTransform.sizeDelta = new Vector2(26, 26);
            currency.sprite = UiAtlas.Field("Currency");
            currency.enabled = currency.sprite != null;
            currency.color = MenuTheme.Ember;
            currency.raycastTarget = false;
            bg.raycastTarget = false;

            var txtGo = new GameObject("Coins", typeof(RectTransform));
            txtGo.transform.SetParent(panel.transform, false);
            var trt = (RectTransform)txtGo.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(48f, 0f);
            trt.offsetMax = new Vector2(-10f, 0f);
            _text = txtGo.AddComponent<Text>();
            _text.font = CjkFont.Get();
            _text.fontSize = 24;
            _text.alignment = TextAnchor.MiddleRight;
            _text.color = MenuTheme.Ember;
            _text.raycastTarget = false;
            _text.resizeTextForBestFit = true;
            _text.resizeTextMinSize = 15;
            _text.resizeTextMaxSize = 24;
        }

        void Refresh()
        {
            if (_text != null) _text.text = "信用点 " + Wallet.Coins;
        }

        public void SetShown(bool show)
        {
            if (_canvas != null) _canvas.gameObject.SetActive(show);
        }
    }
}
