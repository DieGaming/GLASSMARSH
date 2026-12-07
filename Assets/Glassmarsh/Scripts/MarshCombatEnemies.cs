using UnityEngine;

namespace Glassmarsh
{
    public sealed partial class MarshCombat
    {
        private enum EnemyPhase { Move, Windup, Dash, Recover, Enrage }
        private enum EnemyAttack { Bite, Spore, Charge, Leap, Sentry, Wisp, Bell, Quake, Tidewall, Thorns, Bramble, Prism, Ray }

        private sealed class Enemy
        {
            public MarshEnemyKind Kind;
            public EnemyPhase Phase;
            public EnemyAttack Attack;
            public Actor Art;
            public SpriteRenderer Warning;
            public Vector2 Position, Target, Knockback;
            public Color Tint;
            public float Health, MaxHealth, Radius, PhaseLeft, HitUntil, MoveSpeed, Offset;
            public int Attacks;
            public bool Enraged;
        }

        public static bool IsBoss(MarshEnemyKind kind) => kind is MarshEnemyKind.Boss
            or MarshEnemyKind.FloodTitan or MarshEnemyKind.BriarMatron or MarshEnemyKind.GlassSeraph;

        private void AddEnemy(MarshSpawn spawn, int index)
        {
            (string title, Sprite sprite, Color accent, float radius, float health, float speed) = spawn.Kind switch
            {
                MarshEnemyKind.Shooter => ("Sporecaster", casterGlyph, Pink, 0.42f, 58f, 2.18f),
                MarshEnemyKind.Charger => ("Glass Tusk", chargerGlyph, Gold, 0.62f, 92f, 2.68f),
                MarshEnemyKind.ReedStalker => ("Reed Stalker", stalkerGlyph, Leaf, 0.48f, 68f, 3.65f),
                MarshEnemyKind.FloodSentry => ("Flood Sentry", sentryGlyph, Foam, 0.50f, 74f, 1.15f),
                MarshEnemyKind.MireWisp => ("Mire Wisp", wispGlyph, Violet, 0.30f, 45f, 4.0f),
                MarshEnemyKind.Boss => ("Bell Warden", bossGlyph, Gold, 1.0f, 1320f, 1.86f),
                MarshEnemyKind.FloodTitan => ("Flood Titan", titanGlyph, Foam, 1.19f, 1480f, 1.48f),
                MarshEnemyKind.BriarMatron => ("Briar Matron", matronGlyph, Leaf, 0.96f, 1620f, 1.95f),
                MarshEnemyKind.GlassSeraph => ("Glass Seraph", seraphGlyph, Violet, 0.92f, 1750f, 2.5f),
                _ => ("Mudskitter", chaserGlyph, Peach, 0.36f, 48f, 3.42f)
            };

            health *= threatHealth;
            Enemy enemy = new Enemy
            {
                Kind = spawn.Kind,
                Art = MakeActor(title, sprite, radius * 2.34f, Color.white, true),
                Tint = accent,
                Position = ClampToRoom(spawn.Position, radius),
                Radius = radius,
                Health = health,
                MaxHealth = health,
                MoveSpeed = speed,
                PhaseLeft = 0.35f + index * 0.19f,
                Offset = index * 2.13f
            };
            enemy.Warning = CreateSprite("Attack telegraph", enemy.Art.Anchor, slab, 14, accent);
            enemy.Warning.gameObject.SetActive(false);
            UpdateEnemyArt(enemy, Vector2.zero);
            enemies.Add(enemy);
        }

        private void DamageEnemy(int index, float damage, Vector2 direction)
        {
            if (damage <= 0f)
                return;

            Enemy enemy = enemies[index];
            if (enemy.Health > enemy.MaxHealth * 0.75f)
                damage *= 1f + UpgradeAmount(MarshUpgradeKind.Precision);
            enemy.Health -= damage;
            enemy.HitUntil = clock + 0.12f;
            enemy.Knockback = direction * (IsBoss(enemy.Kind) ? 0.45f : 3.85f)
                * (1f + UpgradeAmount(MarshUpgradeKind.Knockback));
            if (clock >= hitCueAt)
            {
                hitCueAt = clock + 0.065f;
                PlayCue(Sound.Hit);
            }

            if (enemy.Health > 0f)
            {
                if (IsBoss(enemy.Kind) && !enemy.Enraged && enemy.Health <= enemy.MaxHealth * 0.55f)
                {
                    enemy.Enraged = true;
                    enemy.Phase = EnemyPhase.Enrage;
                    enemy.PhaseLeft = 1.05f;
                    LastEvent = enemy.Art.Anchor.name + " enters its second phase";
                    EmitFx(enemy.Position, 4.8f, enemy.Tint, 0.70f);
                    Burst(enemy.Position, enemy.Tint, 2f);
                    PlayCue(Sound.Enrage);
                }
                EmitFx(enemy.Position, enemy.Radius * 2.25f, new Color(1f, 0.86f, 0.69f, 0.8f), 0.25f);
                UpdateEnemyArt(enemy, direction);
                return;
            }

            Burst(enemy.Position, enemy.Tint, enemy.Radius * 2.4f);
            LastEvent = enemy.Art.Anchor.name + " fell";
            if (IsBoss(enemy.Kind))
                PlayCue(Sound.Bell);
            Heal(UpgradeAmount(MarshUpgradeKind.Sustain));
            enemy.Art.Anchor.gameObject.SetActive(false);
            DestroyObject(enemy.Art.Anchor.gameObject);
            enemies.RemoveAt(index);
        }

