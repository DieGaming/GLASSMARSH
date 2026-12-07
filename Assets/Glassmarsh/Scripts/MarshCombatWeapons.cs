using System.Collections.Generic;
using UnityEngine;

namespace Glassmarsh
{
    public sealed partial class MarshCombat
    {
        private enum DelayedKind { Cut, Arrow, Pellets, Riposte }

        private readonly List<DelayedAttack> delayedAttacks = new();

        private readonly struct DelayedAttack
        {
            public readonly DelayedKind Kind;
            public readonly Vector2 Origin, Direction;
            public readonly float Damage, Time;

            public DelayedAttack(DelayedKind kind, Vector2 origin, Vector2 direction, float damage, float time)
            {
                Kind = kind;
                Origin = origin;
                Direction = direction;
                Damage = damage;
                Time = time;
            }
        }

        private int PayloadCount => Mathf.Clamp(weapon.count, 1, 8);
        private float ShotSpeed => Mathf.Max(1f, weapon.projectileSpeed);

        private void Attack()
        {
            cooldown = AttackCooldown;
            PlayCue(Sound.Attack);
            float damage = weapon.damage * DamageMultiplier;
            Vector2 origin = PlayerPosition;
            Vector2 muzzle = origin + direction * 0.38f;
            switch (weapon.kind)
            {
                case MarshWeaponKind.Blade:
                    SlashAt(origin, direction, damage);
                    if (weapon.pattern == 1)
                        SlashAt(origin, -direction, damage * 0.67f);
                    if (weapon.pattern == 2)
                        delayedAttacks.Add(new DelayedAttack(DelayedKind.Cut, origin, direction, damage * 0.55f, clock + 0.18f));
                    break;
                case MarshWeaponKind.Bow:
                    BowShot(muzzle, direction, damage);
                    if (weapon.pattern == 1)
                        delayedAttacks.Add(new DelayedAttack(DelayedKind.Arrow, muzzle, Rotate(direction, weapon.spread), damage * 0.58f, clock + 0.17f));
                    break;
                case MarshWeaponKind.Disc:
                    FireDiscs(muzzle, damage);
                    break;
                case MarshWeaponKind.Shield:
                    guardDirection = direction;
                    guardUntil = clock + (weapon.pattern == 2 ? 0.22f : 0.38f);
                    if (weapon.pattern == 1)
                        Blast(origin, AttackReach, damage);
                    else if (weapon.pattern == 2)
                        Thrust(origin, direction, AttackReach, 0.38f, damage, false);
                    else
                        SlashAt(origin, direction, damage);
                    break;
                case MarshWeaponKind.Lance:
                    float reach = AttackReach * (1f + Mathf.Min(0.85f, UpgradeAmount(MarshUpgradeKind.LanceReach)));
                    if (weapon.pattern == 1)
                    {
                        Thrust(origin, Rotate(direction, -Mathf.Abs(weapon.spread) * 0.5f), reach, 0.24f, damage, false);
                        Thrust(origin, Rotate(direction, Mathf.Abs(weapon.spread) * 0.5f), reach, 0.24f, damage, false);
                    }
                    else
                        Thrust(origin, direction, reach, 0.26f, damage, weapon.pattern == 2);
                    break;
                case MarshWeaponKind.Burst:
                    FirePellets(muzzle, direction, damage);
                    if (weapon.pattern == 1)
                        delayedAttacks.Add(new DelayedAttack(DelayedKind.Pellets, muzzle, direction, damage * 0.61f, clock + 0.14f));
                    break;
                case MarshWeaponKind.Orbit:
                    LaunchOrbits(origin, damage);
                    break;
                case MarshWeaponKind.Chain:
                    Conduct(origin, damage);
                    break;
                case MarshWeaponKind.Trap:
                    DropMines(origin, damage);
                    break;
                case MarshWeaponKind.Wave:
                    LaunchWaves(muzzle, damage);
                    break;
            }
            PlayerPosition = ClampToRoom(origin - direction * weapon.recoil, PlayerRadius);
        }

        private void UpdateDelayedAttacks()
        {
            for (int i = delayedAttacks.Count - 1; i >= 0; i--)
            {
                var attack = delayedAttacks[i];
                if (attack.Time > clock)
                    continue;
                delayedAttacks.RemoveAt(i);
                switch (attack.Kind)
                {
                    case DelayedKind.Cut:
                        SlashAt(attack.Origin, attack.Direction, attack.Damage);
                        break;
                    case DelayedKind.Arrow:
                        Fire(ShotKind.Arrow, attack.Origin, attack.Direction, ShotSpeed * 0.95f, AttackReach, attack.Damage);
                        break;
                    case DelayedKind.Riposte:
                        Blast(attack.Origin, 2.1f, attack.Damage);
                        break;
                    case DelayedKind.Pellets:
                        FirePellets(attack.Origin, attack.Direction, attack.Damage);
                        break;
                }
            }
        }

