using UnityEngine;

namespace WarHeroes
{
    public static class LevelBuilder
    {
        public static EliteBoss Build(LevelDef def, Transform root)
        {
            BuildTerrain(def, root);

            for (int i = 0; i < def.spawns.Count; i++)
            {
                var s = def.spawns[i];
                EnemyFactory.Create(s.type, new Vector3(s.x, s.y, 0f), root);
            }

            EliteBoss elite = null;
            if (def.eliteBoss)
                elite = CreateElite(def, root);

            for (int i = 0; i < def.checkpoints.Count; i++)
                CreateCheckpoint(def.checkpoints[i], i, root);

            for (int i = 0; i < def.pickups.Count; i++)
                CreatePickup(def.pickups[i], root);

            for (int i = 0; i < def.hazards.Count; i++)
                CreateSpike(def.hazards[i], root);

            for (int i = 0; i < def.movers.Count; i++)
                CreateMover(def.movers[i], root);

            for (int i = 0; i < def.lasers.Count; i++)
                CreateLaser(def.lasers[i], root);

            if (def.hasGoal) CreateGoal(def.goalX, def.goalY, root);

            return elite;
        }

        /// <summary>生成精英守将：放大体型、血量约 3 倍、挂名字条。</summary>
        private static EliteBoss CreateElite(LevelDef def, Transform root)
        {
            var e = EnemyFactory.Create(def.eliteType, new Vector3(def.elitePos.x, def.elitePos.y, 0f), root);
            if (e == null) return null;

            if (e.health != null) e.health.Setup(e.health.max * 3f);
            e.transform.localScale = Vector3.one * 1.35f;
            e.contactRange *= 1.3f;
            e.scoreValue *= 4;

            // 歧变核絮、联核这类本来就有血条的，不重复挂
            if (e.GetComponentInChildren<EnemyHealthBar>() == null)
                EnemyHealthBar.Attach(e.health, 2.4f);

            var elite = e.gameObject.AddComponent<EliteBoss>();
            elite.Setup(e, string.IsNullOrEmpty(def.eliteName) ? "精英守将" : def.eliteName);
            return elite;
        }