        private void UpdateEnemies(float dt)
        {
            for (int index = enemies.Count - 1; index >= 0; index--)
            {
                Enemy enemy = enemies[index];
                Vector2 start = enemy.Position;
                Vector2 toPlayer = PlayerPosition - start;
                float distance = toPlayer.magnitude;
                Vector2 toward = toPlayer.normalized;
                enemy.PhaseLeft -= dt;
                enemy.Position += enemy.Knockback * dt;
                enemy.Knockback *= Mathf.Exp(-dt * 15f);

                switch (enemy.Phase)
                {
                    case EnemyPhase.Move:
                        MoveEnemy(enemy, toward, distance, dt);
                        break;
                    case EnemyPhase.Windup:
                        if (enemy.PhaseLeft <= 0f)
                            ExecuteEnemyAttack(enemy);
                        break;
                    case EnemyPhase.Dash:
                        bool leaping = enemy.Attack == EnemyAttack.Leap;
                        float speed = leaping ? 17f : 13.4f;
                        enemy.Position += Vector2.ClampMagnitude(enemy.Target - enemy.Position, dt * speed);
                        bool arrived = (enemy.Target - enemy.Position).sqrMagnitude < 0.09f;
                        if (leaping && arrived)
                            DamageAt(enemy.Position, 1.22f, 17f, enemy.Tint);
                        else if (!leaping && SegmentHits(start, enemy.Position, PlayerPosition, enemy.Radius + PlayerRadius))
                            HurtFromEnemy(IsBoss(enemy.Kind) ? 17f : 20f, start);
                        if (enemy.PhaseLeft <= 0f || arrived)
                            Recover(enemy);
                        break;
                    case EnemyPhase.Recover:
                    case EnemyPhase.Enrage:
                        if (enemy.PhaseLeft <= 0f)
                            enemy.Phase = EnemyPhase.Move;
                        break;
                }

                enemy.Position = ClampToRoom(enemy.Position, enemy.Radius);
                UpdateEnemyArt(enemy, toward);
                if (Health <= 0f)
                    break;
            }
        }

        private void MoveEnemy(Enemy enemy, Vector2 toward, float distance, float dt)
        {
            Vector2 adjustment = Vector2.zero;
            foreach (Enemy other in enemies)
            {
                if (other == enemy)
                    continue;
                Vector2 away = enemy.Position - other.Position;
                float separation = enemy.Radius + other.Radius + 0.28f;
                if (away.sqrMagnitude < separation * separation)
                    adjustment += away.normalized * (1f - away.magnitude / separation);
            }

            Vector2 orbit = Rotate(toward, 90f);
            float range;
            Vector2 movement;
            switch (enemy.Kind)
            {
                case MarshEnemyKind.Shooter:
                    range = 10.75f;
                    float desiredDistance = distance < 3.6f ? -0.7f : distance > 6.6f ? 0.95f : 0f;
                    movement = toward * desiredDistance + orbit * (0.45f * Mathf.Sin(clock + enemy.Offset));
                    break;
                case MarshEnemyKind.FloodSentry:
                    range = 9.2f;
                    movement = distance > 8f ? toward : Vector2.zero;
                    break;
                case MarshEnemyKind.MireWisp:
                    range = 6.3f;
                    movement = orbit * (Mathf.Sin(enemy.Offset) < 0f ? -0.9f : 0.9f)
                        + toward * Mathf.Clamp((distance - 4f) * 0.65f, -0.85f, 1f);
                    break;
                case MarshEnemyKind.ReedStalker:
                    range = 4.4f;
                    movement = toward + orbit * (0.30f * Mathf.Sin(clock * 6f + enemy.Offset));
                    break;
                case MarshEnemyKind.Charger:
                    range = 6.5f;
                    movement = toward;
                    break;
                case MarshEnemyKind.GlassSeraph:
                    range = 10.8f;
                    movement = orbit * 0.45f + toward * (distance > 6f ? 0.8f : 0.17f);
                    break;
                case MarshEnemyKind.Boss:
                case MarshEnemyKind.FloodTitan:
                case MarshEnemyKind.BriarMatron:
                    range = 10.8f;
                    movement = toward * (distance > 4.2f ? 1f : 0.3f);
                    break;
                default:
                    range = 1.08f;
                    movement = toward;
                    break;
            }

            enemy.Position += Vector2.ClampMagnitude(movement + adjustment, 1f) * (enemy.MoveSpeed * dt);
            if (distance <= range && enemy.PhaseLeft <= 0f)
                BeginEnemyAttack(enemy, toward);
        }