        private void SlashAt(Vector2 origin, Vector2 aim, float damage)
        {
            float edge = UpgradeAmount(MarshUpgradeKind.Edge);
            bool wide = edge > 0f;
            float reach = AttackReach * (1f + Mathf.Min(0.92f, edge));
            float aimThreshold = Mathf.Cos((wide ? LongEdgeHalfArc : BladeHalfArc) * Mathf.Deg2Rad);
            EmitArc(origin, aim, reach, wide);
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = enemies[i];
                Vector2 offset = enemy.Position - origin;
                float distance = reach + enemy.Radius;
                bool withinReach = offset.sqrMagnitude <= distance * distance;
                bool withinSwing = offset.sqrMagnitude < 0.42f || Vector2.Dot(offset.normalized, aim) >= aimThreshold;
                if (withinReach && withinSwing)
                    DamageEnemy(i, damage, offset.normalized);
            }
        }

        private void BowShot(Vector2 muzzle, Vector2 aim, float damage)
        {
            int bounces = weapon.pattern == 2 ? 1 : 0;
            for (int shot = 0; shot < PayloadCount; shot++)
            {
                Vector2 ray = Rotate(aim, FanAngle(shot, PayloadCount, weapon.spread));
                Fire(ShotKind.Arrow, muzzle, ray, ShotSpeed, AttackReach, damage, bounces: bounces);
            }
            float sideDamage = Mathf.Min(1.2f, UpgradeAmount(MarshUpgradeKind.Fork));
            if (sideDamage > 0f)
            {
                Fire(ShotKind.Arrow, muzzle, Rotate(aim, 17f), ShotSpeed, AttackReach, damage * sideDamage, bounces: bounces);
                Fire(ShotKind.Arrow, muzzle, Rotate(aim, -17f), ShotSpeed, AttackReach, damage * sideDamage, bounces: bounces);
            }
        }

        private void FireDiscs(Vector2 muzzle, float damage)
        {
            int count = weapon.pattern == 1 ? Mathf.Max(2, PayloadCount) : PayloadCount;
            float width = weapon.pattern == 2 ? 0.51f : 0.25f;
            for (int shot = 0; shot < count; shot++)
            {
                Vector2 aim = Rotate(direction, FanAngle(shot, count, weapon.spread));
                Fire(ShotKind.Disc, muzzle, aim, ShotSpeed, AttackReach, damage, width);
            }
        }

