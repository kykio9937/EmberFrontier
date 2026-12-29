using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace MedusaHorror.UI
{
    /// <summary>
    /// 主菜单：左侧竖排菜单栏 + 独立存档页，Heat 光门主题。
    /// 全部 UI 运行时程序化生成，中文走 CjkFont，背景和图标取自 Resources/UI/HeatMenu。
    /// </summary>
    [DisallowMultipleComponent]
    public class MainMenuScreen : MonoBehaviour
    {
        public string gameScene = "W1_Hospital";

        /// <summary>编辑器诊断用的一次性「开始」脉冲（读取后自动清零）。</summary>
        public static bool debugStartPulse;

        /// <summary>编辑器诊断：一次性打开指定子页面。</summary>
#if UNITY_EDITOR
        public static string debugOpenView;
#endif

        enum View { Main, Load, NewGame, Settings, Chapters }

        const float MenuX = 112f;
        const float MenuTop = 350f;
        const float MenuStep = 80f;

        static readonly Color Ember = MenuTheme.Ember;
        static readonly Color Paper = MenuTheme.Paper;
        static readonly Color TextIdle = new Color(.91f, .89f, .86f);
        static readonly Color TextOff = new Color(.61f, .62f, .64f);
        static readonly Color Highlight = new Color(.96f, .57f, .26f, .18f);

        static readonly string[] MainLabels = { "继续游戏", "新游戏", "载入存档", "章节演示", "设置", "退出游戏" };

        Canvas _canvas;
        Font _font;
        RectTransform _mainRoot;
        RectTransform _panelRoot;

        readonly Text[] _itemTexts = new Text[MainLabels.Length];
        readonly Image[] _itemBars = new Image[MainLabels.Length];
        Text _continueHint;
        int _mainIndex;
        bool _hasSave;

        readonly RawImage[] icons = new RawImage[MainLabels.Length];
        readonly Image[] plates = new Image[MainLabels.Length];
        RectTransform artwork;

        View _view = View.Main;
        int _slotIndex;
        int _pendingDelete = -1;
        float _pendingDeleteUntil;
        int _settingsIndex;
        readonly Text[] _settingValues = new Text[3];
        readonly Image[] _settingRows = new Image[3];
        readonly Image[] _settingEdges = new Image[3];
        readonly Slider[] _volumeSliders = new Slider[3];

        // ------------------------------------------------------------------ 生命周期

        void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Start()
        {
            MedusaHorror.Core.SaveSystem.EndDemo();
            Build();
            ApplyVolumes();
            ShowView(View.Main);

            var audio = MedusaHorror.Core.AudioDirector.Ensure();
            if (audio != null) audio.StartMusic();
        }

        // ------------------------------------------------------------------ 构建

        void Build()
        {
            _font = CjkFont.Get();
            EnsureEventSystem();

            var canvasGo = new GameObject("MainMenuCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildBackground(canvasGo.transform);

            _mainRoot = FullRect("MainMenuRoot", canvasGo.transform);
            BuildTitle(_mainRoot);
            BuildMenuItems(_mainRoot);
            BuildFooter(_mainRoot);

            _panelRoot = null;
        }

        void BuildBackground(Transform parent)
        {
            var baseImage=FullRect("Dark",parent).gameObject.AddComponent<Image>();
            baseImage.color=new Color(.04f,.04f,.055f);
            artwork=FullRect("Threshold",parent);
            var photo=artwork.gameObject.AddComponent<RawImage>();
            photo.texture=Resources.Load<Texture2D>("UI/HeatMenu/Threshold");
            photo.raycastTarget=false;
            if(photo.texture!=null)
            {
                var fit=artwork.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio=(float)photo.texture.width/photo.texture.height;
            }
            var shade=FullRect("Shade",parent).gameObject.AddComponent<RawImage>();
            var tex=new Texture2D(128,1,TextureFormat.RGBA32,false);
            tex.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<128;i++)
                tex.SetPixel(i,0,new Color(.036f,.046f,.062f,.9f*(1-Mathf.SmoothStep(0,1,i/80f))));
            tex.Apply(false,true);
            shade.texture=shadeTexture=tex;
            shade.raycastTarget=false;
        }
        Texture2D shadeTexture;
        void OnDestroy()
        {
            SaveVolumeChanges();
            if (shadeTexture != null) Destroy(shadeTexture);
        }

        Text Label(Transform parent, string name, string value, float x, float y, float width,
            float height, int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var label = R(name, parent, x, y, width, height).gameObject.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.text = value;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        void BuildTitle(Transform parent)
        {
            var title = Label(parent, "Title", MedusaHorror.Core.GameIdentity.DisplayName,
                MenuX - 5, 110, 740, 138, 106, Paper);
            title.fontStyle = FontStyle.Bold;
            AddShadow(title.gameObject, new Color(0f, 0f, 0f, .38f), new Vector2(2, -3));

            var rule = R("Rule", parent, MenuX + 3, 266, 62, 3).gameObject.AddComponent<Image>();
            rule.color = Ember;
            rule.raycastTarget = false;
            var english = MedusaHorror.Core.GameIdentity.EnglishDisplayName.ToUpperInvariant();
            Label(parent, "Identity", string.Join(" ", english.ToCharArray()),
                MenuX + 86, 245, 660, 44, 24, Ember);
        }

        void BuildMenuItems(Transform parent)
        {
            for (int i = 0; i < MainLabels.Length; i++)
            {
                int index = i;
                float y = MenuTop + i * MenuStep;

                var hit = R("Item" + i, parent, MenuX, y, 528f, 66f);
                var hitImg = hit.gameObject.AddComponent<Image>();
                hitImg.color = new Color(1f, 1f, 1f, 0f);
                plates[i]=hitImg;
                var icon=R("Glyph"+i,hit,26,17,32,32).gameObject.AddComponent<RawImage>();
                icon.texture=Resources.Load<Texture2D>("UI/HeatMenu/"+i);
                icon.raycastTarget=false;
                icon.enabled = icon.texture != null;
                icons[i] = icon;
                var btn = hit.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() =>
                {
                    if (!IsMainEnabled(index)) return;
                    _mainIndex = index;
                    RefreshMain();
                    ConfirmMain();
                });
                var hover = hit.gameObject.AddComponent<HoverProxy>();
                hover.onEnter = () =>
                {
                    if (_mainIndex == index || !IsMainEnabled(index)) return;
                    _mainIndex = index;
                    RefreshMain();
                };

                var bar = R("Bar" + i, hit, 0, 0, 5, 66);
                var barImg = bar.gameObject.AddComponent<Image>();
                barImg.color = new Color(0f, 0f, 0f, 0f);
                barImg.raycastTarget = false;
                _itemBars[i] = barImg;

                _itemTexts[i] = Label(hit, "Label" + i, MainLabels[i], 82, 0, 200, 66, 30, TextIdle);
                if (i == 0)
                {
                    _continueHint = Label(hit, "Resume", "", 218, 0, 288, 66, 21, TextOff, TextAnchor.MiddleRight);
                    _continueHint.resizeTextForBestFit = true;
                    _continueHint.resizeTextMinSize = 16;
                    _continueHint.resizeTextMaxSize = 21;
                }
            }
        }

        void BuildFooter(Transform parent)
        {
            var footer = R("Controls", parent, 0, 0, 640, 40);
            BottomAnchor(footer, MenuX, 48, 640, 40);
            BuildKeyHint(footer, 0, "↑ ↓", "选择");
            BuildKeyHint(footer, 166, "Enter", "确认");
            BuildKeyHint(footer, 332, "Esc", "退出");
        }

        void BuildKeyHint(Transform parent, float x, string key, string action)
        {
            var cap = R("Key", parent, x, 0, 78, 38).gameObject.AddComponent<Image>();
            cap.color = new Color(1, .91f, .8f, .12f);
            cap.raycastTarget = false;
            Label(cap.transform, "Binding", key, 0, 0, 78, 38, 21, Paper, TextAnchor.MiddleCenter);
            Label(parent, "Action", action, x + 90, 0, 65, 38, 20, TextIdle);
        }

        // ------------------------------------------------------------------ 每帧

        void Update()
        {
            AnimateBackground();
#if ENABLE_INPUT_SYSTEM
            if (_preferencesDirty && Mouse.current?.leftButton.isPressed != true)
                SaveVolumeChanges();
#endif

#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(debugOpenView))
            {
                string v = debugOpenView;
                debugOpenView = null;
                switch (v)
                {
                    case "load": ShowView(View.Load); break;
                    case "newgame": ShowView(View.NewGame); break;
                    case "settings": ShowView(View.Settings); break;
                }
                return;
            }
#endif

            if (debugStartPulse)
            {
                debugStartPulse = false;
                if (_view == View.Main) ConfirmMain();
                return;
            }

            if (_pendingDelete >= 0 && Time.unscaledTime > _pendingDeleteUntil)
            {
                _pendingDelete = -1;
                RebuildPanel();
            }

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;

            bool up = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
            bool down = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
            bool left = kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
            bool right = kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
            bool enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
            bool esc = kb.escapeKey.wasPressedThisFrame;
            bool del = kb.deleteKey.wasPressedThisFrame;

            switch (_view)
            {
                case View.Main:
                    if (up) MoveMain(-1);
                    if (down) MoveMain(1);
                    if (enter) ConfirmMain();
                    if (esc) QuitGame();
                    break;

                case View.Load:
                case View.NewGame:
                    if (up) MoveSlot(-1);
                    if (down) MoveSlot(1);
                    if (enter) ConfirmSlot();
                    else if (del) RequestDelete();
                    if (esc) BackToMain();
                    break;

                case View.Chapters:
                    if(up || down)
                    {
                        SelectChapter((chapter + (up ? -1 : 1) + chapters.Length) % chapters.Length);
                        PlayUi();
                    }
                    if(enter)PlayChapter(chapter);
                    if(esc)BackToMain();
                    break;
                case View.Settings:
                    if (up) MoveSetting(-1);
                    if (down) MoveSetting(1);
                    if (left) AdjustSetting(-0.1f);
                    if (right) AdjustSetting(0.1f);
                    if (esc) BackToMain();
                    break;
            }
#endif
        }

        void AnimateBackground()
        {
            if(artwork!=null)artwork.localScale=Vector3.one*(1.025f+.02f*Mathf.Sin(Time.unscaledTime*.16f));
        }

        void MoveMain(int delta)
        {
            int start = _mainIndex;
            for (int i = 0; i < MainLabels.Length; i++)
            {
                _mainIndex = (_mainIndex + delta + MainLabels.Length) % MainLabels.Length;
                if (IsMainEnabled(_mainIndex) || _mainIndex == start) break;
            }
            if (_mainIndex != start) PlayUi();
            RefreshMain();
        }

        bool IsMainEnabled(int index)
        {
            if (index == 0) return _hasSave;
            return true;
        }

#if UNITY_EDITOR
        /// <summary>编辑器回归用：外部改动存档后刷新菜单显示。</summary>
        public void DebugRefresh()
        {
            RefreshSaveInfo();
            RefreshMain();
        }
#endif

        void RefreshSaveInfo()
        {
            int latest = MedusaHorror.Core.SaveSystem.LatestSlot;
            _hasSave = latest > 0;
            _continueHint.text = "暂无存档";
            if (_hasSave)
            {
                var info = MedusaHorror.Core.SaveSystem.GetSlotInfo(latest);
                _continueHint.text = Application.CanStreamedLevelBeLoaded(info.scene) ? info.sceneName : "安全检查点";
            }
            _continueHint.color = _hasSave ? TextIdle : TextOff;
            if (!IsMainEnabled(_mainIndex)) _mainIndex = 1;
        }

        void RefreshMain()
        {

            for (int i = 0; i < MainLabels.Length; i++)
            {
                bool selected = i == _mainIndex;
                Color tint = selected ? Ember : TextIdle;
                if (!IsMainEnabled(i)) tint = TextOff;
                icons[i].color = tint;
                _itemTexts[i].color = tint;
                _itemTexts[i].fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
                plates[i].color = selected ? Highlight : Color.clear;
                _itemBars[i].color = selected ? Ember : Color.clear;
            }
        }

        void ConfirmMain()
        {
            if (!IsMainEnabled(_mainIndex))
            {
                PlayUi();
                return;
            }
            PlayUi();
            switch (_mainIndex)
            {
                case 0: ContinueGame(); break;
                case 1: ShowView(View.NewGame); break;
                case 2: ShowView(View.Load); break;
                case 3: ShowView(View.Chapters); break;
                case 4: ShowView(View.Settings); break;
                case 5: QuitGame(); break;
            }
        }

        void ContinueGame()
        {
            string scene = MedusaHorror.Core.SaveSystem.ContinueLatest();
            if(MedusaHorror.Core.CheckpointSystem.HasCheckpoint){MedusaHorror.Core.CheckpointSystem.Load();return;}
            if (string.IsNullOrEmpty(scene))
            {
                Debug.Log("[MainMenu] 没有可继续的存档");
                return;
            }
            LoadScene(scene);
        }

        void QuitGame()
        {
            PlayUi();
            Debug.Log("[MainMenu] 退出游戏");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ 视图切换

        void ShowView(View view)
        {
            if (_view == View.Settings) SaveVolumeChanges();
            _view = view;
            _pendingDelete = -1;

            if (_mainRoot != null) _mainRoot.gameObject.SetActive(view == View.Main);
            if (view == View.Main)
            {
                if (_panelRoot != null)
                {
                    _panelRoot.gameObject.SetActive(false);
                    Destroy(_panelRoot.gameObject);
                    _panelRoot = null;
                }
                RefreshSaveInfo();
                RefreshMain();
                return;
            }
            RebuildPanel();
        }

        void BackToMain()
        {
            PlayUi();
            ShowView(View.Main);
        }

        void RebuildPanel()
        {

            if (_panelRoot != null)
            {
                _panelRoot.gameObject.SetActive(false);
                Destroy(_panelRoot.gameObject);
            }
            _panelRoot = FullRect("Panel", _canvas.transform);
            _slotIndex = Mathf.Clamp(_slotIndex, 0, MedusaHorror.Core.SaveSystem.SlotCount - 1);

            var veil = FullRect("Veil", _panelRoot);
            var vImg = veil.gameObject.AddComponent<Image>();
            vImg.color = new Color(.025f, .03f, .045f, .68f);
            vImg.raycastTarget = true;

            string title = _view == View.Load ? "载入存档"
                         : _view == View.NewGame ? "新游戏"
                         : _view == View.Chapters ? "章节演示" : "设置";
            string sub = _view == View.Load ? "选择一个存档继续你的旅程"
                       : _view == View.NewGame ? "选择存档位开始旅程，覆盖已有进度需再次确认"
                       : _view == View.Chapters ? "章节使用临时进度，返回主菜单后恢复正式存档" : "音频";

            var titleRt = R("PanelTitle", _panelRoot, MenuX, 92f, 900f, 70f);
            var tTxt = titleRt.gameObject.AddComponent<Text>();
            tTxt.font = _font;
            tTxt.fontSize = 52;
            tTxt.fontStyle = FontStyle.Bold;
            tTxt.text = title;
            tTxt.color = Paper;
            tTxt.alignment = TextAnchor.MiddleLeft;
            tTxt.raycastTarget = false;

            var accent = R("PanelAccent", _panelRoot, MenuX - 22f, 96f, 6f, 60f);
            var aImg = accent.gameObject.AddComponent<Image>();
            aImg.color = Ember;
            aImg.raycastTarget = false;

            var subRt = R("PanelSub", _panelRoot, MenuX, 166f, 900f, 34f);
            var sTxt = subRt.gameObject.AddComponent<Text>();
            sTxt.font = _font;
            sTxt.fontSize = 22;
            sTxt.text = sub;
            sTxt.color = TextIdle;
            sTxt.alignment = TextAnchor.MiddleLeft;
            sTxt.raycastTarget = false;

            if (_view == View.Chapters) BuildChapters();
            else if (_view == View.Settings) BuildSettingsPage();
            else BuildSlotPage();

            var back = R("BtnBack", _panelRoot, MenuX, 1006f, 200f, 40f);
            BottomAnchor(back, MenuX, 22f, 200f, 40f);
            var backImg = back.gameObject.AddComponent<Image>();
            backImg.color = new Color(1f, 1f, 1f, 0.05f);
            var backBtn = back.gameObject.AddComponent<Button>();
            backBtn.transition = Selectable.Transition.None;
            backBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            backBtn.onClick.AddListener(BackToMain);
            var backTxt = R("BackLabel", back, 0f, 0f, 200f, 40f);
            BottomAnchor(backTxt, 0f, 4f, 200f, 34f);
            var bTxt = backTxt.gameObject.AddComponent<Text>();
            bTxt.font = _font;
            bTxt.fontSize = 20;
            bTxt.text = "← Esc 返回";
            bTxt.color = new Color(0.72f, 0.74f, 0.78f, 0.9f);
            bTxt.alignment = TextAnchor.MiddleCenter;
            bTxt.raycastTarget = false;
        }

        // ------------------------------------------------------------------ 存档页

        void BuildSlotPage()
        {
            for (int i = 0; i < MedusaHorror.Core.SaveSystem.SlotCount; i++)
                BuildSlotCard(i);

            BuildSlotDetail();

            string tip = _view == View.Load
                ? "Enter 载入    Delete 删除"
                : "Enter 新建或确认覆盖";
            var tipRt = R("SlotTip", _panelRoot, 740f, 1006f, 1000f, 34f);
            BottomAnchor(tipRt, 740f, 26f, 1000f, 34f);
            var tipTxt = tipRt.gameObject.AddComponent<Text>();
            tipTxt.font = _font;
            tipTxt.fontSize = 20;
            tipTxt.text = tip;
            tipTxt.color = new Color(0.78f, 0.81f, 0.85f, 0.95f);
            tipTxt.alignment = TextAnchor.MiddleLeft;
            tipTxt.raycastTarget = false;
        }

        void BuildSlotCard(int i)
        {
            var info = MedusaHorror.Core.SaveSystem.GetSlotInfo(i + 1);
            bool selected = i == _slotIndex;
            float y = 236f + i * 142f;

            var card = R("Card" + i, _panelRoot, MenuX, y, 600f, 122f);
            var cardImg = card.gameObject.AddComponent<Image>();
            cardImg.color = selected
                ? Highlight
                : new Color(1f, 1f, 1f, 0.035f);

            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = cardImg;
            btn.transition = Selectable.Transition.None;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            int index = i;
            btn.onClick.AddListener(() =>
            {
                if (_slotIndex != index) { _pendingDelete = -1; _slotIndex = index; PlayUi(); RebuildPanel(); }
                else ConfirmSlot();
            });

            var hover = card.gameObject.AddComponent<HoverProxy>();
            hover.onEnter = () =>
            {
                if (_slotIndex != index) { _pendingDelete = -1; _slotIndex = index; RebuildPanel(); }
            };

            var edge = R("Edge", card, 0f, 0f, 5f, 122f);
            var eImg = edge.gameObject.AddComponent<Image>();
            eImg.color = selected ? Ember : new Color(0.4f, 0.42f, 0.46f, 0.25f);
            eImg.raycastTarget = false;

            var num = R("Num", card, 26f, 22f, 70f, 80f);
            var nTxt = num.gameObject.AddComponent<Text>();
            nTxt.font = _font;
            nTxt.fontSize = 46;
            nTxt.fontStyle = FontStyle.Bold;
            nTxt.text = "0" + (i + 1);
            nTxt.color = selected ? Ember : TextOff;
            nTxt.alignment = TextAnchor.MiddleLeft;
            nTxt.raycastTarget = false;

            bool pending = _pendingDelete == i + 1;
            string pendingText = _view == View.NewGame ? "再次点击或按 Enter 确认覆盖" : "再按一次 Delete 确认删除";
            string head = pending ? pendingText
                        : info.exists ? info.sceneName
                        : "空存档位";
            var headRt = R("Head", card, 106f, 20f, 470f, 44f);
            var hTxt = headRt.gameObject.AddComponent<Text>();
            hTxt.font = _font;
            hTxt.fontSize = 26;
            hTxt.text = head;
            hTxt.color = pending ? new Color(1f, 0.28f, 0.30f, 1f)
                       : info.exists ? new Color(0.94f, 0.94f, 0.96f, 1f)
                       : selected ? Paper : TextIdle;
            hTxt.alignment = TextAnchor.MiddleLeft;
            hTxt.raycastTarget = false;

            string meta = info.exists
                ? FormatTime(info.savedAt) + "    " + FormatDuration(info.playSeconds)
                : (_view == View.NewGame ? "在此槽开始新的旅程" : "此槽暂无存档");
            var metaRt = R("Meta", card, 106f, 66f, 470f, 32f);
            var mTxt = metaRt.gameObject.AddComponent<Text>();
            mTxt.font = _font;
            mTxt.fontSize = 20;
            mTxt.text = meta;
            mTxt.resizeTextForBestFit = true;
            mTxt.resizeTextMaxSize = 20;
            mTxt.resizeTextMinSize = 16;
            mTxt.color = TextIdle;
            mTxt.alignment = TextAnchor.MiddleLeft;
            mTxt.raycastTarget = false;
        }

        void BuildSlotDetail()
        {
            var info = MedusaHorror.Core.SaveSystem.GetSlotInfo(_slotIndex + 1);

            var panel = R("Detail", _panelRoot, 760f, 236f, 1040f, info.exists ? 560f : 300f);
            var pImg = panel.gameObject.AddComponent<Image>();
            pImg.color = new Color(0.07f, 0.07f, 0.09f, 0.72f);

            var topEdge = R("TopEdge", panel, 0f, 0f, 1040f, 3f);
            var teImg = topEdge.gameObject.AddComponent<Image>();
            teImg.color = new Color(.95f, .68f, .41f, 0.7f);
            teImg.raycastTarget = false;

            var label = R("Label", panel, 40f, 34f, 500f, 28f);
            var lTxt = label.gameObject.AddComponent<Text>();
            lTxt.font = _font;
            lTxt.fontSize = 18;
            lTxt.text = "存档位 0" + (_slotIndex + 1);
            lTxt.color = new Color(.95f, .68f, .41f, 0.85f);
            lTxt.alignment = TextAnchor.MiddleLeft;
            lTxt.raycastTarget = false;

            string big = info.exists ? info.sceneName : (_view == View.NewGame ? "开始新旅程" : "暂无记录");
            var bigRt = R("Big", panel, 40f, 74f, 960f, 92f);
            var bTxt = bigRt.gameObject.AddComponent<Text>();
            bTxt.font = _font;
            bTxt.fontSize = 62;
            bTxt.fontStyle = FontStyle.Bold;
            bTxt.text = big;
            bTxt.color = info.exists ? Ember : Paper;
            bTxt.alignment = TextAnchor.MiddleLeft;
            bTxt.resizeTextForBestFit = true;
            bTxt.resizeTextMinSize = 32;
            bTxt.resizeTextMaxSize = 62;
            bTxt.raycastTarget = false;

            var divider = R("Divider", panel, 40f, 182f, 960f, 2f);
            var dImg = divider.gameObject.AddComponent<Image>();
            dImg.color = new Color(1f, 1f, 1f, 0.12f);
            dImg.raycastTarget = false;

            if (!info.exists)
            {
                var empty = R("Empty", panel, 40f, 214f, 960f, 60f);
                var eTxt = empty.gameObject.AddComponent<Text>();
                eTxt.font = _font;
                eTxt.fontSize = 22;
                eTxt.text = _view == View.NewGame ? "点击选中的存档位或按 Enter 开始游戏" : "请选取已有存档，或返回主菜单开始新游戏";
                eTxt.color = TextIdle;
                eTxt.alignment = TextAnchor.MiddleLeft;
                eTxt.raycastTarget = false;
                return;
            }

            StatRow(panel, 216f, "当前进度", info.sceneName);
            StatRow(panel, 268f, "信用点", info.coins.ToString());
            StatRow(panel, 320f, "已完成任务", info.questsDone.ToString());
            StatRow(panel, 372f, "名下房产", info.housesOwned.ToString());
            StatRow(panel, 424f, "游玩时长", FormatDuration(info.playSeconds));
            StatRow(panel, 476f, "最后保存", FormatTime(info.savedAt));
        }

        void StatRow(RectTransform panel, float y, string key, string value)
        {
            var k = R("K" + key, panel, 40f, y, 220f, 34f);
            var kTxt = k.gameObject.AddComponent<Text>();
            kTxt.font = _font;
            kTxt.fontSize = 20;
            kTxt.text = key;
            kTxt.color = TextIdle;
            kTxt.alignment = TextAnchor.MiddleLeft;
            kTxt.raycastTarget = false;

            var v = R("V" + key, panel, 280f, y, 700f, 34f);
            var vTxt = v.gameObject.AddComponent<Text>();
            vTxt.font = _font;
            vTxt.fontSize = 24;
            vTxt.text = value;
            vTxt.color = new Color(0.95f, 0.95f, 0.97f, 1f);
            vTxt.alignment = TextAnchor.MiddleLeft;
            vTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            vTxt.raycastTarget = false;
        }

        void MoveSlot(int delta)
        {
            _slotIndex = (_slotIndex + delta + MedusaHorror.Core.SaveSystem.SlotCount) % MedusaHorror.Core.SaveSystem.SlotCount;
            _pendingDelete = -1;
            PlayUi();
            RebuildPanel();
        }

        void ConfirmSlot()
        {
            int slot = _slotIndex + 1;
            if (_view == View.NewGame)
            {
                bool exists = MedusaHorror.Core.SaveSystem.HasSlot(slot);
                if (exists && _pendingDelete != slot)
                {
                    _pendingDelete = slot;
                    _pendingDeleteUntil = Time.unscaledTime + 2.5f;
                    RebuildPanel();
                    return;
                }
                _pendingDelete = -1;
                PlayUi();
                MedusaHorror.Core.SaveSystem.StartNewGame(slot);
                LoadScene(MedusaHorror.Core.CampaignRoute.Trial);
                return;
            }

            var info = MedusaHorror.Core.SaveSystem.GetSlotInfo(slot);
            if (!info.exists)
            {
                PlayUi();
                return;
            }
            PlayUi();
            MedusaHorror.Core.SaveSystem.SetCurrentSlot(slot);
            if(MedusaHorror.Core.CheckpointSystem.HasCheckpoint){MedusaHorror.Core.CheckpointSystem.Load();return;}
            LoadScene(string.IsNullOrEmpty(info.scene) ? gameScene : info.scene);
        }

        void RequestDelete()
        {
            if (_view != View.Load) return;
            int slot = _slotIndex + 1;
            if (!MedusaHorror.Core.SaveSystem.HasSlot(slot)) return;

            if (_pendingDelete == slot)
            {
                MedusaHorror.Core.SaveSystem.DeleteSlot(slot);
                _pendingDelete = -1;
                PlayUi();
                RebuildPanel();
                return;
            }
            _pendingDelete = slot;
            _pendingDeleteUntil = Time.unscaledTime + 2.5f;
            RebuildPanel();
        }

        // ------------------------------------------------------------------ 章节演示

        int chapter;
        static readonly (string title, string description)[] chapters =
        {
            ("医院苏醒", "从病房开始探索"),
            ("医院决战", "二楼首领 · 线索已收集"),
            ("荒原堡垒", "10 级 · 双视角与枪械"),
            ("怪物攻城", "15 级 · 守护堡垒"),
            ("堡垒失守", "流浪者 · 村庄重建"),
            ("列车中转", "远行许可 · 购票出发"),
            ("霓虹都市", "自由探索与委托")
        };
        readonly Image[] _chapterRows = new Image[chapters.Length];

        void BuildChapters()
        {
            for (int i = 0; i < chapters.Length; i++)
            {
                int index = i;
                var row = R("Chapter" + i, _panelRoot, MenuX, 246 + i * 82, 904, 70);
                var bg = row.gameObject.AddComponent<Image>();
                _chapterRows[i] = bg;
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => PlayChapter(index));
                row.gameObject.AddComponent<HoverProxy>().onEnter = () => SelectChapter(index);
                Label(row, "Number", (i + 1).ToString("D2"), 28, 0, 64, 70, 23, Ember);
                Label(row, "Title", chapters[i].title, 104, 0, 200, 70, 29, Paper);
                Label(row, "Description", chapters[i].description, 332, 0, 540, 70, 23, TextIdle);
            }
            SelectChapter(chapter);
        }

        void SelectChapter(int index)
        {
            chapter = index;
            for (int i = 0; i < _chapterRows.Length; i++)
                _chapterRows[i].color = i == index ? Highlight : new Color(1, 1, 1, .045f);
        }

        void PlayChapter(int index)
        {
            if(MedusaHorror.Core.SceneLoader.IsLoading)return;
            var scene=index<2?"W1_Hospital":index<5?"W2_Stronghold":index==5?"W3_Subway":"W4_NeonStreet";
            if(!Application.CanStreamedLevelBeLoaded(scene))return;
            var d=new MedusaHorror.Core.SaveData {
                lastScene=scene, survivalVersion=1, level=new[]{1,5,10,15,15,20,20}[index],
                tutorialDone=index>0, hospitalTrainingPassed=index>=2, captainBriefingDone=index>=2,
                thirdPersonTrainingUnlocked=index>=3, coins=index==0?0:1200,
                fortressOutcome=index==4?3:index>=5?2:0, fortressRewardClaimed=index>=5,
                wanderer=index==4, health=index==4?85:100, fortressShield=index==4?0:3600
            };
            if(index>0)
            {
                if(d.level>=10)d.unlockedSkills.Add("pulse");
                if(d.level>=8)d.unlockedSkills.Add("mount");
                if(d.level>=20)d.unlockedSkills.Add("station_access");
                d.items.Add(new MedusaHorror.Core.ItemStack{id="supply_medkit",name="急救包",kind="消耗",count=3,desc="恢复45生命"});
                d.items.Add(new MedusaHorror.Core.ItemStack{id="supply_food",name="口粮",kind="消耗",count=2,desc="恢复40饱食"});
                d.items.Add(new MedusaHorror.Core.ItemStack{id="supply_water",name="净水",kind="消耗",count=2,desc="恢复50饮水"});
            }
            MedusaHorror.Core.SaveSystem.BeginDemo(d);
            MedusaHorror.Core.CheckpointSystem.Duel=index==1;
            LoadScene(scene);
        }

        void BuildSettingsPage()
        {
            string[] names = { "主音量", "音乐", "音效" };
            var data = MedusaHorror.Core.SaveSystem.Data;
            float[] values = { data.masterVolume, data.musicVolume, data.sfxVolume };

            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                float y = 246f + i * 92f;
                var row = R("Set" + i, _panelRoot, MenuX, y, 1000, 72);
                _settingRows[i] = row.gameObject.AddComponent<Image>();
                _settingEdges[i] = R("Edge", row, 0, 0, 5, 72).gameObject.AddComponent<Image>();
                row.gameObject.AddComponent<HoverProxy>().onEnter = () => SelectSetting(index);
                Label(row, "Name", names[i], 32, 0, 234, 72, 27, Paper);
                _settingValues[i] = Label(row, "Val", Mathf.RoundToInt(values[i] * 100) + "%",
                    850, 0, 118, 72, 24, Paper, TextAnchor.MiddleRight);

                var hit = R("Volume", row, 286, 8, 540, 56);
                hit.gameObject.AddComponent<Image>().color = Color.clear;
                var track = R("Track", hit, 0, 24, 540, 8);
                track.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, .16f);
                var fill = FullRect("Fill", track);
                fill.gameObject.AddComponent<Image>().color = Ember;
                var handle = FullRect("Handle", hit);
                handle.sizeDelta = new Vector2(8, -28);
                handle.gameObject.AddComponent<Image>().color = Paper;
                var slider = hit.gameObject.AddComponent<Slider>();
                slider.navigation = new Navigation { mode = Navigation.Mode.None };
                slider.transition = Selectable.Transition.None;
                slider.fillRect = fill;
                slider.handleRect = handle;
                slider.SetValueWithoutNotify(values[i]);
                slider.onValueChanged.AddListener(value => SetVolume(index, value));
                _volumeSliders[i] = slider;
            }
            SelectSetting(_settingsIndex);

            var tipRt = R("SetTip", _panelRoot, MenuX, 1006f, 1200f, 34f);
            BottomAnchor(tipRt, MenuX + 240, 26f, 1200f, 34f);
            var tipTxt = tipRt.gameObject.AddComponent<Text>();
            tipTxt.font = _font;
            tipTxt.fontSize = 20;
            tipTxt.text = "↑ ↓ 选择    ← → 调整    鼠标拖动调节音量";
            tipTxt.color = new Color(0.78f, 0.81f, 0.85f, 0.95f);
            tipTxt.alignment = TextAnchor.MiddleLeft;
            tipTxt.raycastTarget = false;
        }

        void MoveSetting(int delta)
        {
            SelectSetting((_settingsIndex + delta + 3) % 3);
            PlayUi();
        }

        void SelectSetting(int index)
        {
            _settingsIndex = index;
            for (int i = 0; i < _settingRows.Length; i++)
            {
                _settingRows[i].color = i == index ? Highlight : new Color(1, 1, 1, .045f);
                _settingEdges[i].color = i == index ? Ember : Color.clear;
            }
        }

        void AdjustSetting(float delta)
        {
            _volumeSliders[_settingsIndex].value += delta;
        }

        void SetVolume(int index, float value)
        {
            SelectSetting(index);
            var data = MedusaHorror.Core.SaveSystem.Data;
            switch (index)
            {
                case 0: data.masterVolume = value; break;
                case 1: data.musicVolume = value; break;
                case 2: data.sfxVolume = value; break;
            }
            _settingValues[index].text = Mathf.RoundToInt(value * 100) + "%";
            ApplyVolumes();
            _preferencesDirty = true;
        }

        bool _preferencesDirty;

        void SaveVolumeChanges()
        {
            if (!_preferencesDirty) return;
            MedusaHorror.Core.SaveSystem.SavePreferences();
            _preferencesDirty = false;
        }

        void ApplyVolumes()
        {
            var a = MedusaHorror.Core.AudioDirector.Instance;
            if (a == null) return;
            var d = MedusaHorror.Core.SaveSystem.Data;
            a.SetBusVolume(MedusaHorror.Core.AudioBus.Master, d.masterVolume);
            a.SetBusVolume(MedusaHorror.Core.AudioBus.Music, d.musicVolume);
            a.SetBusVolume(MedusaHorror.Core.AudioBus.Sfx, d.sfxVolume);
        }

        // ------------------------------------------------------------------ 工具

        void LoadScene(string scene)
        {
            if (string.IsNullOrEmpty(scene)) scene = gameScene;
            Time.timeScale = 1f;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning("[MainMenu] 场景 " + scene + " 不在 Build Settings，回退到 " + gameScene);
                scene = gameScene;
            }
            if (Application.CanStreamedLevelBeLoaded(scene))
                MedusaHorror.Core.SceneLoader.Load(scene, MedusaHorror.Core.SceneLoader.DisplayName(scene));
            else
                Debug.LogError("[MainMenu] Build Settings 中找不到场景 " + scene);
        }

        void PlayUi()
        {
            var a = MedusaHorror.Core.AudioDirector.Instance;
            if (a != null) a.PlayUi();
        }

        static string FormatDuration(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            int h = total / 3600;
            int m = (total % 3600) / 60;
            if (h > 0) return h + " 小时 " + m + " 分";
            return m + " 分钟";
        }

        static string FormatTime(DateTime t)
        {
            if (t.Year < 2000) return "—";
            return t.ToString("yyyy-MM-dd HH:mm");
        }

        void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        static void AddShadow(GameObject go, Color color, Vector2 distance)
        {
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = distance;
        }

        RectTransform FullRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>左上角锚点布局：x/y 从屏幕左上角量起，向下为正。</summary>
        RectTransform R(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>把元素底部锚定在窗口底边上方 bottom 像素处，避免窄/宽窗口下被裁。</summary>
        static void BottomAnchor(RectTransform rt, float x, float bottom, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(x, bottom);
            rt.sizeDelta = new Vector2(w, h);
        }

    }

    /// <summary>鼠标悬停回调，用于让菜单跟随鼠标高亮。</summary>
    public class HoverProxy : MonoBehaviour, IPointerEnterHandler
    {
        public Action onEnter;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (onEnter != null) onEnter();
        }
    }
}