        private void BeginEnemyAttack(Enemy enemy, Vector2 toward)
        {
            enemy.Attack = enemy.Kind switch
            {
                MarshEnemyKind.Chaser => EnemyAttack.Bite,
                MarshEnemyKind.Shooter => EnemyAttack.Spore,
                MarshEnemyKind.Charger => EnemyAttack.Charge,
                MarshEnemyKind.ReedStalker => EnemyAttack.Leap,
                MarshEnemyKind.FloodSentry => EnemyAttack.Sentry,
                MarshEnemyKind.MireWisp => EnemyAttack.Wisp,
                MarshEnemyKind.FloodTitan => enemy.Attacks % 2 == 0 ? EnemyAttack.Quake : EnemyAttack.Tidewall,
                MarshEnemyKind.BriarMatron => enemy.Attacks % 2 == 0 ? EnemyAttack.Thorns : EnemyAttack.Bramble,
                MarshEnemyKind.GlassSeraph => enemy.Attacks % 2 == 0 ? EnemyAttack.Prism : EnemyAttack.Ray,
                _ => enemy.Attacks % 3 == 1 ? EnemyAttack.Charge : EnemyAttack.Bell
            };
            enemy.Phase = EnemyPhase.Windup;
            enemy.PhaseLeft = enemy.Attack switch
            {
                EnemyAttack.Bite => 0.40f,
                EnemyAttack.Spore or EnemyAttack.Wisp => 0.56f,
                EnemyAttack.Leap => 0.46f,
                EnemyAttack.Sentry => 0.76f,
                EnemyAttack.Charge when enemy.Kind == MarshEnemyKind.Charger => 0.62f,
                _ => enemy.Enraged ? 0.75f : 0.95f
            };
            enemy.Target = PlayerPosition;
            if (enemy.Attack == EnemyAttack.Charge)
                enemy.Target = ClampToRoom(enemy.Position + toward * (IsBoss(enemy.Kind) ? 8.8f : 7.1f), enemy.Radius);
            if (enemy.Attack == EnemyAttack.Ray)
                enemy.Target = ClampToRoom(enemy.Position + toward * 22f, 0.12f);
            if (IsBoss(enemy.Kind))
                PlayCue(Sound.Bell);
        }

