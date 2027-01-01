using UnityEngine;
using UnityEngine.Rendering;

namespace MedusaHorror.Player
{
    // 复用双臂动作，枪体与可拆卸弹匣分别绑定到动画骨骼。
    sealed class RifleView
    {
        const string Folder = "Assault16/";
        readonly GameObject model;
        readonly AnimationClip take;
        readonly Material[] skins;
        readonly Mesh arms;
        readonly Transform muzzle;
        readonly Transform pivot;
        readonly CharacterController motor;
        Light flash;
        float clock, shotAge = 1, walk, kick;
        int shots;


        public RifleView(Transform parent)
        {
            motor = parent.GetComponent<CharacterController>();
            var source = Resources.Load<GameObject>(Folder + "Assault16");
            foreach (var clip in Resources.LoadAll<AnimationClip>(Folder + "Assault16"))
                if (clip.name == "Take 001") take = clip;
            var load = parent.GetComponent<WeaponLoadout>();
            if (!source || !take || !load || !load.rifle || !load.rifle.gunModel) return;
            model = Object.Instantiate(source, parent, false);
            pivot = model.transform.Find("gun");
            model.name = "NovaView";
            model.transform.localScale = Vector3.one * .23f;
            var animator = model.GetComponent<Animator>();
            // Generic clips require an Animator on the sampled root in a standalone player.
            if (!animator) animator = model.AddComponent<Animator>();
            animator.enabled = false;
            var mesh = model.GetComponentInChildren<SkinnedMeshRenderer>();
            mesh.shadowCastingMode = ShadowCastingMode.Off;
            mesh.updateWhenOffscreen = true;
            arms = Object.Instantiate(mesh.sharedMesh);
            arms.subMeshCount = 1;
            mesh.sharedMesh = arms;
            skins = new[] { Skin("hands") };
            mesh.sharedMaterials = skins;
            take.SampleAnimation(model, 30f / take.frameRate);
            var body = Object.Instantiate(load.rifle.gunModel, model.transform, false);
            var socket = model.GetComponentsInChildren<Transform>();
            var anchor = System.Array.Find(socket, t => t.name == "FIRESPOT");
            var magBone = System.Array.Find(socket, t => t.name == "bone41");
            body.transform.rotation = pivot.rotation * Quaternion.Euler(0,180,0);
            body.transform.localScale = Vector3.one * (1.04f / .23f);
            muzzle = body.transform.Find("Muzzle");
            body.transform.position += anchor.position - muzzle.position;
            body.transform.SetParent(anchor, true);
            var mag = body.transform.Find("SciFiRifle/magazine");
            if (mag && magBone) mag.SetParent(magBone, true);
            foreach (var r in body.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            if (muzzle)
            {
                flash = muzzle.gameObject.AddComponent<Light>();
                flash.range = 2;
                flash.color = new Color(.15f,.85f,1f);
                flash.intensity = 0;
            }
        }

        static Material Skin(string key)
        {
            var m = new Material(Shader.Find("Standard"));
            m.mainTexture = Resources.Load<Texture2D>(Folder + key + "_D");
            m.SetFloat("_Glossiness", .18f);
            m.SetTexture("_BumpMap", Resources.Load<Texture2D>(Folder + key + "_N"));
            m.EnableKeyword("_NORMALMAP");
            return m;
        }

        public bool Draw(Camera camera, WeaponLoadout load, bool visible)
        {
            if (!model) return false;
            var gun = load.rifle;
            bool active = gun && gun.inputEnabled && load.Current == WeaponKind.Rifle;
            bool show = active && visible;
            model.SetActive(show);
            if (gun && gun.GripTarget)
            {
                var holder = gun.GripTarget;
                holder.gameObject.SetActive(active && !PlayerViewMode.IsFirstPerson);
            }
            if (!show) { shots = gun ? gun.ShotsFired : 0; return false; }
            float dt = Time.deltaTime;
            clock += dt;
            shotAge += dt;
            if (shots != gun.ShotsFired) { shots = gun.ShotsFired; shotAge = 0; }
            bool empty = gun.AmmoInMagazine == 0;
            float aim = gun.AimFraction * (1 - load.StowAmount);
            float stow = load.StowAmount;
            walk = Mathf.MoveTowards(walk, motor && motor.isGrounded && motor.velocity.sqrMagnitude > .25f ? 1 : 0, dt * 5);
            // 原包 AnimInfo 帧表，按 30 fps 采样，换弹时间由 PlayerWeapon 决定。
            float frame = 15 + Mathf.Repeat(clock * 30,49);
            if (walk > .5f) frame = 65 + Mathf.Repeat(clock * 30,29);
            if (aim > .01f) frame = aim < .98f ? 206 + 9 * aim : (walk > .5f ? 266 + Mathf.Repeat(clock * 30,29) : 216 + Mathf.Repeat(clock * 30,49));
            if (shotAge < .115f) frame = (aim > .8f ? 300 : 98) + shotAge * 30;
            if (gun.IsReloading) frame = empty ? 156 + 49 * gun.ReloadPhase : 116 + 39 * gun.ReloadPhase;
            take.SampleAnimation(model, frame / take.frameRate);
            kick = Mathf.Exp(-shotAge * 32);
            var offset = new Vector3(0, -.025f - .48f * stow, .015f - .025f * kick) + new Vector3(-.03f,.065f,.08f) * gun.ReloadGesture;
            model.transform.SetPositionAndRotation(camera.transform.TransformPoint(offset),
                camera.transform.rotation * Quaternion.Euler(0,180,0));
            if (pivot && muzzle && aim > 0 && !gun.IsReloading)
            {
                var root = model.transform;
                var delta = camera.transform.rotation * Quaternion.Euler(0,180,0) * Quaternion.Inverse(pivot.rotation);
                root.rotation = Quaternion.Slerp(root.rotation, delta * root.rotation, aim);
                var target = camera.transform.TransformPoint(0,-.063f,.704f - kick * .026f);
                root.position += (target - muzzle.position) * aim;
            }
            if (flash) flash.intensity = shotAge < .045f ? 1.2f : 0;
            return true;
        }

        public void Dispose()
        {
            if (model) Object.Destroy(model);
            if (arms) Object.Destroy(arms);
            if (skins != null) foreach (var m in skins) Object.Destroy(m);
        }
    }
}
