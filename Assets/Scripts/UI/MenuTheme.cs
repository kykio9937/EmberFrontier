using UnityEngine;
using UnityEngine.UI;

namespace MedusaHorror.UI
{
    public static class MenuTheme
    {
        public static readonly Color Ember = new Color(1f, .74f, .46f);
        public static readonly Color Paper = new Color(1f, .95f, .86f);
        public static readonly Color Secondary = new Color(.83f, .81f, .78f);
        public static readonly Color Panel = new Color(.055f, .05f, .055f, .98f);
        public static readonly Color Hud = new Color(.045f, .04f, .045f, .9f);
        public static readonly Color Row = new Color(.21f, .20f, .20f, .96f);
        public static readonly Color Selected = new Color(.54f, .32f, .16f);
        public static readonly Color Track = new Color(.25f, .23f, .22f);

        public static void Apply(RectTransform root)
        {
            if (root == null) return;
            if (root.TryGetComponent<Image>(out var background)) background.color = Panel;
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                StyleButton(button);
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                text.font = CjkFont.Get();
                if (text.color == Color.white) text.color = text.fontSize >= 30 ? Ember : Paper;
            }
            UiSkin.Apply(root);
        }

        public static void StyleButton(Button button)
        {
            var image = button.GetComponent<Image>();
            if (!image) return;
            button.targetGraphic = image;
            image.sprite = UiAtlas.Field("Button");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 5;
            image.color = Row;
            var colors = button.colors;
            colors.colorMultiplier = 2.5f;
            colors.normalColor = new Color(.4f, .4f, .4f);
            colors.highlightedColor = new Color(.84f, .62f, .46f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(1f, .72f, .48f);
            colors.disabledColor = new Color(.26f, .26f, .26f, .24f);
            colors.fadeDuration = .09f;
            button.colors = colors;
        }
    }
}
