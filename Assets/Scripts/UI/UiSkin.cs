using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MedusaHorror.UI
{
    /// <summary>长驻菜单和 HUD 在切换关卡或重新显示时换用对应场景的素材。</summary>
    [DisallowMultipleComponent]
    public sealed class UiSkin : MonoBehaviour
    {
        Image _frame;
        Image _material;
        string _key;

        public static void Apply(RectTransform root)
        {
            if (!root || root.TryGetComponent<UiSkin>(out _)) return;
            root.gameObject.AddComponent<UiSkin>();
        }

        void Awake()
        {
            var root = (RectTransform)transform;
            _material = Layer(root, "SceneMaterial");
            _material.transform.SetAsFirstSibling();
            _frame = Layer(root, "SkinFrame");
        }

        void OnEnable()
        {
            SceneManager.activeSceneChanged += ChangeScene;
            Refresh(SceneManager.GetActiveScene().name);
        }

        void OnDisable()
        {
            SceneManager.activeSceneChanged -= ChangeScene;
        }

        void ChangeScene(Scene previous, Scene next) => Refresh(next.name);

        void Refresh(string scene)
        {
            var theme = SceneNoticeTheme.For(scene);
            if (_key == theme.key) return;
            _key = theme.key;
            _material.sprite = theme.Background;
            _material.enabled = _material.sprite != null;
            _material.color = new Color(1, 1, 1, .105f);
            theme.SetFrame(_frame, ((RectTransform)transform).rect.height < 300 || ((RectTransform)transform).rect.width < 400);
        }

        static Image Layer(RectTransform parent, string name)
        {
            var layer = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            layer.raycastTarget = false;
            var rt = layer.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return layer;
        }
    }
}
