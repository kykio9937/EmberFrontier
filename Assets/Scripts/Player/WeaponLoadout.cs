using UnityEngine;
using MedusaHorror.Core;
using MedusaHorror.UI;
using MedusaHorror.Gameplay;

namespace MedusaHorror.Player
{
    public enum WeaponKind
    {
        Sword = 0,
        /// <summary>脉冲步枪：等级 10 解锁。</summary>
        Rifle = 2
    }

    /// <summary>
    /// 武器切换中枢：剑（MeleeWeapon）/ 枪（PlayerWeapon）共用同一套输入（左键）与 HUD。
    /// 数字键 1 切剑、2 切枪，Q 在两者间来回切换；同一时刻只有一把武器可见且响应输入。
    /// 枪械封锁：gunUnlocked=false 时数字键 2 / Q 切枪一律驳回，枪体不显示、HUD 无枪位；
    /// 达到 10 级后自动解锁，恢复 2 / Q 切枪。
    /// </summary>
    [DisallowMultipleComponent]
    public class WeaponLoadout : MonoBehaviour
    {
        public MeleeWeapon sword;
        public PlayerWeapon gun;
        [Tooltip("脉冲步枪（等级 10 解锁），留空则运行时自动创建")]
        public PlayerWeapon rifle;
        public GameObject rifleModel;
        public InputReader input;
        public WeaponHud hud;
        public WeaponKind startWeapon = WeaponKind.Sword;
        public bool useNumberKeys = true;
        public bool useToggleKey = true;

        [Header("枪械封锁（10 级开放）")]
        [Tooltip("false = 枪械封存：数字键 2 与 Q 切枪无效、步枪 隐藏、HUD 不显示枪位")]
        public bool gunUnlocked = false;
        [Tooltip("旧场景兼容字段，当前以等级为准")]
        public bool autoUnlockOnBossDefeat = true;
        [Tooltip("探测 Boss 死亡状态的轮询间隔（秒）")]
        public float bossPollInterval = 0.5f;

        public WeaponKind Current { get; private set; }
        public int SwitchCount { get; private set; }
        public int BlockedSwitches { get; private set; }
        public string LastSwitchSource { get; private set; }
        public string LastBlockedSource { get; private set; }
        public bool GunUnlocked { get { return gunUnlocked; } }

        /// <summary>诊断用：>-1 时下一帧切到该武器（0 剑 / 1 枪），与真实输入走同一判定。</summary>
        public static int debugSwitchTo = -1;

        /// <summary>诊断用：1/2 对应数字键，4 对应 Q，下一帧按真实输入路径处理一次。</summary>
        public static int debugPressKey = 0;


