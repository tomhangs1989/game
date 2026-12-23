using System.Collections.Generic;
using UnityEngine;

namespace WarHeroes
{
    /// <summary>多层视差背景，全部由程序化贴图平铺而成。</summary>
    public class Background : MonoBehaviour
    {
        private class Layer
        {
            public Transform t;
            public Vector3 basePos;
            public float px, py;
        }

        private readonly List<Layer> layers = new List<Layer>();
        private Camera cam;
        private Vector3 center;

        public void Setup(int theme, float width, float height)
        {
            cam = CameraRig.I != null ? CameraRig.I.cam : Camera.main;
            center = new Vector3(width * 0.5f, height * 0.5f, 0f);

            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
            layers.Clear();

            Color bg, farBody, nearBody;
            Sprite farSprite, nearSprite;
            bool stars = false, grid = false;

            switch (theme)
            {
                case 1:
                    bg = new Color32(18, 13, 34, 255);
                    farBody = new Color32(28, 20, 46, 255);
                    nearBody = new Color32(18, 13, 30, 255);
                    farSprite = ProcArt.Skyline(11, Color.white, 150);
                    nearSprite = ProcArt.Skyline(23, Color.white, 210);
                    stars = true;
                    break;
                case 2:
                    bg = new Color32(26, 14, 10, 255);
                    farBody = new Color32(48, 26, 14, 255);
                    nearBody = new Color32(30, 16, 9, 255);
                    farSprite = ProcArt.Skyline(31, Color.white, 160);
                    nearSprite = ProcArt.Skyline(47, Color.white, 220);
                    break;
                case 3:
                    bg = new Color32(8, 16, 26, 255);
                    farBody = new Color32(13, 32, 46, 255);
                    nearBody = new Color32(8, 20, 30, 255);
                    farSprite = ProcArt.Skyline(59, Color.white, 180);
                    nearSprite = ProcArt.Skyline(67, Color.white, 240);
                    stars = true;
                    grid = true;
                    break;
                case 4:
                    bg = new Color32(16, 8, 20, 255);
                    farBody = new Color32(38, 13, 44, 255);
                    nearBody = new Color32(24, 8, 30, 255);
                    farSprite = ProcArt.Skyline(73, Color.white, 170);
                    nearSprite = ProcArt.Skyline(89, Color.white, 230);
                    stars = true;
                    grid = true;
                    break;
                default:
                    bg = new Color32(9, 14, 22, 255);
                    farBody = new Color32(18, 28, 40, 255);
                    nearBody = new Color32(11, 17, 26, 255);
                    farSprite = ProcArt.Skyline(3, Color.white, 150);
                    nearSprite = ProcArt.Skyline(7, Color.white, 210);
                    stars = true;
                    break;
            }

            var sky = ProcArt.Spawn("Sky", ProcArt.White, new Vector3(width * 0.5f, height * 0.5f, 0f),
                Order.BgFar - 20, transform);
            sky.transform.localScale = new Vector3(width * 3f, height * 3f, 1f);
            sky.color = bg;

            if (stars)
            {
                AddLayer("Stars", ProcArt.Stars(), new Color(1f, 1f, 1f, 0.85f), Order.BgFar - 10, 0.06f, 0.03f,
                    width * 2.2f, height * 1.6f, new Vector3(width * 0.5f, height * 0.62f, 0f));
            }

            AddLayer("Far", farSprite, farBody, Order.BgFar, 0.20f, 0.10f, width * 2.2f + 40f, 6f,
                new Vector3(width * 0.5f, 4.4f, 0f));

            AddLayer("Near", nearSprite, nearBody, Order.BgMid, 0.42f, 0.20f, width * 2.2f + 40f, 8f,
                new Vector3(width * 0.5f, 4.6f, 0f));

            if (grid)
            {
                AddLayer("Grid", ProcArt.Grid(), new Color(0.35f, 0.85f, 1f, 0.28f), Order.BgNear, 0.55f, 0.35f,
                    width * 2.2f, height * 1.5f, new Vector3(width * 0.5f, height * 0.55f, 0f));
            }
        }

        private void AddLayer(string name, Sprite sprite, Color color, int order, float px, float py, float w, float h,
            Vector3 basePos)
        {
            var sr = ProcArt.Spawn(name, sprite, basePos, order, transform);
            sr.color = color;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(w, h);
            var layer = new Layer();
            layer.t = sr.transform;
            layer.basePos = basePos;
            layer.px = px;
            layer.py = py;
            layers.Add(layer);
        }

        void LateUpdate()
        {
            if (cam == null) return;
            Vector3 camPos = cam.transform.position;
            for (int i = 0; i < layers.Count; i++)
            {
                var l = layers[i];
                float dx = (camPos.x - center.x) * l.px;
                float dy = (camPos.y - center.y) * l.py;
                l.t.position = new Vector3(l.basePos.x + dx, l.basePos.y + dy, 0f);
            }
        }
    }
}