using System.Collections.Generic;
using UnityEngine;

namespace WarHeroes
{
    /// <summary>轻量粒子与屏幕特效（不依赖 ParticleSystem）。</summary>
    public class Fx : MonoBehaviour
    {
        public static Fx I;

        private class Particle
        {
            public SpriteRenderer sr;
            public Vector2 vel;
            public float life, maxLife;
            public float drag, gravity;
            public float scaleFrom, scaleTo;
            public Color color;
            public bool expandOnly;
        }

        private readonly List<Particle> active = new List<Particle>();
        private readonly List<Particle> pool = new List<Particle>();
        private Transform root;

        void Awake()
        {
            I = this;
            var go = new GameObject("FxRoot");
            go.transform.SetParent(transform, false);
            root = go.transform;
        }

        private Particle Fetch()
        {
            Particle p;
            if (pool.Count > 0)
            {
                p = pool[pool.Count - 1];
                pool.RemoveAt(pool.Count - 1);
                p.sr.gameObject.SetActive(true);
            }
            else
            {
                var go = new GameObject("p");
                go.transform.SetParent(root, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = Order.Fx;
                p = new Particle();
                p.sr = sr;
            }
            active.Add(p);
            return p;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var p = active[i];
                p.life -= dt;
                if (p.life <= 0f)
                {
                    p.sr.gameObject.SetActive(false);
                    active.RemoveAt(i);
                    pool.Add(p);
                    continue;
                }
                float t = 1f - p.life / p.maxLife;
                if (!p.expandOnly)
                {
                    p.vel += new Vector2(0f, -p.gravity * dt);
                    p.vel *= Mathf.Clamp01(1f - p.drag * dt);
                    p.sr.transform.position += (Vector3)(p.vel * dt);
                }
                float sc = Mathf.Lerp(p.scaleFrom, p.scaleTo, t);
                p.sr.transform.localScale = new Vector3(sc, sc, 1f);
                Color c = p.color;
                c.a = p.color.a * (1f - t);
                p.sr.color = c;
            }
        }

        private void Emit(Vector2 pos, Vector2 vel, Color c, float life, float from, float to, float size,
            float drag, float gravity, bool expandOnly)
        {
            var p = Fetch();
            p.sr.sprite = ProcArt.Circle(8, Color.white);
            p.sr.color = c;
            p.sr.transform.position = pos;
            p.vel = vel;
            p.life = life;
            p.maxLife = life;
            p.scaleFrom = size * from;
            p.scaleTo = size * to;
            p.color = c;
            p.drag = drag;
            p.gravity = gravity;
            p.expandOnly = expandOnly;
            p.sr.transform.localScale = new Vector3(p.scaleFrom, p.scaleFrom, 1f);
        }

        public static void Burst(Vector2 pos, Color c, int count, float speed, float life = 0.45f, float size = 0.28f)
        {
            if (I == null) return;
            for (int i = 0; i < count; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float sp = speed * Random.Range(0.45f, 1.15f);
                Vector2 v = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp;
                I.Emit(pos, v, c, life * Random.Range(0.7f, 1.25f), 1f, 0.1f, size, 2.2f, 9f, false);
            }
        }

        public static void Directional(Vector2 pos, Vector2 dir, Color c, int count, float speed)
        {
            if (I == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector2 v = dir * speed * Random.Range(0.4f, 1f)
                            + new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * speed * 0.5f;
                I.Emit(pos, v, c, Random.Range(0.14f, 0.32f), 1f, 0.15f, 0.2f, 3f, 7f, false);
            }
        }

        public static void Ring(Vector2 pos, float radius, Color c, float life = 0.32f)
        {
            if (I == null) return;
            var p = I.Fetch();
            p.sr.sprite = ProcArt.Ring(64);
            p.sr.color = c;
            p.sr.transform.position = pos;
            p.vel = Vector2.zero;
            p.life = life;
            p.maxLife = life;
            p.scaleFrom = 0.12f;
            p.scaleTo = radius * 2f;
            p.color = c;
            p.drag = 0f;
            p.gravity = 0f;
            p.expandOnly = true;
            p.sr.sortingOrder = Order.Fx + 1;
        }

        public static void Flash(Vector2 pos, float radius, Color c)
        {
            if (I == null) return;
            var p = I.Fetch();
            p.sr.sprite = ProcArt.Glow(64);
            p.sr.color = new Color(c.r, c.g, c.b, 0.9f);
            p.sr.transform.position = pos;
            p.vel = Vector2.zero;
            p.life = 0.18f;
            p.maxLife = 0.18f;
            p.scaleFrom = radius * 0.6f;
            p.scaleTo = radius * 1.9f;
            p.color = new Color(c.r, c.g, c.b, 0.9f);
            p.drag = 0f;
            p.gravity = 0f;
            p.expandOnly = true;
            p.sr.sortingOrder = Order.Fx - 1;
        }

        public static void Explosion(Vector2 pos, float radius, Color core, Color edge)
        {
            if (I == null) return;
            Ring(pos, radius, new Color(1f, 1f, 1f, 0.85f), 0.3f);
            Flash(pos, radius, edge);
            Burst(pos, core, 16, radius * 5f, 0.5f, 0.36f);
            Burst(pos, edge, 10, radius * 3.2f, 0.65f, 0.28f);
            if (CameraRig.I != null) CameraRig.I.Shake(Mathf.Clamp(radius * 0.28f, 0.12f, 0.6f));
            Sfx.PlayExplode();
        }

        public static void Impact(Vector2 pos, Color c)
        {
            Burst(pos, c, 5, 5f, 0.25f, 0.18f);
        }

        public static void Muzzle(Vector2 pos, Vector2 dir)
        {
            if (I == null) return;
            Directional(pos, dir, new Color(1f, 0.85f, 0.45f, 1f), 4, 7f);
            Flash(pos, 0.9f, new Color(1f, 0.8f, 0.4f, 1f));
        }
    }
}