        private static void BuildTerrain(LevelDef def, Transform root)
        {
            var terrainRoot = new GameObject("Terrain");
            terrainRoot.transform.SetParent(root, false);

            // 只给真正跳不上去的平台补踏脚台
            def.EnsurePlatformAccess();

            for (int i = 0; i < def.blocks.Count; i++)
            {
                var b = def.blocks[i];
                var go = new GameObject(b.oneWay ? "Platform" : "Ground");
                go.transform.SetParent(terrainRoot.transform, false);
                go.transform.position = new Vector3(b.x + b.w * 0.5f, b.y + b.h * 0.5f, 0f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = b.oneWay ? ProcArt.PlatTile() : ProcArt.GroundTile();
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(b.w, b.h);
                sr.sortingOrder = Order.Terrain;

                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(b.w, b.h);

                if (b.oneWay)
                {
                    // 实体平台：从下方会顶头，站在上面按 S 可下穿
                    go.AddComponent<OneWayPlatform>();
                }
                else
                {
                    go.AddComponent<GroundMarker>();

                    if (b.vent)
                    {
                        // 低矮管道：冷色金属 + 两端吊架，避免看起来像悬空的一截地砖
                        sr.color = new Color(0.30f, 0.40f, 0.50f, 1f);
                        AddVentHanger(go.transform, -b.w * 0.5f + 0.18f, b.h * 0.5f);
                        AddVentHanger(go.transform, b.w * 0.5f - 0.18f, b.h * 0.5f);
                    }
                    else
                    {
                        var edge = new GameObject("Edge");
                        edge.transform.SetParent(go.transform, false);
                        edge.transform.localPosition = new Vector3(0f, b.h * 0.5f - 0.08f, 0f);
                        var esr = edge.AddComponent<SpriteRenderer>();
                        esr.sprite = ProcArt.GroundEdge();
                        esr.drawMode = SpriteDrawMode.Tiled;
                        esr.tileMode = SpriteTileMode.Continuous;
                        esr.size = new Vector2(b.w, 0.16f);
                        esr.sortingOrder = Order.Terrain + 1;
                    }
                }
            }

            // 关卡左右边界空气墙：防止走出关卡边界掉进虚空
            for (int side = 0; side < 2; side++)
            {
                var wall = new GameObject("BoundWall");
                wall.transform.SetParent(terrainRoot.transform, false);
                float wx = side == 0 ? -0.9f : def.width + 0.9f;
                wall.transform.position = new Vector3(wx, 24f, 0f);
                var wc = wall.AddComponent<BoxCollider2D>();
                wc.size = new Vector2(1.8f, 72f);
                wall.AddComponent<GroundMarker>();
            }
        }

        /// <summary>管道的吊杆装饰（只有渲染，没有碰撞）。</summary>
        private static void AddVentHanger(Transform parent, float localX, float topY)
        {
            var rod = new GameObject("Hanger");
            rod.transform.SetParent(parent, false);
            rod.transform.localPosition = new Vector3(localX, topY + 1.8f, 0f);
            rod.transform.localScale = new Vector3(0.08f, 3.6f, 1f);
            var rsr = rod.AddComponent<SpriteRenderer>();
            rsr.sprite = ProcArt.White;
            rsr.color = new Color(0.26f, 0.34f, 0.44f, 1f);
            rsr.sortingOrder = Order.Terrain - 1;
        }

        private static void CreateCheckpoint(Vector2 pos, int index, Transform root)
        {
            var go = new GameObject("Checkpoint" + index);
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            var pole = new GameObject("Pole");
            pole.transform.SetParent(go.transform, false);
            pole.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            pole.transform.localScale = new Vector3(0.16f, 1.5f, 1f);
            var poleSr = pole.AddComponent<SpriteRenderer>();
            poleSr.sprite = ProcArt.White;
            poleSr.color = new Color32(70, 110, 130, 255);
            poleSr.sortingOrder = Order.Pickup;

            var glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            glow.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            var glowSr = glow.AddComponent<SpriteRenderer>();
            glowSr.sprite = ProcArt.Glow(64);
            glowSr.color = new Color(0.35f, 0.55f, 0.65f, 0.7f);
            glowSr.sortingOrder = Order.Pickup + 1;

            var cp = go.AddComponent<Checkpoint>();
            cp.Setup(index, poleSr, glowSr);
        }

        private static void CreatePickup(PickupDef def, Transform root)
        {
            var go = new GameObject("Pickup_" + def.kind);
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(def.x, def.y, 0f);

            bool shard = def.kind == PickupKind.Shard;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = shard ? ProcArt.Circle(16, Color.white) : ProcArt.Crate();
            sr.color = shard ? new Color(0.82f, 0.66f, 1f, 1f) : Color.white;
            sr.sortingOrder = Order.Pickup;

            if (shard)
            {
                // 记忆碎片：紫色光点 + 光晕，和补给箱区分开
                go.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
                var halo = new GameObject("Halo");
                halo.transform.SetParent(go.transform, false);
                var hsr = halo.AddComponent<SpriteRenderer>();
                hsr.sprite = ProcArt.Glow(64);
                hsr.color = new Color(0.72f, 0.55f, 1f, 0.5f);
                hsr.sortingOrder = Order.Pickup - 1;
            }

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            iconGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            iconGo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            var icon = iconGo.AddComponent<SpriteRenderer>();
            icon.sprite = ProcArt.Circle(16, Color.white);
            icon.sortingOrder = Order.Pickup + 1;
            icon.color = def.kind == PickupKind.Shard
                ? new Color(0.85f, 0.72f, 1f, 1f)
                : (def.kind == PickupKind.Health
                    ? new Color(0.4f, 1f, 0.55f, 1f)
                    : (def.kind == PickupKind.Ammo
                        ? new Color(1f, 0.85f, 0.35f, 1f)
                        : new Color(0.45f, 0.85f, 1f, 1f)));

            var item = go.AddComponent<PickupItem>();
            item.Setup(def.kind, def.weaponIndex, sr, icon);
        }

        private static void CreateSpike(HazardDef def, Transform root)
        {
            var go = new GameObject("Spike");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(def.x + def.w * 0.5f, def.y + 0.15f, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProcArt.Spike();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(def.w, 0.5f);
            sr.sortingOrder = Order.Pickup - 1;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(def.w, 0.5f);
            go.AddComponent<Hazard>();
        }

        private static void CreateMover(MoverDef m, Transform root)
        {
            var go = new GameObject("Mover");
            go.transform.SetParent(root, false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProcArt.PlatTile();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(m.w, 0.4f);
            sr.sortingOrder = Order.Terrain;

            Vector2 a = new Vector2(m.x, m.y);
            Vector2 b = m.vertical ? new Vector2(m.x, m.y + m.dist) : new Vector2(m.x + m.dist, m.y);
            var mp = go.AddComponent<MovingPlatform>();
            mp.Setup(a, b, m.speed, new Vector2(m.w, 0.4f));
        }

        private static void CreateLaser(LaserDef l, Transform root)
        {
            var go = new GameObject("Laser");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(l.x, 2f + l.h * 0.5f, 0f);

            var beamGo = new GameObject("Beam");
            beamGo.transform.SetParent(go.transform, false);
            beamGo.transform.localScale = new Vector3(0.14f, l.h, 1f);
            var sr = beamGo.AddComponent<SpriteRenderer>();
            sr.sprite = ProcArt.White;
            sr.color = new Color(1f, 0.3f, 0.25f, 0.15f);
            sr.sortingOrder = Order.Fx;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.55f, l.h);

            var gate = go.AddComponent<LaserGate>();
            gate.Setup(sr, l.phase);
        }

        private static void CreateGoal(float x, float y, Transform root)
        {
            var go = new GameObject("Goal");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(x, y + 1f, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProcArt.Goal();
            sr.color = new Color(0.6f, 1f, 1f, 1f);
            sr.sortingOrder = Order.Pickup;

            var glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform, false);
            glow.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
            var gsr = glow.AddComponent<SpriteRenderer>();
            gsr.sprite = ProcArt.Glow(64);
            gsr.color = new Color(0.3f, 0.9f, 1f, 0.55f);
            gsr.sortingOrder = Order.Pickup - 1;

            var zone = go.AddComponent<GoalZone>();
            zone.Setup(gsr);
        }
    }
}