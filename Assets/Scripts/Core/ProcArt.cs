using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarHeroes
{
    /// <summary>
    /// 程序化美术：全部贴图在运行时生成，工程不依赖任何外部图片资源。
    /// </summary>
    public static class ProcArt
    {
        public const float PPU = 32f;

        public static readonly Color MetalDark = new Color32(24, 33, 44, 255);
        public static readonly Color Metal = new Color32(46, 62, 80, 255);
        public static readonly Color MetalLight = new Color32(86, 108, 130, 255);
        public static readonly Color Cyan = new Color32(60, 226, 255, 255);
        public static readonly Color CyanDim = new Color32(30, 120, 148, 255);
        public static readonly Color Red = new Color32(255, 74, 74, 255);
        public static readonly Color Orange = new Color32(255, 150, 56, 255);
        public static readonly Color Bone = new Color32(226, 236, 248, 255);
        public static readonly Color Violet = new Color32(168, 108, 255, 255);

        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        private static Sprite Get(string key, Func<Sprite> make)
        {
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            s = make();
            cache[key] = s;
            return s;
        }

        // ---------------------------------------------------------------- 基础工具

        private static Texture2D NewTex(int w, int h, bool smooth = false)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        private static void Fill(Texture2D t, int x, int y, int w, int h, Color c)
        {
            for (int i = x; i < x + w; i++)
            {
                if (i < 0 || i >= t.width) continue;
                for (int j = y; j < y + h; j++)
                {
                    if (j < 0 || j >= t.height) continue;
                    t.SetPixel(i, j, c);
                }
            }
        }

        private static void Ellipse(Texture2D t, int cx, int cy, int rx, int ry, Color c)
        {
            for (int i = -rx; i <= rx; i++)
            {
                for (int j = -ry; j <= ry; j++)
                {
                    float d = (float)(i * i) / (rx * rx) + (float)(j * j) / (ry * ry);
                    if (d <= 1f)
                    {
                        int x = cx + i, y = cy + j;
                        if (x >= 0 && x < t.width && y >= 0 && y < t.height) t.SetPixel(x, y, c);
                    }
                }
            }
        }

        private static void Gradient(Texture2D t, int x, int y, int w, int h, Color top, Color bottom)
        {
            for (int j = 0; j < h; j++)
            {
                Color c = Color.Lerp(bottom, top, (float)j / Mathf.Max(1, h - 1));
                Fill(t, x, y + j, w, 1, c);
            }
        }

        private static Sprite Fin(Texture2D t)
        {
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f),
                PPU, 0, SpriteMeshType.FullRect);
        }

        private static Sprite FinSliced(Texture2D t, int border)
        {
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        // ---------------------------------------------------------------- 通用精灵

        public static Sprite White
        {
            get
            {
                return Get("white", delegate
                {
                    var t = NewTex(4, 4);
                    Fill(t, 0, 0, 4, 4, Color.white);
                    return Fin(t);
                });
            }
        }

        public static Sprite Solid(Color c)
        {
            string k = "solid" + ColorKey(c);
            return Get(k, delegate
            {
                var t = NewTex(8, 8);
                Fill(t, 0, 0, 8, 8, c);
                return Fin(t);
            });
        }

        public static Sprite Circle(int d, Color c)
        {
            string k = "circle" + d + ColorKey(c);
            return Get(k, delegate
            {
                var t = NewTex(d, d, true);
                Ellipse(t, d / 2, d / 2, d / 2 - 1, d / 2 - 1, c);
                return Fin(t);
            });
        }

        public static Sprite Glow(int d)
        {
            string k = "glow" + d;
            return Get(k, delegate
            {
                var t = NewTex(d, d, true);
                float r = d * 0.5f;
                for (int i = 0; i < d; i++)
                {
                    for (int j = 0; j < d; j++)
                    {
                        float dx = i - r, dy = j - r;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy) / r;
                        float a = Mathf.Clamp01(1f - dist);
                        t.SetPixel(i, j, new Color(1f, 1f, 1f, a * a));
                    }
                }
                return Fin(t);
            });
        }

        public static Sprite Ring(int d)
        {
            string k = "ring" + d;
            return Get(k, delegate
            {
                var t = NewTex(d, d, true);
                float r = d * 0.5f;
                for (int i = 0; i < d; i++)
                {
                    for (int j = 0; j < d; j++)
                    {
                        float dx = i - r, dy = j - r;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy) / r;
                        float a = Mathf.Clamp01(1f - Mathf.Abs(dist - 0.82f) * 9f);
                        t.SetPixel(i, j, new Color(1f, 1f, 1f, a));
                    }
                }
                return Fin(t);
            });
        }

        public static Sprite UiBox(int radius)
        {
            string k = "uibox" + radius;
            return Get(k, delegate
            {
                int size = radius * 2 + 8;
                var t = NewTex(size, size, true);
                for (int i = 0; i < size; i++)
                {
                    for (int j = 0; j < size; j++)
                    {
                        float x = Mathf.Min(i, size - 1 - i);
                        float y = Mathf.Min(j, size - 1 - j);
                        bool inside;
                        if (x >= radius || y >= radius) inside = x >= 0 && y >= 0;
                        else
                        {
                            float dx = radius - x, dy = radius - y;
                            inside = dx * dx + dy * dy <= radius * radius;
                        }
                        if (inside)
                        {
                            float edge = Mathf.Min(x, y);
                            Color c = edge < 1.5f ? new Color(1f, 1f, 1f, 0.95f) : new Color(1f, 1f, 1f, 0.80f);
                            t.SetPixel(i, j, c);
                        }
                    }
                }
                return FinSliced(t, radius + 2);
            });
        }

        public static Sprite Vignette()
        {
            return Get("vignette", delegate
            {
                int d = 96;
                var t = NewTex(d, d, true);
                float r = d * 0.5f;
                for (int i = 0; i < d; i++)
                {
                    for (int j = 0; j < d; j++)
                    {
                        float dx = (i - r) / r, dy = (j - r) / r;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01((dist - 0.45f) / 0.55f);
                        t.SetPixel(i, j, new Color(1f, 1f, 1f, a * a));
                    }
                }
                return Fin(t);
            });
        }

        // ---------------------------------------------------------------- 地形

        public static Sprite GroundTile()
        {
            return Get("ground", delegate
            {
                int s = 32;
                var t = NewTex(s, s);
                Gradient(t, 0, 0, s, s, new Color32(40, 52, 66, 255), new Color32(19, 25, 34, 255));
                // 砖缝
                Fill(t, 0, 15, s, 1, new Color32(12, 17, 23, 255));
                Fill(t, 15, 0, 1, 15, new Color32(12, 17, 23, 255));
                Fill(t, 7, 16, 1, 16, new Color32(12, 17, 23, 255));
                Fill(t, 24, 16, 1, 16, new Color32(12, 17, 23, 255));
                // 噪点
                var rnd = new System.Random(7);
                for (int i = 0; i < 26; i++)
                {
                    int x = rnd.Next(s), y = rnd.Next(4, s - 5);
                    t.SetPixel(x, y, new Color32(62, 79, 96, 255));
                }
                return Fin(t);
            });
        }

        /// <summary>地表亮边（铺在地面顶部的一条发光带）。</summary>
        public static Sprite GroundEdge()
        {
            return Get("groundedge", delegate
            {
                int w = 32, h = 8;
                var t = NewTex(w, h);
                Fill(t, 0, 4, w, 4, new Color32(122, 186, 214, 255));
                Fill(t, 0, 7, w, 1, new Color32(182, 240, 255, 255));
                Fill(t, 0, 0, w, 4, new Color32(28, 37, 48, 255));
                Fill(t, 0, 3, w, 1, new Color32(16, 22, 30, 255));
                return Fin(t);
            });
        }

        public static Sprite PlatTile()
        {
            return Get("plat", delegate
            {
                int w = 32, h = 12;
                var t = NewTex(w, h);
                Fill(t, 0, 0, w, h, new Color32(30, 40, 52, 255));
                Fill(t, 0, h - 3, w, 3, new Color32(96, 150, 178, 255));
                Fill(t, 0, h - 4, w, 1, new Color32(150, 214, 236, 255));
                Fill(t, 3, 2, 26, 2, new Color32(20, 27, 36, 255));
                return Fin(t);
            });
        }

        public static Sprite WallTile()
        {
            return Get("wall", delegate
            {
                int s = 32;
                var t = NewTex(s, s);
                Gradient(t, 0, 0, s, s, new Color32(33, 43, 56, 255), new Color32(15, 20, 27, 255));
                Fill(t, 0, 0, 2, s, new Color32(10, 14, 19, 255));
                Fill(t, 0, 16, s, 1, new Color32(10, 14, 19, 255));
                return Fin(t);
            });
        }

        public static Sprite Spike()
        {
            return Get("spike", delegate
            {
                int w = 32, h = 16;
                var t = NewTex(w, h);
                for (int k = 0; k < 4; k++)
                {
                    int cx = k * 8 + 4;
                    for (int y = 0; y < h; y++)
                    {
                        int half = Mathf.Max(0, (h - y) / 3);
                        Fill(t, cx - half, y, half * 2 + 1, 1, new Color32(190, 205, 220, 255));
                    }
                }
                Fill(t, 0, 0, w, 3, new Color32(90, 105, 120, 255));
                return Fin(t);
            });
        }

        // ---------------------------------------------------------------- 主角

        public static Sprite PlayerBody()
        {
            return Get("player", delegate
            {
                int w = 32, h = 48;
                var t = NewTex(w, h);
                Color dark = new Color32(30, 42, 56, 255);
                Color body = new Color32(78, 104, 130, 255);
                Color light = new Color32(138, 172, 198, 255);
                // 腿
                Fill(t, 9, 0, 6, 16, dark);
                Fill(t, 17, 0, 6, 16, dark);
                Fill(t, 9, 0, 6, 4, CyanDim);
                Fill(t, 17, 0, 6, 4, CyanDim);
                // 躯干
                Fill(t, 8, 15, 16, 21, body);
                Fill(t, 8, 32, 16, 4, light);
                Fill(t, 11, 20, 10, 8, dark);
                // 胸口能量核心
                Ellipse(t, 16, 25, 3, 3, Cyan);
                // 肩甲
                Fill(t, 3, 28, 6, 8, light);
                Fill(t, 23, 28, 6, 8, light);
                // 头
                Fill(t, 10, 36, 12, 11, dark);
                Fill(t, 10, 45, 12, 2, light);
                // 面罩
                Fill(t, 12, 40, 9, 3, Cyan);
                Fill(t, 12, 43, 9, 1, CyanDim);
                // 背包
                Fill(t, 5, 19, 3, 10, light);
                return Fin(t);
            });
        }

        public static Sprite PlayerGun()
        {
            return Get("playergun", delegate
            {
                int w = 30, h = 14;
                var t = NewTex(w, h);
                Fill(t, 1, 3, 18, 7, Metal);
                Fill(t, 1, 8, 18, 2, MetalLight);
                Fill(t, 19, 4, 8, 4, MetalDark);
                Fill(t, 26, 4, 3, 4, Cyan);
                Fill(t, 4, 1, 5, 3, MetalDark);
                return Fin(t);
            });
        }

        // ---------------------------------------------------------------- 流窜AI（抽象型）

        /// <summary>逸流杂体：暗青色翻滚的数据流，边缘飘散零碎代码。</summary>
        public static Sprite Drift()
        {
            return Get("drift", delegate
            {
                int w = 38, h = 28;
                var t = NewTex(w, h);
                Ellipse(t, 19, 14, 15, 11, new Color32(22, 74, 86, 235));
                Ellipse(t, 15, 16, 10, 8, new Color32(38, 118, 132, 255));
                Ellipse(t, 24, 11, 8, 6, new Color32(18, 62, 74, 255));
                Ellipse(t, 19, 14, 4, 3, new Color32(96, 210, 220, 255));
                var rnd = new System.Random(13);
                for (int i = 0; i < 22; i++)
                {
                    int x = rnd.Next(w), y = rnd.Next(h);
                    t.SetPixel(x, y, new Color32(120, 232, 240, (byte)rnd.Next(90, 220)));
                }
                return Fin(t);
            });
        }

        /// <summary>锁序涡团：旋转的涡状数据流，中心颜色更深。</summary>
        public static Sprite Vortex()
        {
            return Get("vortex", delegate
            {
                int d = 64;
                var t = NewTex(d, d, true);
                float r = d * 0.5f;
                for (int i = 0; i < d; i++)
                {
                    for (int j = 0; j < d; j++)
                    {
                        float dx = i - r + 0.5f, dy = j - r + 0.5f;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist > r - 1f) continue;
                        float ang = Mathf.Atan2(dy, dx);
                        float swirl = Mathf.Sin(ang * 2f + dist * 0.22f);
                        if (swirl > 0.15f)
                        {
                            float k = 1f - dist / r;
                            var c = Color.Lerp(new Color32(40, 96, 150, 120), new Color32(150, 226, 255, 220), k);
                            t.SetPixel(i, j, c);
                        }
                        else if (dist < 12f)
                        {
                            t.SetPixel(i, j, new Color32(10, 26, 40, 235));
                        }
                    }
                }
                return Fin(t);
            });
        }

        /// <summary>溯源侦流：细长的带状流光，像游动的光蛇。</summary>
        public static Sprite Tracker()
        {
            return Get("tracker", delegate
            {
                int w = 48, h = 14;
                var t = NewTex(w, h, true);
                for (int x = 0; x < w; x++)
                {
                    float k = (float)x / (w - 1);
                    float half = 1.5f + k * 3.2f;
                    var c = Color.Lerp(new Color32(60, 150, 190, 70), new Color32(190, 250, 255, 245), k);
                    for (int y = 0; y < h; y++)
                    {
                        float dy = y - (h - 1) * 0.5f;
                        if (Mathf.Abs(dy) <= half) t.SetPixel(x, y, c);
                    }
                }
                Ellipse(t, w - 5, h / 2, 3, 3, new Color32(255, 255, 255, 255));
                return Fin(t);
            });
        }

        /// <summary>歧变核絮：不断分裂合并的絮状光团，夹杂红色报错代码。</summary>
        public static Sprite Cluster()
        {
            return Get("cluster", delegate
            {
                int d = 46;
                var t = NewTex(d, d, true);
                Ellipse(t, 23, 23, 17, 15, new Color32(70, 60, 96, 210));
                Ellipse(t, 16, 27, 10, 9, new Color32(104, 88, 140, 220));
                Ellipse(t, 29, 18, 9, 8, new Color32(88, 74, 120, 220));
                Ellipse(t, 23, 23, 12, 11, new Color32(52, 44, 74, 255));
                var rnd = new System.Random(29);
                for (int i = 0; i < 26; i++)
                {
                    int x = rnd.Next(d), y = rnd.Next(d);
                    if (t.GetPixel(x, y).a < 0.35f) continue;
                    t.SetPixel(x, y, new Color32(255, 78, 84, (byte)rnd.Next(150, 255)));
                }
                return Fin(t);
            });
        }

        // ---------------------------------------------------------------- 枢卫（具象型，哑光黑金属）

        /// <summary>基础枢卫：棱角分明的机体，正面一块狭长荧光屏。</summary>
        public static Sprite Sentry()
        {
            return Get("sentry", delegate
            {
                int w = 40, h = 54;
                var t = NewTex(w, h);
                Fill(t, 10, 0, 8, 18, MetalDark);
                Fill(t, 22, 0, 8, 18, MetalDark);
                Fill(t, 8, 0, 12, 4, MetalLight);
                Fill(t, 20, 0, 12, 4, MetalLight);
                Fill(t, 6, 17, 28, 24, Metal);
                Fill(t, 6, 37, 28, 5, MetalLight);
                Fill(t, 11, 22, 18, 12, MetalDark);
                Fill(t, 1, 31, 6, 10, MetalLight);
                Fill(t, 33, 31, 6, 10, MetalLight);
                Fill(t, 12, 41, 16, 11, MetalDark);
                Fill(t, 14, 45, 12, 3, new Color32(84, 214, 255, 255));
                Fill(t, 14, 41, 12, 1, MetalLight);
                Fill(t, 31, 24, 8, 5, MetalDark);
                Fill(t, 37, 25, 2, 3, new Color32(84, 214, 255, 255));
                return Fin(t);
            });
        }

        /// <summary>枢卫壁垒：宽大方正的机体，正面可以张开数据屏障。</summary>
        public static Sprite Bulwark()
        {
            return Get("bulwark", delegate
            {
                int w = 56, h = 62;
                var t = NewTex(w, h);
                Fill(t, 8, 0, 14, 16, MetalDark);
                Fill(t, 34, 0, 14, 16, MetalDark);
                Fill(t, 4, 0, 20, 5, MetalLight);
                Fill(t, 32, 0, 20, 5, MetalLight);
                Fill(t, 2, 15, 52, 34, Metal);
                Fill(t, 2, 44, 52, 6, MetalLight);
                Fill(t, 9, 20, 38, 20, MetalDark);
                Fill(t, 14, 40, 28, 5, new Color32(84, 214, 255, 255));
                Fill(t, 2, 49, 52, 4, MetalLight);
                Fill(t, 0, 26, 5, 16, MetalLight);
                Fill(t, 51, 26, 5, 16, MetalLight);
                Fill(t, 20, 53, 16, 7, MetalDark);
                return Fin(t);
            });
        }

        /// <summary>枢卫讯炮：固定炮台式结构，机身多个发射缝。</summary>
        public static Sprite CannonBase()
        {
            return Get("cannonbase", delegate
            {
                int w = 44, h = 26;
                var t = NewTex(w, h);
                Fill(t, 4, 0, 36, 5, MetalDark);
                for (int y = 5; y < 22; y++)
                {
                    int inset = 11 - (y - 5) / 2;
                    Fill(t, inset, y, w - inset * 2, 1, y > 15 ? MetalLight : Metal);
                }
                Fill(t, 16, 15, 12, 7, MetalDark);
                Fill(t, 18, 17, 8, 2, new Color32(84, 214, 255, 255));
                Fill(t, 2, 8, 4, 7, MetalDark);
                Fill(t, 38, 8, 4, 7, MetalDark);
                return Fin(t);
            });
        }

        /// <summary>枢卫讯炮的炮管。</summary>
        public static Sprite CannonGun()
        {
            return Get("cannongun", delegate
            {
                int w = 34, h = 10;
                var t = NewTex(w, h);
                Fill(t, 0, 2, 26, 6, Metal);
                Fill(t, 0, 7, 26, 2, MetalLight);
                Fill(t, 26, 3, 8, 4, MetalDark);
                Fill(t, 26, 4, 2, 2, new Color32(84, 214, 255, 255));
                return Fin(t);
            });
        }

        /// <summary>枢卫联核：小型机体，三台由数据链相连。</summary>
        public static Sprite Linked()
        {
            return Get("linked", delegate
            {
                int w = 26, h = 24;
                var t = NewTex(w, h);
                Fill(t, 4, 0, 6, 6, MetalDark);
                Fill(t, 16, 0, 6, 6, MetalDark);
                Fill(t, 2, 5, 22, 12, Metal);
                Fill(t, 2, 15, 22, 3, MetalLight);
                Fill(t, 8, 8, 10, 5, MetalDark);
                Fill(t, 9, 10, 8, 2, new Color32(120, 230, 255, 255));
                Fill(t, 19, 11, 6, 3, MetalDark);
                Fill(t, 24, 12, 2, 1, new Color32(120, 230, 255, 255));
                return Fin(t);
            });
        }

        // ---------------------------------------------------------------- 最终 Boss

        /// <summary>元枢主核：巨大悬浮的环形数据集群，环心是空的。</summary>
        public static Sprite Core()
        {
            return Get("core", delegate
            {
                int d = 128;
                var t = NewTex(d, d, true);
                float r = d * 0.5f;
                for (int i = 0; i < d; i++)
                {
                    for (int j = 0; j < d; j++)
                    {
                        float dx = i - r + 0.5f, dy = j - r + 0.5f;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float ang = Mathf.Atan2(dy, dx);
                        float ring = Mathf.Abs(dist - 46f);
                        if (ring < 7f)
                        {
                            float band = 1f - ring / 7f;
                            float flow = 0.55f + 0.45f * Mathf.Sin(ang * 5f + dist * 0.18f);
                            var c = Color.Lerp(new Color(0.16f, 0.46f, 0.66f, 0.5f),
                                new Color(0.66f, 0.96f, 1f, 1f), band * flow);
                            c.a = Mathf.Clamp01(band * 0.95f + 0.05f);
                            t.SetPixel(i, j, c);
                        }
                        else if (dist < 34f && Mathf.Abs(Mathf.Sin(ang * 3f + dist * 0.4f)) > 0.86f)
                        {
                            t.SetPixel(i, j, new Color(0.35f, 0.8f, 1f, 0.3f * (1f - dist / 34f)));
                        }
                    }
                }
                // 环上投影的模拟画面碎块
                var rnd = new System.Random(41);
                for (int k = 0; k < 26; k++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    int x = Mathf.RoundToInt(r * 0.5f + Mathf.Cos(a) * 46f);
                    int y = Mathf.RoundToInt(r * 0.5f + Mathf.Sin(a) * 46f);
                    Fill(t, x - 1, y - 1, 3, 2, new Color(1f, 0.94f, 0.7f, 0.85f));
                }
                return Fin(t);
            });
        }

        // ---------------------------------------------------------------- 子弹与特效

        public static Sprite Bullet(Color c, int size)
        {
            string k = "bullet" + size + ColorKey(c);
            return Get(k, delegate
            {
                int d = Mathf.Max(4, size);
                var t = NewTex(d, d, true);
                Ellipse(t, d / 2, d / 2, d / 2 - 1, d / 2 - 1, new Color(1f, 1f, 1f, 1f));
                Ellipse(t, d / 2, d / 2, d / 2 - 2 > 0 ? d / 2 - 2 : 1, d / 2 - 2 > 0 ? d / 2 - 2 : 1, c);
                return Fin(t);
            });
        }

        // ---------------------------------------------------------------- 场景装饰

        public static Sprite Skyline(int seed, Color body, int height)
        {
            string k = "sky" + seed + ColorKey(body) + height;
            return Get(k, delegate
            {
                int w = 512, h = height;
                var t = NewTex(w, h);
                var rnd = new System.Random(seed);
                int x = 0;
                while (x < w)
                {
                    int bw = rnd.Next(26, 74);
                    int bh = rnd.Next(h / 3, h - 6);
                    Fill(t, x, 0, bw, bh, body);
                    // 窗
                    for (int wy = 8; wy < bh - 6; wy += 9)
                    {
                        for (int wx = 6; wx < bw - 6; wx += 9)
                        {
                            if (rnd.Next(0, 100) < 26)
                                Fill(t, x + wx, wy, 3, 4, new Color(1f, 1f, 1f, 0.18f));
                        }
                    }
                    x += bw + rnd.Next(2, 10);
                }
                return Fin(t);
            });
        }

        public static Sprite Stars()
        {
            return Get("stars", delegate
            {
                int s = 256;
                var t = NewTex(s, s);
                var rnd = new System.Random(21);
                for (int i = 0; i < 240; i++)
                {
                    int x = rnd.Next(s), y = rnd.Next(s);
                    float a = 0.25f + (float)rnd.NextDouble() * 0.7f;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                return Fin(t);
            });
        }

        public static Sprite Grid()
        {
            return Get("grid", delegate
            {
                int s = 64;
                var t = NewTex(s, s);
                Fill(t, 0, 0, s, 1, new Color(1f, 1f, 1f, 0.16f));
                Fill(t, 0, 0, 1, s, new Color(1f, 1f, 1f, 0.16f));
                return Fin(t);
            });
        }

        public static Sprite Goal()
        {
            return Get("goal", delegate
            {
                int w = 36, h = 64;
                var t = NewTex(w, h, true);
                Fill(t, 0, 0, 4, h, Cyan);
                Fill(t, w - 4, 0, 4, h, Cyan);
                Fill(t, 0, h - 4, w, 4, Cyan);
                for (int y = 0; y < h; y++)
                {
                    float a = 0.10f + 0.22f * Mathf.Abs(Mathf.Sin(y * 0.14f));
                    Fill(t, 4, y, w - 8, 1, new Color(0.23f, 0.88f, 1f, a));
                }
                return Fin(t);
            });
        }

        public static Sprite Crate()
        {
            return Get("crate", delegate
            {
                int s = 24;
                var t = NewTex(s, s);
                Fill(t, 0, 0, s, s, new Color32(196, 132, 46, 255));
                Fill(t, 2, 2, s - 4, s - 4, new Color32(226, 170, 66, 255));
                Fill(t, 2, 2, s - 4, 2, new Color32(150, 96, 30, 255));
                Fill(t, 2, s - 4, s - 4, 2, new Color32(150, 96, 30, 255));
                Fill(t, 4, 11, 16, 2, new Color32(120, 74, 22, 255));
                return Fin(t);
            });
        }

        private static string ColorKey(Color c)
        {
            return Mathf.RoundToInt(c.r * 255) + "_" + Mathf.RoundToInt(c.g * 255) + "_" +
                   Mathf.RoundToInt(c.b * 255) + "_" + Mathf.RoundToInt(c.a * 255);
        }

        /// <summary>创建一个用程序化贴图渲染的物体。</summary>
        public static SpriteRenderer Spawn(string name, Sprite sprite, Vector3 pos, int order, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }
    }
}