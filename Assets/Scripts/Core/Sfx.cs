using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarHeroes
{
    /// <summary>运行时合成的音效（不依赖外部音频文件）。</summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;

        private const int Rate = 44100;
        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private AudioSource src;
        private AudioSource lowSrc;

        public static float Master = 0.8f;

        void Awake()
        {
            I = this;
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            lowSrc = gameObject.AddComponent<AudioSource>();
            lowSrc.playOnAwake = false;
            lowSrc.spatialBlend = 0f;
            lowSrc.volume = 0.55f;
            BuildAll();
        }

        private static AudioClip Make(string key, float dur, Func<float, float> gen)
        {
            AudioClip c;
            if (clips.TryGetValue(key, out c) && c != null) return c;
            int n = Mathf.Max(16, Mathf.CeilToInt(Rate * dur));
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                data[i] = Mathf.Clamp(gen(t), -1f, 1f);
            }
            c = AudioClip.Create(key, n, 1, Rate, false);
            c.SetData(data, 0);
            clips[key] = c;
            return c;
        }

        private static float Noise(System.Random r)
        {
            return (float)(r.NextDouble() * 2.0 - 1.0);
        }

        private void BuildAll()
        {
            var rnd = new System.Random(1234);

            Make("shoot", 0.12f, t =>
            {
                float env = Mathf.Exp(-t * 42f);
                float f = Mathf.Lerp(1100f, 320f, Mathf.Clamp01(t / 0.08f));
                float sq = Mathf.Sin(2f * Mathf.PI * f * t) > 0f ? 0.55f : -0.55f;
                return (sq * 0.7f + Noise(rnd) * 0.35f) * env;
            });
            Make("rifle", 0.08f, t =>
            {
                float env = Mathf.Exp(-t * 60f);
                return (Noise(rnd) * 0.55f + Mathf.Sin(2f * Mathf.PI * 420f * t) * 0.3f) * env;
            });
            Make("shotgun", 0.24f, t =>
            {
                float env = Mathf.Exp(-t * 16f);
                return (Noise(rnd) * 0.75f + Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.35f) * env;
            });
            Make("grenade", 0.16f, t =>
            {
                float env = Mathf.Exp(-t * 22f);
                return (Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.5f + Noise(rnd) * 0.4f) * env;
            });
            Make("explode", 0.65f, t =>
            {
                float env = Mathf.Exp(-t * 6.5f);
                float low = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.5f;
                return (Noise(rnd) * 0.7f + low) * env;
            });
            Make("hit", 0.07f, t =>
            {
                float env = Mathf.Exp(-t * 55f);
                return Mathf.Sin(2f * Mathf.PI * 1500f * t) * 0.4f * env;
            });
            Make("enemydie", 0.34f, t =>
            {
                float f = Mathf.Lerp(560f, 90f, Mathf.Clamp01(t / 0.3f));
                float env = Mathf.Exp(-t * 9f);
                return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.45f + Noise(rnd) * 0.2f) * env;
            });
            Make("jump", 0.16f, t =>
            {
                float f = Mathf.Lerp(280f, 700f, Mathf.Clamp01(t / 0.14f));
                return Mathf.Sin(2f * Mathf.PI * f * t) * 0.3f * Mathf.Exp(-t * 14f);
            });
            Make("pickup", 0.3f, t =>
            {
                float f = t < 0.12f ? 660f : 990f;
                float env = Mathf.Exp(-t * 7f);
                return Mathf.Sin(2f * Mathf.PI * f * t) * 0.3f * env;
            });
            Make("reload", 0.22f, t =>
            {
                float a = Mathf.Exp(-t * 60f) * Noise(rnd) * 0.4f;
                float b = t > 0.1f ? Mathf.Exp(-(t - 0.1f) * 50f) * Noise(rnd) * 0.35f : 0f;
                return a + b;
            });
            Make("ui", 0.06f, t => Mathf.Sin(2f * Mathf.PI * 840f * t) * 0.22f * Mathf.Exp(-t * 40f));
            Make("hurt", 0.25f, t =>
            {
                float f = Mathf.Lerp(300f, 120f, Mathf.Clamp01(t / 0.22f));
                float saw = (t * f) % 1f * 2f - 1f;
                return saw * 0.35f * Mathf.Exp(-t * 9f);
            });
            Make("alarm", 0.9f, t =>
            {
                float f = t < 0.28f ? 520f : (t < 0.56f ? 390f : 520f);
                float env = 0.22f * Mathf.Clamp01(1f - t / 0.9f);
                return Mathf.Sin(2f * Mathf.PI * f * t) * env;
            });
        }

        public static void Play(string key, float volume = 1f)
        {
            if (I == null || I.src == null) return;
            AudioClip c;
            if (clips.TryGetValue(key, out c) && c != null)
                I.src.PlayOneShot(c, Mathf.Clamp01(volume * Master));
        }

        public static void PlayLow(string key, float volume = 1f)
        {
            if (I == null || I.lowSrc == null) return;
            AudioClip c;
            if (clips.TryGetValue(key, out c) && c != null)
                I.lowSrc.PlayOneShot(c, Mathf.Clamp01(volume * Master));
        }

        public static void Shoot(string weapon)
        {
            switch (weapon)
            {
                case "rifle": Play("rifle", 0.7f); break;
                case "shotgun": Play("shotgun", 0.9f); break;
                case "grenade": Play("grenade", 0.9f); break;
                default: Play("shoot", 0.85f); break;
            }
        }

        public static void PlayExplode() { Play("explode", 0.9f); }
        public static void PlayHit() { PlayLow("hit", 0.55f); }
        public static void PlayEnemyDie() { PlayLow("enemydie", 0.6f); }
        public static void PlayJump() { PlayLow("jump", 0.5f); }
        public static void PlayPickup() { Play("pickup", 0.8f); }
        public static void PlayReload() { PlayLow("reload", 0.7f); }
        public static void PlayUi() { Play("ui", 0.7f); }
        public static void PlayHurt() { Play("hurt", 0.8f); }
        public static void PlayAlarm() { PlayLow("alarm", 0.5f); }
    }
}