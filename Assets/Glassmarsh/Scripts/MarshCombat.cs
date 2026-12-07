using System.Collections.Generic;
using UnityEngine;

namespace Glassmarsh
{
    public enum MarshEnemyKind
    {
        Chaser, Shooter, Charger, Boss, ReedStalker, FloodSentry, MireWisp, FloodTitan, BriarMatron, GlassSeraph
    }

    public readonly struct MarshSpawn
    {
        public MarshEnemyKind Kind { get; }
        public Vector2 Position { get; }

        public MarshSpawn(MarshEnemyKind kind, Vector2 position)
        {
            Kind = kind;
            Position = position;
        }
    }

    public sealed partial class MarshCombat
    {
        private const float BaseHealth = 100f;
        private const float BaseSpeed = 5.7f;
        private const float DodgeTime = 0.18f;
        private const float DodgeInterval = 1.12f;
        private const float PlayerRadius = 0.32f;
        private const float BladeHalfArc = 71f;
        private const float LongEdgeHalfArc = 91f;

        private readonly Dictionary<MarshUpgradeKind, float> upgrades = new();
        private readonly HashSet<MarshUpgrade> acquired = new();
        private readonly HashSet<Enemy> dodgeHits = new();
        private float threatHealth = 1f, threatDamage = 1f;
        private float guardUntil;
        private Vector2 guardDirection;
        private readonly List<Enemy> enemies = new();
        private readonly List<Shot> shots = new();
        private readonly Stack<Shot> shotPool = new();
        private readonly Transform root;
        private readonly MarshWeapon weapon;
        private readonly Actor player;
        private readonly SpriteRenderer sight;
        private Vector2 center, roomExtents;
        private Vector2 direction = Vector2.right, dashDirection;
        private float clock, dash, nextDodge, cooldown, hurtUntil, trailTimer, hitCueAt;

        public int RemainingEnemies => enemies.Count;
        public int LiveProjectiles => shots.Count;
        public float BossHealthFraction => enemies.Find(enemy => IsBoss(enemy.Kind)) is Enemy boss
            ? boss.Health / boss.MaxHealth
            : 0f;
        public string BossName => enemies.Find(enemy => IsBoss(enemy.Kind))?.Art.Anchor.name ?? string.Empty;
        public float DodgeCooldownFraction => 1f - Mathf.Clamp01(nextDodge / EffectiveDodgeInterval);
        public float DamageMultiplier => 1f + UpgradeAmount(MarshUpgradeKind.Power);
        public float AttackCooldown => Mathf.Max(0.08f, weapon.cooldown * (1f - Mathf.Min(UpgradeAmount(MarshUpgradeKind.Tempo), 0.52f)));
        public float Health { get; private set; } = BaseHealth;
        public float MaxHealth { get; private set; } = BaseHealth;
        public Vector2 PlayerPosition { get; private set; }
        public string LastEvent { get; private set; } = "";

        private float EffectiveDodgeInterval => DodgeInterval * (1f - Mathf.Min(UpgradeAmount(MarshUpgradeKind.Slipstream), 0.56f));
        private float AttackReach => weapon.reach * (1f + Mathf.Min(UpgradeAmount(MarshUpgradeKind.Reach), 1.25f));

        public void SetThreat(float healthScale, float damageScale)
        {
            threatHealth = Mathf.Max(0.1f, healthScale);
            threatDamage = Mathf.Max(0.1f, damageScale);
        }

        public MarshCombat(Transform parent, MarshWeapon weapon, Sprite keeper = null)
        {
            this.weapon = weapon;
            root = new GameObject("Combat").transform;
            root.SetParent(parent, false);
            InitializeArt();
            player = MakeActor("Keeper", keeper ? keeper : Glyph("Keeper", KeeperPixels), 0.94f, Color.white, false);
            sight = CreateSprite("Aim", root, diamond, 24, new Color(0.62f, 0.95f, 0.84f));
            sight.transform.localScale = new Vector3(0.15f, 0.15f, 1f);
        }