        float _lastToastTime = -10f;
        const float SwitchDuration = 1.6f;
        const float StowDuration = 0.7f;
        float _switchElapsed;
        bool _equipped, _swapped;
        WeaponKind _pendingWeapon;
        string _pendingSource;
        public bool IsSwitching { get; private set; }
        public float SwitchElapsed => _switchElapsed;
        public bool SwitchHasSwapped => _swapped;
        public float StowAmount => !IsSwitching ? 0f : (_swapped
            ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_switchElapsed - StowDuration) / (SwitchDuration - StowDuration)))
            : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_switchElapsed / StowDuration)));

        void Awake()
        {
            if (input == null) input = GetComponent<InputReader>();
            if (sword == null) sword = GetComponent<MeleeWeapon>();
            if (gun == null) gun = GetComponent<PlayerWeapon>();
            if (hud == null) hud = GetComponent<WeaponHud>();
            EnsureRifle();
            if (LastSwitchSource == null) LastSwitchSource = "初始化";
        }

        /// <summary>宽松解析引用：场景重建后序列化引用可能失效，按组件层级就近重取。</summary>
        void ResolveRefs()
        {
            if (input == null) input = GetComponent<InputReader>();
            if (sword == null)
            {
                sword = GetComponent<MeleeWeapon>();
                if (sword == null) sword = GetComponentInChildren<MeleeWeapon>(true);
            }
            if (gun == null)
            {
                gun = GetComponent<PlayerWeapon>();
                if (gun == null) gun = GetComponentInChildren<PlayerWeapon>(true);
            }
            if (hud == null)
            {
                hud = GetComponent<WeaponHud>();
                if (hud == null) hud = GetComponentInChildren<WeaponHud>(true);
            }
            EnsureRifle();
            if (LastSwitchSource == null) LastSwitchSource = "初始化";
        }

        // 复用场景的枪械组件，保留 HUD、准星与相机引用。旧存档步枪枚举仍为 2。
        void EnsureRifle()
        {
            if (rifle != null) return;
            if (gun == null) gun = gameObject.AddComponent<PlayerWeapon>();
            var w = gun;
            w.gunModel = Resources.Load<GameObject>("Nova/Nova") ?? rifleModel;
            w.gunMaterial = null;
            w.gunModelLength = .62f;
            w.damage = 24f;
            w.roundsPerSecond = 8.5f;
            w.magazineSize = 30;
            w.reserveAmmo = 300;
            w.reloadTime = 1.9f;
            w.range = 90f;
            w.spreadBase = 0.55f;
            w.spreadPerShot = 0.42f;
            w.spreadMax = 3.6f;
            w.spreadRecoverPerSecond = 5.5f;
            w.recoilPerShot = 0.9f;
            w.aimHeight = 1.35f;
            w.bodyLength = 0.46f;
            w.bodyHeight = 0.10f;
            w.bodyWidth = 0.075f;
            w.bodyColor = new Color(0.12f, 0.16f, 0.22f, 1f);
            w.gripColor = new Color(0.07f, 0.09f, 0.12f, 1f);
            w.emissive = true;
            w.emissiveColor = new Color(0.25f, 0.85f, 1f, 1f);
            w.inputEnabled = false;
            rifle = w;
        }

        void Start()
        {
            ResolveRefs();
            gunUnlocked=Progression.Level>=10;
            Equip(startWeapon, "初始化");
        }

        void Update()
        {
            if (IsSwitching)
            {
                _switchElapsed += Time.deltaTime;
                if (!_swapped && _switchElapsed >= StowDuration)
                {
                    ApplyEquipment(_pendingWeapon, _pendingSource);
                    _swapped = true;
                }
                if (_switchElapsed >= SwitchDuration) IsSwitching = false;
                return;
            }
            if (gun == null || sword == null || hud == null) ResolveRefs();

            if(gunUnlocked != (Progression.Level>=10))
            {
                gunUnlocked=Progression.Level>=10;
                if(!gunUnlocked) ApplyEquipment(WeaponKind.Sword,"等级限制");
                else if(hud!=null) hud.SetHintText("1 长剑 · 2 步枪 · Q 切换 · T 视角");
            }

            if (debugSwitchTo >= 0)
            {
                var k = debugSwitchTo == 0 ? WeaponKind.Sword
                      : WeaponKind.Rifle;
                debugSwitchTo = -1;
                Equip(k, "诊断命令");
                return;
            }

            if (debugPressKey != 0)
            {
                int key = debugPressKey;
                debugPressKey = 0;
                HandlePress(key, "诊断按键");
                return;
            }

            if (input == null) return;

            // 暂停 / 结算面板下不响应切换（避免 Q 与暂停面板的退出键冲突）
            var flow = GameFlow.Instance;
            if (flow != null && !flow.IsRunning) return;

            if (useNumberKeys)
            {
                if (input.Weapon1Pressed) { HandlePress(1, "数字键 1"); return; }
                if (input.Weapon2Pressed) { HandlePress(2, "数字键 2"); return; }
            }
            if (useToggleKey && input.SwitchWeaponPressed) HandlePress(4, "Q 切换");
        }

        /// <summary>统一按键入口：数字键 1 / 2 与 Q 都经此判定，封锁态下切枪请求被驳回并回落剑。</summary>
        void HandlePress(int key, string source)
        {
            var flow = GameFlow.Instance;
            if (flow != null && !flow.IsRunning) return;

            switch (key)
            {
                case 1:
                    Equip(WeaponKind.Sword, source);
                    break;
                case 2:
                    Equip(WeaponKind.Rifle, source);
                    break;
                case 4:
                    Equip(NextWeapon(), source);
                    break;
            }
        }

        WeaponKind NextWeapon() => Current == WeaponKind.Sword && gunUnlocked
            ? WeaponKind.Rifle : WeaponKind.Sword;

        public void UnlockGun(string reason="等级解锁")
        {
            gunUnlocked=Progression.Level>=10;
        }

        /// <summary>装备指定武器：显隐模型、切换输入开关、刷新 HUD。封锁态下枪的请求回落为剑。</summary>
        public void Equip(WeaponKind kind, string source = "切换")
        {
            if (IsSwitching) return;
            if ((int)kind == 1) kind = WeaponKind.Rifle; // 兼容旧场景枪位
            bool isFirearm = kind == WeaponKind.Rifle;
            if (isFirearm && Progression.Level<10)
            {
                BlockedSwitches++;
                LastBlockedSource = source;
                Debug.Log("[Weapon] 枪械未解锁 · 已忽略「" + source + "」（达到 10 级后解锁）");
                if (Time.time - _lastToastTime > 2.5f)
                {
                    _lastToastTime = Time.time;
                    LootToast.Show("枪械在 10 级开放");
                }
                kind = WeaponKind.Sword;
                source = source + "→回落剑";
            }
            EnsureRifle();
            if (_equipped && kind != Current)
            {
                IsSwitching = true;
                _switchElapsed = 0f;
                _swapped = false;
                _pendingWeapon = kind;
                _pendingSource = source;
                return;
            }
            ApplyEquipment(kind, source);
        }

        void ApplyEquipment(WeaponKind kind, string source)
        {
            _equipped = true;
            Current = kind;
            SwitchCount++;
            LastSwitchSource = source;

            if (sword != null) sword.SetActiveState(kind == WeaponKind.Sword);
            if (rifle != null) rifle.SetActiveState(kind == WeaponKind.Rifle);
            var animationRig = GetComponent<PlayerAnimRig>();
            if (animationRig != null) animationRig.SetSwordVisible(kind == WeaponKind.Sword);

            if (hud != null)
            {
                hud.SetWeapon(kind, this, sword, rifle);
                hud.SetHintText(gunUnlocked ? "1 长剑 · 2 步枪 · Q 切换 · T 视角" : "按住左键连续挥刀");
            }

            var audio = AudioDirector.Instance;
            if (audio != null) audio.Play(SfxId.WeaponSwitch, 0.55f, kind == WeaponKind.Sword ? 1.06f : 0.94f);
        }

        void OnDisable()
        {
            IsSwitching = false;
        }
    }
}
