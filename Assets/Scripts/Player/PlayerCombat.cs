using UnityEngine;

namespace WarHeroes
{
    /// <summary>
    /// 主角武器系统：左键射击、R 换弹、1-4 切换武器。
    /// 四把武器共用同一套「算力 → 过热 → 换弹」逻辑。
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        private const float ComputeMax = 100f;
        private const float ComputeRegen = 26f;      // 每秒回复的算力
        private const float OverheatRegen = 42f;     // 过热期间回复更快
        private const float RegenDelay = 0.45f;      // 停火多久后开始回复
        private const float OverheatTime = 2.4f;     // 过热强制冷却时长
        private const float RestartCompute = 30f;    // 冷却结束后至少恢复到该值才能再开火

        private PlayerController controller;
        private WeaponData[] weapons;
        private int[] mag;
        private int[] reserve;
        private bool[] unlocked;

        private float compute;
        private float idleTimer;
        private float overheatTimer;
        private bool chargeSuppressed;
        private float warnTimer;
        private float freeFireTimer;

        private float nextFire;
        private float reloadTimer;

        public int CurrentIndex { get; private set; }
        public bool Reloading { get; private set; }
        public bool Overheated { get; private set; }

        public float Compute { get { return compute; } }
        public float ComputeRatio { get { return Mathf.Clamp01(compute / ComputeMax); } }

        public WeaponData Current
        {
            get { return weapons != null ? weapons[CurrentIndex] : null; }
        }

        public int MagAmmo
        {
            get { return mag != null ? mag[CurrentIndex] : 0; }
        }

        public int ReserveAmmo
        {
            get { return reserve != null ? reserve[CurrentIndex] : 0; }
        }

        public bool IsUnlocked(int i)
        {
            return unlocked != null && i >= 0 && i < unlocked.Length && unlocked[i];
        }

        public void Init(PlayerController c)
        {
            controller = c;
            weapons = WeaponFactory.All();
            mag = new int[weapons.Length];
            reserve = new int[weapons.Length];
            unlocked = new bool[weapons.Length];
            unlocked[WeaponFactory.Probe] = true;
            for (int i = 0; i < weapons.Length; i++)
            {
                mag[i] = weapons[i].magSize;
                reserve[i] = weapons[i].reserveAmmo;
            }
            CurrentIndex = WeaponFactory.Probe;
            compute = ComputeMax;
            Overheated = false;
            Reloading = false;
        }

        public void ResetAmmo()
        {
            if (weapons == null) return;
            for (int i = 0; i < weapons.Length; i++)
            {
                mag[i] = weapons[i].magSize;
                if (unlocked[i]) reserve[i] = weapons[i].reserveAmmo;
            }
            Reloading = false;
            compute = ComputeMax;
            Overheated = false;
            overheatTimer = 0f;
            freeFireTimer = 0f;
        }

        public void UnlockWeapon(int index, bool switchTo)
        {
            if (weapons == null || index < 0 || index >= weapons.Length) return;
            unlocked[index] = true;
            mag[index] = weapons[index].magSize;
            reserve[index] = weapons[index].reserveAmmo;
            if (switchTo) CurrentIndex = index;
        }

        public void AddAmmo(int index, int amount)
        {
            if (reserve == null || index < 0 || index >= reserve.Length) return;
            if (reserve[index] < 0) return;
            reserve[index] += amount;
        }

        public void AddHealthAmmoAll(int amount)
        {
            for (int i = 0; i < weapons.Length; i++)
            {
                if (unlocked[i] && reserve[i] >= 0) reserve[i] += amount;
            }
        }

        /// <summary>数据干扰场：压制算力回复（由元枢主核在战斗阶段释放）。</summary>
        public void SetChargeSuppressed(bool value)
        {
            chargeSuppressed = value;
        }

        /// <summary>开火免算力窗口（断点预判）。</summary>
        public bool FreeFire { get { return freeFireTimer > 0f; } }

        public void BeginFreeFire(float duration)
        {
            freeFireTimer = Mathf.Max(freeFireTimer, duration);
        }

        /// <summary>回复算力（数据虹吸等技能）。</summary>
        public void AddCompute(float amount)
        {
            compute = Mathf.Min(ComputeMax, compute + Mathf.Max(0f, amount));
            if (Overheated && compute >= RestartCompute)
            {
                Overheated = false;
                overheatTimer = 0f;
                idleTimer = RegenDelay;
            }
        }