        public void SetRoom(Vector2 center, Vector2 playerSpawn, Vector2 halfExtents, IReadOnlyList<MarshSpawn> spawns)
        {
            foreach (Enemy enemy in enemies)
            {
                enemy.Art.Anchor.gameObject.SetActive(false);
                DestroyObject(enemy.Art.Anchor.gameObject);
            }
            enemies.Clear();

            for (int i = shots.Count - 1; i >= 0; i--)
                ReleaseShot(i);
            ClearFx();
            delayedAttacks.Clear();
            dodgeHits.Clear();
            guardUntil = clock;

            this.center = center;
            roomExtents = halfExtents;
            PlayerPosition = ClampToRoom(playerSpawn, PlayerRadius);
            dash = 0f;
            trailTimer = 0f;
            cooldown = 0f;
            hurtUntil = clock;
            LastEvent = "";

            SpawnWave(spawns);
            UpdatePlayerArt(Vector2.zero);
        }

        public void SpawnWave(IReadOnlyList<MarshSpawn> spawns)
        {
            if (spawns == null)
                return;

            for (int i = 0; i < spawns.Count; i++)
                AddEnemy(spawns[i], i);
        }

        public void Tick(float dt, Vector2 movement, Vector2 aimWorld, bool attacking, bool dodgePressed)
        {
            if (Health <= 0f)
                return;

            clock += dt;
            nextDodge = Mathf.Max(0f, nextDodge - dt);
            cooldown = Mathf.Max(0f, cooldown - dt);
            movement = Vector2.ClampMagnitude(movement, 1f);
            Vector2 aim = aimWorld - PlayerPosition;
            if (aim.sqrMagnitude > 0.04f)
                direction = aim.normalized;

            if (dodgePressed && nextDodge <= 0f)
            {
                dash = DodgeTime;
                nextDodge = EffectiveDodgeInterval;
                dashDirection = movement.sqrMagnitude > 0.01f ? movement.normalized : direction;
                trailTimer = 0f;
                dodgeHits.Clear();
                PlayCue(Sound.Dodge);
            }

            if (dash > 0f)
            {
                trailTimer -= dt;
                if (trailTimer <= 0f)
                {
                    EmitFx(PlayerPosition, 0.54f, new Color(0.28f, 0.85f, 0.73f, 0.35f), 0.22f);
                    trailTimer = 0.045f;
                }
                Vector2 start = PlayerPosition;
                PlayerPosition = ClampToRoom(start + dashDirection * (13.4f * Mathf.Min(dt, dash)), PlayerRadius);
                ApplyDodgeWake(start);
                dash -= dt;
            }
            else
            {
                float speed = BaseSpeed * (1f + Mathf.Min(UpgradeAmount(MarshUpgradeKind.Stride), 0.65f));
                PlayerPosition = ClampToRoom(PlayerPosition + movement * (speed * dt), PlayerRadius);
                if (attacking && cooldown <= 0f)
                    Attack();
            }

            UpdateDelayedAttacks();
            if (Health > 0f)
                UpdateEnemies(dt);
            if (Health > 0f)
                UpdateShots(dt);
            if (enemies.Count == 0)
            {
                for (int i = shots.Count - 1; i >= 0; i--)
                    if (shots[i].Kind is ShotKind.Hostile or ShotKind.Bramble)
                        ReleaseShot(i);
            }
            UpdateFx(dt);
            UpdatePlayerArt(movement);
        }

        public void Heal(float amount)
        {
            if (Health > 0f && amount > 0f)
                Health = Mathf.Min(MaxHealth, Health + amount);
        }

        public void TakeDamage(float amount)
        {
            if (Health <= 0f || amount <= 0f || dash > 0f || clock < hurtUntil)
                return;

            Health = Mathf.Max(0f, Health - amount);
            hurtUntil = clock + 0.58f;
            LastEvent = $"Lost {Mathf.CeilToInt(amount)} health";
            Burst(PlayerPosition, new Color(1f, 0.41f, 0.34f), 1.08f);
            PlayCue(Sound.Hurt);
            UpdatePlayerArt(Vector2.zero);
        }

        public bool Owns(MarshUpgrade upgrade) => upgrade != null && acquired.Contains(upgrade);