        private void ExecuteEnemyAttack(Enemy enemy)
        {
            Vector2 toward = (enemy.Target - enemy.Position).normalized;
            if (enemy.Attack is EnemyAttack.Charge or EnemyAttack.Leap)
            {
                enemy.Phase = EnemyPhase.Dash;
                enemy.PhaseLeft = 0.70f;
                enemy.Attacks++;
                return;
            }

            switch (enemy.Attack)
            {
                case EnemyAttack.Bite:
                    DamageAt(enemy.Target, 0.78f, 13f, enemy.Tint);
                    break;
                case EnemyAttack.Spore:
                    HostileFan(enemy, toward, 1, 0f, 7.4f, 14f);
                    break;
                case EnemyAttack.Sentry:
                    HostileFan(enemy, toward, 3, 13f, 9.2f, 12f);
                    break;
                case EnemyAttack.Wisp:
                    HostileFan(enemy, toward, 2, 9f, 10.8f, 10f);
                    break;
                case EnemyAttack.Bell:
                    HostileFan(enemy, toward, enemy.Enraged ? 9 : 5, 15f, enemy.Enraged ? 7.4f : 6.1f, 11f);
                    if (enemy.Enraged)
                        HostileFan(enemy, Rotate(-toward, 180f), 6, 60f, 4.8f, 9f);
                    break;
                case EnemyAttack.Quake:
                    DamageAt(enemy.Target, TelegraphRadius(enemy), 19f, enemy.Tint);
                    if (enemy.Enraged)
                        HostileFan(enemy, toward, 3, 16f, 5.3f, 10f);
                    break;
                case EnemyAttack.Tidewall:
                    Vector2 normal = Rotate(toward, 90f);
                    int lanes = enemy.Enraged ? 6 : 4;
                    for (int i = 0; i < lanes; i++)
                    {
                        Vector2 launch = ClampToRoom(enemy.Position + normal * ((i - (lanes - 1) * 0.5f) * 1.62f), 0.2f);
                        Fire(ShotKind.Hostile, launch, toward, 6.8f, 24f, 14f, width: 0.31f);
                    }
                    break;
                case EnemyAttack.Thorns:
                    DropBramble(enemy.Target, enemy.Enraged ? 1.43f : 1.22f);
                    if (enemy.Enraged)
                        DropBramble(enemy.Target - toward * 2.4f, 0.96f);
                    break;
                case EnemyAttack.Bramble:
                    HostileFan(enemy, toward, enemy.Enraged ? 6 : 4, 22f, 8.2f, 11f);
                    DropBramble((enemy.Target + enemy.Position) * 0.5f, 0.92f);
                    break;
                case EnemyAttack.Prism:
                    HostileFan(enemy, Rotate(toward, enemy.Attacks * 11f), enemy.Enraged ? 14 : 10,
                        enemy.Enraged ? 360f / 14f : 36f, 6.6f, 12f);
                    BlinkSeraph(enemy);
                    break;
                case EnemyAttack.Ray:
                    if (SegmentHits(enemy.Position, enemy.Target, PlayerPosition, enemy.Radius * 0.58f + PlayerRadius))
                        HurtFromEnemy(19f, enemy.Position);
                    EmitTrace(enemy.Position, enemy.Target, enemy.Tint);
                    if (enemy.Enraged)
                        HostileFan(enemy, toward, 3, 19f, 9.7f, 10f);
                    break;
            }

            enemy.Attacks++;
            Recover(enemy);
        }

        private float TelegraphRadius(Enemy enemy) => enemy.Attack switch
        {
            EnemyAttack.Bite => 0.78f,
            EnemyAttack.Leap => 1.22f,
            EnemyAttack.Quake => enemy.Enraged ? 2.38f : 1.90f,
            EnemyAttack.Thorns => enemy.Enraged ? 1.43f : 1.22f,
            _ => 0f
        };

        private void DamageAt(Vector2 point, float radius, float damage, Color color)
        {
            EmitFx(point, radius * 2f, color, 0.33f);
            if ((PlayerPosition - point).sqrMagnitude <= radius * radius)
                HurtFromEnemy(damage, point);
        }

        private void HostileFan(Enemy enemy, Vector2 direction, int count, float spacing, float speed, float damage)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 ray = Rotate(direction, (i - (count - 1) * 0.5f) * spacing);
                Fire(ShotKind.Hostile, enemy.Position + ray * enemy.Radius * 0.65f, ray, speed, 24f, damage);
            }
        }

        private void DropBramble(Vector2 position, float radius)
        {
            position = ClampToRoom(position, 0.25f);
            Fire(ShotKind.Bramble, position, Vector2.zero, 0f, 3.8f, 12f, width: radius);
        }

        private void BlinkSeraph(Enemy enemy)
        {
            Vector2 offset = enemy.Position - center;
            Vector2 destination = ClampToRoom(center - offset * 0.72f + new Vector2(0.4f, 0.35f), enemy.Radius);
            EmitFx(enemy.Position, 2.2f, enemy.Tint, 0.40f);
            enemy.Position = destination;
            EmitFx(destination, 2.2f, enemy.Tint, 0.40f);
        }

        private void Recover(Enemy enemy)
        {
            enemy.Phase = EnemyPhase.Recover;
            enemy.PhaseLeft = enemy.Kind switch
            {
                MarshEnemyKind.Chaser => 0.46f,
                MarshEnemyKind.Shooter => 1.1f,
                MarshEnemyKind.Charger => 0.82f,
                MarshEnemyKind.ReedStalker => 1.02f,
                MarshEnemyKind.FloodSentry => 1.48f,
                MarshEnemyKind.MireWisp => 1.1f,
                _ => enemy.Enraged ? 0.78f : 1.0f
            };
        }
    }
}