        void Update()
        {
            if (weapons == null || controller == null || controller.Dead) return;
            if (GameManager.I == null || !GameManager.I.InputActive) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (freeFireTimer > 0f) freeFireTimer -= dt;
            UpdateCompute(dt);

            // 切换武器
            if (InputMap.Slot1) Switch(0);
            if (InputMap.Slot2) Switch(1);
            if (InputMap.Slot3) Switch(2);
            if (InputMap.Slot4) Switch(3);

            if (InputMap.Reload) StartReload();

            if (Reloading)
            {
                reloadTimer -= dt;
                if (reloadTimer <= 0f) FinishReload();
                return;
            }

            var w = Current;
            if (w == null) return;

            bool wantFire = w.automatic ? InputMap.Fire : InputMap.FireDown;
            if (wantFire) TryFire();
        }

        private void UpdateCompute(float dt)
        {
            if (warnTimer > 0f) warnTimer -= dt;
            idleTimer += dt;

            if (Overheated)
            {
                overheatTimer -= dt;
                compute = Mathf.Min(ComputeMax, compute + OverheatRegen * dt);
                if (overheatTimer <= 0f && compute >= RestartCompute)
                {
                    Overheated = false;
                    idleTimer = RegenDelay;
                }
                return;
            }

            if (idleTimer >= RegenDelay)
            {
                float rate = ComputeRegen * (chargeSuppressed ? 0.35f : 1f);
                compute = Mathf.Min(ComputeMax, compute + rate * dt);
            }
        }

        private void Switch(int index)
        {
            if (index == CurrentIndex || !IsUnlocked(index)) return;
            CurrentIndex = index;
            Reloading = false;
            nextFire = 0f;
            Sfx.PlayUi();
        }

        private void TryFire()
        {
            var w = Current;
            if (Time.time < nextFire) return;

            if (w.finalOnly && (GameManager.I == null || !GameManager.I.FinalWeaponAllowed))
            {
                if (warnTimer <= 0f)
                {
                    warnTimer = 1.2f;
                    if (GameManager.I != null && GameManager.I.Hud != null)
                        GameManager.I.Hud.Toast("溯元刺只能在核心区域调出");
                }
                return;
            }

            if (Overheated)
            {
                if (warnTimer <= 0f)
                {
                    warnTimer = 1.2f;
                    if (GameManager.I != null && GameManager.I.Hud != null)
                        GameManager.I.Hud.Toast("算力过热 · 冷却中");
                }
                return;
            }

            if (mag[CurrentIndex] <= 0)
            {
                StartReload();
                return;
            }

            // 断点预判期间不扣算力
            float cost = freeFireTimer > 0f ? 0f : w.computeCost;

            if (compute < cost)
            {
                StartOverheat();
                return;
            }

            mag[CurrentIndex]--;
            compute = Mathf.Max(0f, compute - cost);
            idleTimer = 0f;
            nextFire = Time.time + w.fireInterval;

            Vector3 origin = controller.MuzzlePos;
            Vector2 baseDir = controller.AimDir;
            for (int i = 0; i < Mathf.Max(1, w.pellets); i++)
            {
                float ang = Random.Range(-w.spread, w.spread);
                Vector2 dir = Quaternion.Euler(0f, 0f, ang) * baseDir;
                ProjectileManager.I.Fire(origin, dir, w.bulletSpeed, w.damage, w.bulletLife, Team.Player,
                    w.bulletColor, w.bulletSize, w.explosive, w.explosionRadius, w.gravity, w.id);
            }

            Fx.Muzzle(origin, baseDir);
            Sfx.Shoot(w.id);
            controller.PlayRecoil();
            if (CameraRig.I != null) CameraRig.I.Shake(w.explosive ? 0.18f : 0.05f);

            if (cost > 0f && compute <= 0f) StartOverheat();
            else if (mag[CurrentIndex] <= 0) StartReload();
        }

        private void StartOverheat()
        {
            if (Overheated) return;
            Overheated = true;
            overheatTimer = OverheatTime;
            Reloading = false;
            if (GameManager.I != null && GameManager.I.Hud != null)
                GameManager.I.Hud.Toast("算力过热 · 强制冷却");
            if (CameraRig.I != null) CameraRig.I.Shake(0.12f);
        }

        private void StartReload()
        {
            if (Reloading) return;
            var w = Current;
            if (w == null) return;
            if (mag[CurrentIndex] >= w.magSize) return;
            if (reserve[CurrentIndex] == 0) return;
            Reloading = true;
            reloadTimer = w.reloadTime;
            Sfx.PlayReload();
        }

        private void FinishReload()
        {
            Reloading = false;
            var w = Current;
            int need = w.magSize - mag[CurrentIndex];
            if (need <= 0) return;
            if (reserve[CurrentIndex] < 0)
            {
                mag[CurrentIndex] = w.magSize;
            }
            else
            {
                int take = Mathf.Min(need, reserve[CurrentIndex]);
                mag[CurrentIndex] += take;
                reserve[CurrentIndex] -= take;
            }
        }
    }
}