        public bool CanOffer(MarshUpgrade upgrade)
        {
            return upgrade != null && (upgrade.CanStack || !Owns(upgrade)) && upgrade.AppliesTo(weapon.kind);
        }

        public void AddUpgrade(MarshUpgrade upgrade)
        {
            if (!CanOffer(upgrade))
                return;

            acquired.Add(upgrade);
            ApplyUpgrade(upgrade.kind, upgrade.amount);
            if (upgrade.additionalEffects != null)
                foreach (var effect in upgrade.additionalEffects)
                    ApplyUpgrade(effect.kind, effect.amount);
            LastEvent = upgrade.displayName;
            Burst(PlayerPosition, new Color(0.43f, 1f, 0.76f), 1.45f);
            PlayCue(Sound.Boon);
        }

        private void ApplyUpgrade(MarshUpgradeKind kind, float amount)
        {
            upgrades[kind] = UpgradeAmount(kind) + amount;
            if (kind == MarshUpgradeKind.Vitality)
                MaxHealth += amount;
            if (kind is MarshUpgradeKind.Vitality or MarshUpgradeKind.Recovery)
                Heal(amount);
        }

        private void HurtFromEnemy(float amount, Vector2 source)
        {
            if (Health <= 0f || clock < hurtUntil || dash > 0f)
                return;
            if (clock < guardUntil)
            {
                Vector2 fromPlayer = (source - PlayerPosition).normalized;
                if (weapon.pattern == 1 || fromPlayer == Vector2.zero || Vector2.Dot(fromPlayer, guardDirection) > 0f)
                {
                    amount *= weapon.pattern == 1 ? 0.42f : 0.30f;
                    EmitFx(PlayerPosition, 1.32f, weapon.tint, 0.24f);
                    float riposte = UpgradeAmount(MarshUpgradeKind.ShieldReturn);
                    if (riposte > 0f)
                        delayedAttacks.Add(new DelayedAttack(DelayedKind.Riposte, PlayerPosition, guardDirection, riposte, clock + 0.01f));
                }
            }
            TakeDamage(amount * threatDamage);
        }

        private void ApplyDodgeWake(Vector2 start)
        {
            float wake = UpgradeAmount(MarshUpgradeKind.DodgeWake);
            if (wake <= 0f)
                return;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy target = enemies[i];
                if (SegmentHits(start, PlayerPosition, target.Position, target.Radius + 0.56f) && dodgeHits.Add(target))
                    DamageEnemy(i, wake, dashDirection);
            }
        }

        public void Dispose()
        {
            if (root)
            {
                root.gameObject.SetActive(false);
                DestroyObject(root.gameObject);
            }
            foreach (Object asset in ownedArt)
                DestroyObject(asset);
        }

        private float UpgradeAmount(MarshUpgradeKind kind) => upgrades.TryGetValue(kind, out float value) ? value : 0f;

        private Vector2 ClampToRoom(Vector2 position, float padding)
        {
            return new Vector2(
                Mathf.Clamp(position.x, center.x - roomExtents.x + padding, center.x + roomExtents.x - padding),
                Mathf.Clamp(position.y, center.y - roomExtents.y + padding, center.y + roomExtents.y - padding));
        }

        private enum ShotKind { Arrow, Disc, Echo, Hostile, Pellet, Wave, Orbit, Mine, Bramble }

        private sealed class Shot
        {
            public readonly HashSet<Enemy> Hit = new();
            public SpriteRenderer Art;
            public ShotKind Kind;
            public Vector2 Position, Direction;
            public float Speed, Remaining, Damage, Angle, Width, Curve, Age, OrbitAngle;
            public int Bounces, Cycle;
            public bool Returning;
        }

