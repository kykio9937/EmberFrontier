using MedusaHorror.UI;
using UnityEngine;

namespace MedusaHorror.Gameplay
{
    /// <summary>跟随街区玩家的世界空间雨幕，室内清空，落点取自场景碰撞面。</summary>
    public class NeonRain : MonoBehaviour
    {
        public float areaRadius = 26f;
        public float fallHeight = 20f;
        public int rainRate = 900;
        public int splashRate = 260;
        [Range(0f, 3f)] public float crosswind = 1.15f;
        [Range(0f, 1f)] public float opacity = .48f;

        Transform _follow;
        ParticleSystem _rain, _splash;
        Material _material;
        Texture2D _profile;
        bool rainEnabled = true;
        float _budget, _nextProbe;
        bool _covered;
        Vector3 _lastProbe;
        uint _seed = 1537;

        void Start()
        {
            var player = FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
            if (!player) return;
            _follow = player.transform;
            transform.position = _follow.position;
            // 两个发射器共用柔边纹理，雨丝在伸展方向两端渐隐。
            _profile = new Texture2D(32, 32, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float u = (x - 15.5f) / 16f, v = (y - 15.5f) / 16f;
                    float alpha = Mathf.Clamp01(1f - u*u - v*v);
                    _profile.SetPixel(x, y, new Color(1, 1, 1, alpha * alpha));
                }
            _profile.Apply(true, true);
            _material = new Material(Shader.Find("Sprites/Default")) { mainTexture = _profile };
            _rain = BuildRain();
            _splash = BuildSplash();
        }

        static bool Indoor(Vector3 p)
        {
            return MapLocationResolver.InResidence(p) || MapLocationResolver.OnPlatform(p)
                || (p.z <= -127 && p.z >= -164 && p.x >= -27 && p.x <= 17 && p.y < 16)
                || (p.x < -29.25f && p.x > -34.75f && p.z > -61.5f && p.z < -54.5f && p.y < 4.2f);
        }

        void LateUpdate()
        {
            if (!_rain) return;
            if (!_follow || !rainEnabled)
            {
                if (_rain.isPlaying) ApplyRain(false);
                return;
            }
            Vector3 p = _follow.position;
            bool moved = (transform.position - p).sqrMagnitude > 100f;
            transform.position = p;
            if (moved || Time.time >= _nextProbe)
            {
                _nextProbe = Time.time + .12f;
                if (moved || (p - _lastProbe).sqrMagnitude > .04f)
                {
                    _lastProbe = p;
                    _covered = Physics.Raycast(p + Vector3.up * 1.8f, Vector3.up, fallHeight,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                }
            }
            bool show = !Indoor(p) && !ResidenceLift.Riding && !SkyportLift.Active && !_covered;
            if (moved && _rain.isPlaying) ApplyRain(false);
            if (_rain.isPlaying != show) ApplyRain(show);
            if (!show || Time.deltaTime <= 0) return;

            // 每簇四滴。限制低帧率的补发，不消耗游戏逻辑的随机序列。
            _budget = Mathf.Min(4f, _budget + splashRate * .25f * Time.deltaTime);
            while (_budget >= 1f)
            {
                _budget--;
                Vector3 origin = p + new Vector3(Spread(), 1.5f, Spread());
                if (!Physics.Raycast(origin, Vector3.down, out var hit, 8f, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) || hit.normal.y < .75f || hit.collider.attachedRigidbody
                        || hit.collider is CharacterController || Indoor(hit.point)) continue;
                var point = hit.point + hit.normal * .025f;
                if (Physics.Raycast(point, Vector3.up, fallHeight, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) continue;
                _splash.Emit(new ParticleSystem.EmitParams { position = point }, 4);
            }
        }

        float Spread()
        {
            _seed = unchecked(_seed * 1664525u + 1013904223u);
            return ((_seed >> 8) / 8388608f - 1f) * Mathf.Min(10f, areaRadius);
        }

        ParticleSystem Create(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 1f;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _material;
            renderer.maxParticleSize = .04f;
            return ps;
        }

        ParticleSystem BuildRain()
        {
            var ps = Create("RainEmitter");
            float height = Mathf.Max(5, fallHeight * .5f);
            ps.transform.localPosition = new Vector3(0, height, 0);
            var main = ps.main;
            main.startLifetime = (height + 3f) / 20f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.028f, .057f);
            main.startColor = new Color(.71f, .85f, 1f, opacity);
            main.maxParticles = Mathf.CeilToInt(rainRate * main.startLifetime.constant) + 32;
            main.prewarm = true;
            var em = ps.emission;
            em.rateOverTime = rainRate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(areaRadius * 1.45f, .2f, areaRadius * 1.45f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(crosswind * .7f, crosswind);
            vel.y = new ParticleSystem.MinMaxCurve(-25f, -20f);
            vel.z = new ParticleSystem.MinMaxCurve(.15f, .45f);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2f;
            renderer.velocityScale = .022f;
            return ps;
        }

        ParticleSystem BuildSplash()
        {
            var ps = Create("SplashEmitter");
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.1f, .18f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.032f, .066f);
            main.startColor = new Color(.78f, .9f, 1f, .55f);
            main.maxParticles = 96;
            main.gravityModifier = 1.35f;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-.6f, .6f);
            vel.y = new ParticleSystem.MinMaxCurve(1f, 1.6f);
            vel.z = new ParticleSystem.MinMaxCurve(-.6f, .6f);
            return ps;
        }

        public void SetRainEnabled(bool on)
        {
            rainEnabled = on;
            if (!on) ApplyRain(false);
        }

        void ApplyRain(bool on)
        {
            if (!_rain) return;
            _budget = 0;
            if (on)
            {
                _rain.Play();
                _splash.Play();
            }
            else
            {
                _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        void OnDisable() => ApplyRain(false);

        void OnDestroy()
        {
            if (_material) Destroy(_material);
            if (_profile) Destroy(_profile);
        }
    }
}
