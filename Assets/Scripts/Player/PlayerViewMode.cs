using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using MedusaHorror.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace MedusaHorror.Player
{
    public static class PlayerViewMode
    {
        static bool _thirdPerson;
        /// <summary>等级决定第三人称权限，训练记录不参与判断。</summary>
        public static bool ThirdPersonAllowed => Progression.Level >= 10;
        public static bool IsFirstPerson => !ThirdPersonAllowed || !_thirdPerson;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _thirdPerson = false; }
        public static void ResetForScene() { _thirdPerson = ThirdPersonAllowed && SaveSystem.Data.preferThirdPerson; }
        public static void RequireFirstPerson() { _thirdPerson = false; }
        /// <summary>切换视角保留当前装备。输入被阻止、场景加载或武器切换期间拒绝请求。</summary>
        public static bool Toggle(WeaponLoadout loadout)
        {
            if (InputReader.blocked || SceneLoader.IsLoading || (loadout != null && loadout.IsSwitching)) return false;
            if (!ThirdPersonAllowed)
            {
                LootToast.Show("达到 10 级后可按 T 切换视角"); return false;
            }
            _thirdPerson = !_thirdPerson; SaveSystem.Data.preferThirdPerson = _thirdPerson;

            return true;
        }
        public static bool TogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.T);
#endif
        }
    }
}