        private void Fire(ShotKind kind, Vector2 position, Vector2 travel, float speed, float distance, float damage,
            float width = 0.1f, int bounces = 0, float curve = 0f)
        {
            Shot shot = shotPool.Count > 0 ? shotPool.Pop() : new Shot
            {
                Art = CreateSprite("Projectile", root, diamond, 26, Color.white)
            };
            shot.Kind = kind;
            shot.Position = position;
            shot.Direction = travel;
            shot.Speed = speed;
            shot.Remaining = distance;
            shot.Damage = damage;
            shot.Width = width;
            shot.Curve = curve;
            shot.Bounces = bounces;
            shot.Cycle = 0;
            shot.Returning = false;
            shot.Age = 0f;
            shot.Angle = 0f;
            shot.OrbitAngle = Mathf.Atan2(travel.y, travel.x) * Mathf.Rad2Deg;
            shot.Hit.Clear();
            SetupShotArt(shot);
            shots.Add(shot);
        }

        private void ReleaseShot(int index)
        {
            Shot shot = shots[index];
            shot.Art.gameObject.SetActive(false);
            shot.Hit.Clear();
            shotPool.Push(shot);
            shots.RemoveAt(index);
        }

        private void UpdateShots(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                shot.Age += dt;
                if (shot.Kind == ShotKind.Pellet && weapon.pattern == 2)
                    shot.Width = Mathf.Min(0.46f, shot.Width + dt * 0.42f);
                if (shot.Kind is ShotKind.Mine or ShotKind.Orbit or ShotKind.Bramble)
                {
                    if (UpdateSpecialShot(shot, dt))
                        ReleaseShot(i);
                    else
                        UpdateShotArt(shot, dt);
                    continue;
                }

                Vector2 start = shot.Position;
                float step = shot.Speed * dt;
                bool caught = false;
                if (shot.Returning)
                {
                    Vector2 towardPlayer = PlayerPosition - start;
                    float catchDistance = Mathf.Max(0f, towardPlayer.magnitude - PlayerRadius);
                    caught = step >= catchDistance;
                    step = Mathf.Min(step, catchDistance);
                    shot.Direction = towardPlayer.normalized;
                }
                else
                {
                    step = Mathf.Min(shot.Remaining, step);
                    if (shot.Curve != 0f)
                        shot.Direction = Rotate(shot.Direction, shot.Curve * dt);
                }

                Vector2 end = start + step * shot.Direction;
                shot.Remaining -= step;
                shot.Position = end;
                if (shot.Kind == ShotKind.Hostile)
                {
                    if (dash <= 0f && SegmentHits(start, end, PlayerPosition, PlayerRadius + shot.Width))
                    {
                        HurtFromEnemy(shot.Damage, start - shot.Direction * 0.4f);
                        ReleaseShot(i);
                        if (Health <= 0f)
                            return;
                        continue;
                    }
                }
                else if (SweepEnemies(shot, start, end))
                {
                    ReleaseShot(i);
                    continue;
                }

                bool atBoundary = OutsideRoom(end);
                if (atBoundary && shot.Bounces > 0 && shot.Remaining > 0f)
                {
                    shot.Bounces--;
                    Vector2 offset = end - center;
                    shot.Direction = new Vector2(Mathf.Abs(offset.x) > roomExtents.x ? -shot.Direction.x : shot.Direction.x,
                        Mathf.Abs(offset.y) > roomExtents.y ? -shot.Direction.y : shot.Direction.y);
                    shot.Position = ClampToRoom(end, 0.025f);
                    shot.Hit.Clear();
                    EmitFx(shot.Position, 0.5f, weapon.tint, 0.18f);
                }
                else if (shot.Kind == ShotKind.Disc && !shot.Returning && (shot.Remaining <= 0f || atBoundary))
                {
                    shot.Returning = true;
                    shot.Hit.Clear();
                    if (upgrades.ContainsKey(MarshUpgradeKind.Echo))
                    {
                        Vector2 towardPlayer = (PlayerPosition - end).normalized;
                        float damage = shot.Damage * Mathf.Min(1.2f, UpgradeAmount(MarshUpgradeKind.Echo));
                        Fire(ShotKind.Echo, end, Rotate(towardPlayer, 26f), shot.Speed * 1.25f, 4.5f, damage);
                        Fire(ShotKind.Echo, end, Rotate(towardPlayer, -26f), shot.Speed * 1.25f, 4.5f, damage);
                        EmitFx(end, 0.9f, weapon.tint, 0.26f);
                    }
                }
                else if (caught || (!shot.Returning && (shot.Remaining <= 0f || atBoundary)))
                {
                    ReleaseShot(i);
                    continue;
                }

                UpdateShotArt(shot, dt);
            }
        }

        private bool SweepEnemies(Shot shot, Vector2 start, Vector2 end)
        {
            int nearest = -1;
            float nearestDistance = float.MaxValue;
            for (int index = enemies.Count - 1; index >= 0; index--)
            {
                Enemy enemy = enemies[index];
                float radius = enemy.Radius + shot.Width;
                if (shot.Hit.Contains(enemy) || !SegmentHits(start, end, enemy.Position, radius))
                    continue;
                if (shot.Kind == ShotKind.Pellet)
                {
                    float distance = (enemy.Position - start).sqrMagnitude;
                    if (distance >= nearestDistance)
                        continue;
                    nearest = index;
                    nearestDistance = distance;
                    continue;
                }
                shot.Hit.Add(enemy);
                DamageEnemy(index, shot.Damage, shot.Direction);
            }
            if (nearest < 0)
                return false;
            DamageEnemy(nearest, shot.Damage, shot.Direction);
            return true;
        }

        private bool UpdateSpecialShot(Shot shot, float dt)
        {
            if (shot.Kind == ShotKind.Bramble)
            {
                if (shot.Age > 0.42f && (PlayerPosition - shot.Position).sqrMagnitude < shot.Width * shot.Width)
                    HurtFromEnemy(shot.Damage, shot.Position);
                return shot.Age >= shot.Remaining;
            }
            if (shot.Kind == ShotKind.Mine)
            {
                if (shot.Age < shot.Curve)
                    return false;
                bool expired = shot.Age >= shot.Remaining;
                bool triggered = enemies.Exists(enemy => (enemy.Position - shot.Position).sqrMagnitude
                    < (shot.Width * 0.72f + enemy.Radius) * (shot.Width * 0.72f + enemy.Radius));
                if (expired || triggered)
                    Blast(shot.Position, shot.Width, shot.Damage);
                return expired || triggered;
            }
            if (shot.Age >= shot.Remaining)
            {
                if (weapon.pattern == 2)
                {
                    Vector2 away = (shot.Position - PlayerPosition).normalized;
                    Fire(ShotKind.Echo, shot.Position, away, 10f, 4.5f, shot.Damage * 0.8f);
                    EmitFx(shot.Position, 0.7f, weapon.tint, 0.26f);
                }
                return true;
            }

            int cycle = Mathf.FloorToInt(shot.Age / 0.45f);
            if (cycle != shot.Cycle)
            {
                shot.Hit.Clear();
                shot.Cycle = cycle;
            }
            Vector2 prior = shot.Position;
            Vector2 radial = Rotate(Vector2.right, shot.OrbitAngle + shot.Age * shot.Curve);
            shot.Position = ClampToRoom(PlayerPosition + radial * shot.Speed, 0.07f);
            shot.Direction = radial;
            SweepEnemies(shot, prior, shot.Position);
            return false;
        }

        private bool OutsideRoom(Vector2 position)
        {
            Vector2 offset = position - center;
            return Mathf.Abs(offset.x) > roomExtents.x || Mathf.Abs(offset.y) > roomExtents.y;
        }

        private static bool SegmentHits(Vector2 start, Vector2 end, Vector2 point, float radius)
        {
            Vector2 line = end - start;
            float t = Mathf.Clamp01(Vector2.Dot(point - start, line) / Mathf.Max(0.00001f, line.sqrMagnitude));
            return (start + line * t - point).sqrMagnitude <= radius * radius;
        }

        private static Vector2 Rotate(Vector2 vector, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            float cosine = Mathf.Cos(angle);
            float sine = Mathf.Sin(angle);
            return new Vector2(cosine * vector.x - sine * vector.y, sine * vector.x + cosine * vector.y);
        }

        private static void DestroyObject(Object item)
        {
            if (item)
                Object.Destroy(item);
        }
    }
}


