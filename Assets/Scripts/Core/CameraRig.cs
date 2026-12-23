using UnityEngine;

namespace WarHeroes
{
    /// <summary>横版跟随相机，带边界钳制与屏幕震动。</summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I;

        public Camera cam;
        public PlayerController target;

        private float minX = -1000f, maxX = 1000f, minY = -1000f, maxY = 1000f;
        private Vector3 smoothVel;
        private float shakeAmount;
        private Vector3 extraOffset;

        public void Init()
        {
            I = this;
            var go = new GameObject("Main Camera");
            go.transform.SetParent(transform, false);
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(9, 14, 22, 255);
            cam.nearClipPlane = -60f;
            cam.farClipPlane = 60f;
            go.transform.position = new Vector3(0f, 6f, -20f);
            go.AddComponent<AudioListener>();
        }

        public void SetBounds(float x0, float y0, float x1, float y1)
        {
            minX = x0; minY = y0; maxX = x1; maxY = y1;
        }

        public void SetTarget(PlayerController t)
        {
            target = t;
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.position = Clamp(Desired());
        }

        private Vector3 Desired()
        {
            if (target == null) return transform.position;
            float look = target.Facing * 1.6f;
            return new Vector3(target.transform.position.x + look, target.transform.position.y + 1.5f, -20f);
        }

        private Vector3 Clamp(Vector3 p)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            float loX = minX + halfW, hiX = maxX - halfW;
            float loY = minY + halfH, hiY = maxY - halfH;
            if (loX > hiX) p.x = (minX + maxX) * 0.5f;
            else p.x = Mathf.Clamp(p.x, loX, hiX);
            if (loY > hiY) p.y = (minY + maxY) * 0.5f;
            else p.y = Mathf.Clamp(p.y, loY, hiY);
            p.z = -20f;
            return p;
        }

        public void Shake(float amount)
        {
            if (SaveSystem.Data != null && !SaveSystem.Data.screenShake) return;
            shakeAmount = Mathf.Max(shakeAmount, amount);
        }

        void LateUpdate()
        {
            if (cam == null) return;
            if (target != null)
            {
                Vector3 want = Clamp(Desired());
                transform.position = Vector3.SmoothDamp(transform.position, want, ref smoothVel, 0.16f,
                    Mathf.Infinity, Time.unscaledDeltaTime);
            }
            if (shakeAmount > 0.001f)
            {
                shakeAmount = Mathf.MoveTowards(shakeAmount, 0f, Time.unscaledDeltaTime * 1.8f);
                extraOffset = new Vector3(Random.Range(-shakeAmount, shakeAmount),
                    Random.Range(-shakeAmount, shakeAmount), 0f);
            }
            else extraOffset = Vector3.zero;

            cam.transform.position = transform.position + extraOffset;
        }

        public void SetTheme(int theme)
        {
            Color bg;
            switch (theme)
            {
                case 1: bg = new Color32(18, 13, 34, 255); break;
                case 2: bg = new Color32(26, 14, 10, 255); break;
                case 3: bg = new Color32(8, 16, 26, 255); break;
                case 4: bg = new Color32(16, 8, 20, 255); break;
                default: bg = new Color32(9, 14, 22, 255); break;
            }
            cam.backgroundColor = bg;
        }
    }
}