        private void Thrust(Vector2 origin, Vector2 aim, float reach, float width, float damage, bool explosiveTip)
        {
            Vector2 end = ClampToRoom(origin + aim * reach, 0.05f);
            EmitTrace(origin, end, weapon.tint);
            float tipDamage = UpgradeAmount(MarshUpgradeKind.LanceReach) * 0.65f;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy target = enemies[i];
                if (!SegmentHits(origin, end, target.Position, target.Radius + width))
                    continue;
                bool nearTip = Vector2.Dot(target.Position - origin, aim) > reach * 0.75f;
                DamageEnemy(i, nearTip ? damage * (1f + tipDamage) : damage, aim);
            }
            if (explosiveTip)
                Blast(end, 1.12f, damage * 0.65f);
        }

        private void FirePellets(Vector2 origin, Vector2 aim, float damage)
        {
            float spread = Mathf.Abs(weapon.spread) * (1f - Mathf.Min(0.82f, UpgradeAmount(MarshUpgradeKind.BurstFocus)));
            const float width = 0.11f;
            for (int shot = 0; shot < PayloadCount; shot++)
            {
                Vector2 ray = Rotate(aim, FanAngle(shot, PayloadCount, spread));
                float curve = weapon.pattern == 2 ? FanAngle(shot, PayloadCount, 12f) : 0f;
                Fire(ShotKind.Pellet, origin, ray, ShotSpeed, AttackReach, damage, width, curve: curve);
            }
        }

        private void LaunchOrbits(Vector2 origin, float damage)
        {
            float duration = 2.1f + Mathf.Min(4f, UpgradeAmount(MarshUpgradeKind.OrbitDuration));
            float radius = Mathf.Clamp(AttackReach, 1.1f, 4.5f);
            for (int shard = 0; shard < PayloadCount; shard++)
            {
                Vector2 ray = Rotate(direction, shard * 360f / PayloadCount);
                float turnRate = weapon.pattern == 1 && shard % 2 == 1 ? -235f : 235f;
                Fire(ShotKind.Orbit, origin + ray * radius, ray, radius, duration, damage, width: 0.30f, curve: turnRate);
            }
        }

        private void Conduct(Vector2 origin, float damage)
        {
            var hit = new HashSet<Enemy>();
            int first = PickChainTarget(origin, AttackReach, hit, true);
            if (first < 0)
            {
                EmitTrace(origin, ClampToRoom(origin + direction * AttackReach * 0.58f, 0.05f), weapon.tint);
                return;
            }
            Enemy target = enemies[first];
            Vector2 firstPosition = target.Position;
            EmitTrace(origin, firstPosition, weapon.tint);
            hit.Add(target);
            DamageEnemy(first, damage, direction);
            int links = Mathf.Clamp(PayloadCount + Mathf.RoundToInt(UpgradeAmount(MarshUpgradeKind.ChainLink)), 1, 14);
            Vector2 from = firstPosition;
            for (int link = 1; link < links; link++)
            {
                int next = PickChainTarget(from, AttackReach * 0.72f, hit, false);
                if (next < 0)
                    break;
                Enemy connected = enemies[next];
                Vector2 to = connected.Position;
                EmitTrace(from, to, weapon.tint);
                hit.Add(connected);
                DamageEnemy(next, damage * Mathf.Pow(0.84f, link), (to - from).normalized);
                from = weapon.pattern == 1 ? firstPosition : to;
            }
        }

        private int PickChainTarget(Vector2 point, float reach, HashSet<Enemy> hit, bool aim)
        {
            int chosen = -1;
            bool distant = !aim && weapon.pattern == 2;
            float best = distant ? -1f : float.MaxValue;
            for (int index = 0; index < enemies.Count; index++)
            {
                Enemy enemy = enemies[index];
                Vector2 offset = enemy.Position - point;
                float distance = offset.sqrMagnitude;
                if (distance > reach * reach || hit.Contains(enemy) || (aim && Vector2.Dot(direction, offset.normalized) < 0.45f))
                    continue;
                if (distant ? distance > best : distance < best)
                {
                    best = distance;
                    chosen = index;
                }
            }
            return chosen;
        }

        private void DropMines(Vector2 origin, float damage)
        {
            int count = weapon.pattern == 1 ? Mathf.Max(2, PayloadCount) : PayloadCount;
            float radius = (weapon.pattern == 2 ? 2.22f : 1.48f)
                * (1f + Mathf.Min(1.1f, UpgradeAmount(MarshUpgradeKind.TrapRadius)));
            float fuse = weapon.pattern == 2 ? 0.84f : 0.35f;
            for (int mine = 0; mine < count; mine++)
            {
                Vector2 aim = Rotate(direction, FanAngle(mine, count, weapon.spread));
                Vector2 spot = ClampToRoom(origin + aim * AttackReach, 0.45f);
                EmitTrace(origin, spot, weapon.tint);
                Fire(ShotKind.Mine, spot, Vector2.right, 0f, 3.8f, damage, width: radius, curve: fuse);
            }
        }

        private void LaunchWaves(Vector2 muzzle, float damage)
        {
            float width = 0.51f * (1f + Mathf.Min(1.3f, UpgradeAmount(MarshUpgradeKind.WaveWidth)));
            int count = weapon.pattern == 1 ? Mathf.Max(2, PayloadCount) : PayloadCount;
            float curve = weapon.pattern == 2 ? weapon.spread : 0f;
            for (int wave = 0; wave < count; wave++)
            {
                Vector2 aim = weapon.pattern == 2 ? direction : Rotate(direction, FanAngle(wave, count, weapon.spread));
                Fire(ShotKind.Wave, muzzle, aim, ShotSpeed, AttackReach, damage, width, curve: curve);
            }
        }

        private void Blast(Vector2 point, float radius, float damage)
        {
            EmitFx(point, radius * 2f, weapon.tint, 0.32f);
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy target = enemies[i];
                Vector2 away = target.Position - point;
                float range = radius + target.Radius;
                if (away.sqrMagnitude <= range * range)
                    DamageEnemy(i, damage, away.normalized);
            }
        }

        private static float FanAngle(int index, int count, float spacing) =>
            (index - (count - 1) * 0.5f) * spacing;
    }
}


