using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MedusaHorror.Player
{
    /// <summary>播放项目自制的关键帧片段。只驱动独立握点，不与全身 Animator 争写骨骼。</summary>
    public sealed class FirstPersonMotion : System.IDisposable
    {
        public static readonly string[] ClipNames = { "SwordIdle", "SwordWalk", "SwordRun", "SlashRight", "SlashLeft", "SlashDown", "SwordStow", "SwordDraw", "GunHold", "GunStow", "GunDraw", "RecoverRight", "RecoverLeft", "RecoverDown" };
        public Transform Root { get; private set; }
        public Transform Right { get; private set; }
        public Transform Left { get; private set; }
        public string CurrentClip { get; private set; }
        public bool Ready => _graph.IsValid();
        readonly MeleeWeapon _melee;
        readonly WeaponLoadout _loadout;
        readonly CharacterController _controller;
        readonly ThirdPersonController _movement;
        float _cycle, _moving, _running;
        public float SupportSwing => Mathf.Sin(_cycle * (2f * Mathf.PI) - .45f) * _moving * (.55f + .45f * _running);
        PlayableGraph _graph;
        AnimationMixerPlayable _mixer;
        readonly AnimationClipPlayable[] _players = new AnimationClipPlayable[14];
        readonly float[] _weights = new float[14];
        float _clock;

        bool _initial = true;

        public FirstPersonMotion(Transform parent, MeleeWeapon melee, WeaponLoadout loadout)
        {
            _melee = melee; _loadout = loadout;
            _controller = parent.GetComponent<CharacterController>(); _movement = parent.GetComponent<ThirdPersonController>();
            Root = new GameObject("FirstPersonKeyframeRig").transform; Root.SetParent(parent, false);
            Right = new GameObject("RightGrip").transform; Right.SetParent(Root, false);
            Left = new GameObject("LeftGrip").transform; Left.SetParent(Root, false);
            var clips = new AnimationClip[ClipNames.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i] = Resources.Load<AnimationClip>("FirstPersonMotion/" + ClipNames[i]);
                if (clips[i] == null) { Debug.LogError("缺少第一人称关键帧片段：" + ClipNames[i]); return; }
            }
            var animator = Root.gameObject.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.applyRootMotion = false;
            _graph = PlayableGraph.Create("FirstPersonAuthoredMotion");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _mixer = AnimationMixerPlayable.Create(_graph, clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                _players[i] = AnimationClipPlayable.Create(_graph, clips[i]);
                _players[i].SetSpeed(0); _graph.Connect(_players[i], 0, _mixer, i);
            }
            var output = AnimationPlayableOutput.Create(_graph, "GripAnimation", animator);
            output.SetSourcePlayable(_mixer); _graph.Play();
        }

        public void Evaluate(Camera camera, float dt)
        {
            if (!Ready) return;
            Root.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
            _clock += dt;
            // 两手共用步态周期。以落地后的实际速度混合，撞墙、减速和松键不会突变握姿。
            float speed = _controller && _controller.enabled && _controller.isGrounded
                ? Vector3.ProjectOnPlane(_controller.velocity, Vector3.up).magnitude : 0f;
            float walk = _movement ? _movement.walkSpeed : 1.25f;
            float run = _movement ? _movement.runSpeed : 2.6f;
            float pace = Mathf.InverseLerp(walk, run, speed);
            float blend = 1f - Mathf.Exp(-10f * dt);
            _moving = Mathf.Lerp(_moving, Mathf.InverseLerp(.08f, walk * .75f, speed), blend);
            _running = Mathf.Lerp(_running, pace, blend);
            float stride = Mathf.Lerp(.46f, .28f, _running);
            _cycle = Mathf.Repeat(_cycle + dt * _moving / (2f * stride), 1f);
            int selected = 0;
            float phase = 0;
            if (_loadout.IsSwitching)
            {
                selected = _loadout.Current == WeaponKind.Sword ? (_loadout.SwitchHasSwapped ? 7 : 6) : (_loadout.SwitchHasSwapped ? 10 : 9);
                phase = _loadout.SwitchHasSwapped ? (_loadout.SwitchElapsed - 0.7f) / 0.9f : _loadout.SwitchElapsed / 0.7f;
            }
            else if (_loadout.Current != WeaponKind.Sword) selected = 8;
            else
            {
                int step = Mathf.Clamp(_melee.LastComboStep, 0, 2);
                float duration = _melee.ActiveSwingDuration;
                float elapsed = Time.time - _melee.LastSwingTime;
#if UNITY_EDITOR || MARVIS_DEBUG
                if (MeleeWeapon.debugHoldPhase >= 0 && _melee.SwingCount > 0)
                    elapsed = Mathf.Clamp01(MeleeWeapon.debugHoldPhase) * duration;
#endif
                if (_melee.SwingCount > 0 && elapsed < duration)
                { selected = 3 + step; phase = elapsed / Mathf.Max(0.05f, duration); }
                else if (_melee.IsRecovering) { selected = 11 + step; phase = _melee.Recovery01; }
                else if (_moving > .12f) selected = _running > .5f ? 2 : 1;
            }
            CurrentClip = ClipNames[selected];


            // 保留走姿的一部分，减小跑姿原片约 36 度的腕部俯仰变化。
            float locomotion = selected < 3 ? 1f : selected >= 11
                ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, .85f, phase)) : 0f;
            float runWeight = .48f * _running;
            float total = 0;
            for (int i = 0; i < _players.Length; i++)
            {
                if (i >= 3 && i != 8 && i == selected)
                    _players[i].SetTime(Mathf.Clamp01(phase) * _players[i].GetAnimationClip().length);
                else if (i < 3 || i == 8)
                {
                    float length = _players[i].GetAnimationClip().length;
                    _players[i].SetTime(i == 1 || i == 2 ? _cycle * length : _clock % Mathf.Max(length, 0.01f));
                }
                // 攻击与回收保留短暂混合，换武器在最低点切换握姿。
                // 进入收招后提前融合步态，避免后摇结束时腕部弹回。
                float target = i == 0 ? locomotion * (1f - _moving)
                    : i == 1 ? locomotion * _moving * (1f - runWeight)
                    : i == 2 ? locomotion * _moving * runWeight
                    : i == selected ? 1f - locomotion : 0f;
                bool swap=_loadout.IsSwitching && _loadout.SwitchHasSwapped && _loadout.SwitchElapsed<.7f+dt;
                float rate=selected>=3 && selected<=5?32f:14f;
                _weights[i]=_initial || swap?target:Mathf.MoveTowards(_weights[i],target,dt*rate);
                total += _weights[i];
            }
            for (int i = 0; i < _players.Length; i++) _mixer.SetInputWeight(i, _weights[i] / Mathf.Max(0.001f, total));
            _graph.Evaluate(0); _initial = false;
        }
        public void Dispose()
        {
            if (_graph.IsValid()) _graph.Destroy();
            if (Root != null) Object.Destroy(Root.gameObject);
        }
    }
}
