using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Glassmarsh
{
    public sealed partial class MarshCombat
    {
        private static readonly Color Ink = new(0.08f, 0.10f, 0.14f);
        private static readonly Color Peach = new(1f, 0.44f, 0.34f);
        private static readonly Color Gold = new(1f, 0.73f, 0.36f);
        private static readonly Color Pink = new(0.81f, 0.53f, 0.92f);
        private static readonly Color Amber = new(0.89f, 0.39f, 0.28f);
        private static readonly Color Foam = new(0.35f, 0.82f, 0.91f);
        private static readonly Color Leaf = new(0.72f, 0.85f, 0.35f);
        private static readonly Color Violet = new(0.73f, 0.59f, 0.98f);

        private static readonly string[] KeeperPixels =
        {
            "......####......", ".....#CCCC#.....", "....#CCCCCW#....", "....#CCCCWW#....",
            "....##WWWW##....", "...#ssW#W#s#....", "...#ssWWWWs#....", "...#sCCCCC##....",
            "..#sCCWCCCs##...", "..#sCCCCCCCss#..", "..#sssCCss#ss#..", "...#ssCCss###...",
            "....#ss#ss#.....", "....#ss#ss#.....", "...####.####....", "................"
        };
        private static readonly string[] ChaserPixels =
        {
            "................", "................", "....#......#....", "...#P#....#P#...", "...#PP####PP#...",
            "....#PppppP#....", "..###pPppPp###..", ".#PppppppppppP#.", ".#PpWppppWppP#..", "..#ppp####pp#...",
            "..#PpPppppPpP#..", "..#PpppWWppP#...", "...##pPPPPp#....", "....###..###....", "................",
            "................"
        };
        private static readonly string[] CasterPixels =
        {
            "................", "......#W#.......", ".....#WWW#......", "....#vWVvv#.....", "...#vVVVVvv#....",
            "..#VVVVVVVVv#...", ".#VVVv#v#vVv#...", ".#vVVvWvWvv#....", "..#vvvvvvv#.....", "...#vVVVVv#.....",
            "....#VvVv#......", "...#vVVVVv#.....", "..#VvvVVvvV#....", "...##VVVV##.....", ".....####.......",
            "................"
        };
        private static readonly string[] ChargerPixels =
        {
            "................", "...........#....", "..........#W#...", "........##WW#...", "....####GGWG#...",
            "...#GgGGGGG##.#.", "..#GgGGGgGG#.#W#", ".#gGGGGgGGG##W#.", ".#gGggGGGGGGW#..", ".#GGGGGGgGWG#...",
            "..#gGGgGGGG##...", "...#GGgGGG#.....", "...#g###g#......", "...###.###......", "................",
            "................"
        };
        private static readonly string[] BossPixels =
        {
            "......####......", ".....#WWWW#.....", "....#WGggGW#....", "...#WGgGGgGW#...",
            "..#WGgGggGgGW#..", "..#WGgWGgGgGW#..", "..#WGgWGgGgGW#..", "..#WGgWGgGgGW#..",
            ".#WGggGGGGgGGW#.", ".#WGGGGGGGGGGW#.", "#WWWWWWWWWWWWWW#", "#GggggggggggggG#",
            ".##pVV#vv#VVp##.", "...##vVWVV##....", "....#vwWWv#.....", ".....#####......"
        };

        private static readonly string[] StalkerPixels =
        {
            "................", "..#..........#..", "..#l#......#l#..", "...#l#....#l#...",
            "....#L####L#....", "....#LLLLLL#....", "...#lLWLLWLl#...", "..#lLLLLLLLLl#..",
            "..#llLLLLLLll#..", "...#llWWWWll#...", "..##llllll##....", "..#LL####LL#....",
            ".#LL#....#LL#...", ".###......###...", "................", "................"
        };

        private static readonly string[] SentryPixels =
        {
            "................", "......####......", ".....#TTTT#.....", "....#TTWWTT#....",
            "....#tTWWTt#....", "...##tTTTTt##...", ".##tttttttttt##.", ".#TTTttttttTTT#.",
            ".#TWWTTTTTTWWT#.", ".#TTTttttttTTT#.", "..###tttttt###..", "....#tttttt#....",
            "...#TTTttTTT#...", "..############..", "................", "................"
        };

        private static readonly string[] WispPixels =
        {
            "................", ".....##.........", "....#QQ##.......", "...#QWWQq#......",
            "..#QWWQQqq#.....", "..#QQQQqqqq#....", "...##qqqqqqq#...", ".....#qqQQqq#...",
            "......##qQQQ#...", ".......#qqQQ#...", ".......#qQQ#....", "......#qQQ#.....",
            "....##q###......", "....###.........", "................", "................"
        };

        private static readonly string[] TitanPixels =
        {
            "...##......##...", "..#TT##..##TT#..", ".#TTtt####ttTT#.", ".#Tt#TTTTTT#tT#.",
            ".#t#TTWTTWTT#t#.", "..#tTTWTTWTTt#..", ".#tTTTTTTTTTTt#.", "#tTTTTTwwTTTTTt#",
            "#ttTTTwwwwTTTtt#", "#tTTTTTwwTTTTTt#", "#tTTttttttttTTt#", ".#ttTTTTTTTTtt#.",
            "..#TTttttttTT#..", "..#TT##..##TT#..", ".####......####.", "................"
        };

        private static readonly string[] MatronPixels =
        {
            ".......##.......", "....#..#L#..#...", "...#L#.#LL##L#..", "..#LL##lLL#Ll#..",
            "..#lLLLLLLLLl#..", "...#lLLWWLLl#...", "....#LLWWLL#....", "...#lLLppLLl#...",
            "..#lLLLLLLLLl#..", ".#lLLlLLLLlLLl#.", "..#Ll#lLLl#lL#..", "...##lLLLLl##...",
            "...#lLLLLLLl#...", "..#lLL####LLl#..", "...###....###...", "................"
        };

        private static readonly string[] SeraphPixels =
        {
            ".......##.......", "......#WW#......", "..#..#WQQW#..#..", ".#Q#.#QWWQ#.#Q#.",
            "#Qqq##QQQQ##qqQ#", "#QQQ#qQWWQq#QQQ#", ".#QQqqQWWQqqQQ#.", "..#QQqQQQQqQQ#..",
            "...#QQqqqqQQ#...", "..#qqQQQQQQqq#..", ".#qqQQQwwQQQqq#.", "..###qQwwQq###..",
            ".....#qQQq#.....", "......#qq#......", ".......##.......", "................"
        };

        private readonly List<Object> ownedArt = new();
        private readonly List<Fx> effects = new();
        private readonly Stack<Fx> fxPool = new();
        private Sprite slab, diamond, disc, ring, slash, wideSlash, shadow;
        private Sprite chaserGlyph, casterGlyph, chargerGlyph, bossGlyph;
        private Sprite stalkerGlyph, sentryGlyph, wispGlyph, titanGlyph, matronGlyph, seraphGlyph;
        private Material unlit;
        private AudioSource audioSource;
        private AudioClip[] cues;

        private enum Sound { Attack, Hit, Hurt, Dodge, Boon, Bell, Enrage }

        private sealed class Actor
        {
            public Transform Anchor;
            public SpriteRenderer Body, Shadow, Gauge, Fill;
            public float Scale;
        }

        private sealed class Fx
        {
            public SpriteRenderer Art;
            public float Age, Lifetime, Size, Growth;
            public Color Tint;
            public Vector2 Velocity, Aspect;
        }

        private void InitializeArt()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (!shader)
                shader = Shader.Find("Sprites/Default");
            if (shader)
            {
                unlit = new Material(shader);
                ownedArt.Add(unlit);
            }

            slab = Canvas("Solid", 4, (_, _) => Color.white);
            diamond = Canvas("Cut crystal", 16, (x, y) =>
                Mathf.Abs(x) + Mathf.Abs(y) < 0.95f ? Color.white : Color.clear);
            disc = Canvas("Spinning glass disc", 24, (x, y) =>
            {
                float distance = Mathf.Sqrt(x * x + y * y);
                return distance switch
                {
                    > 0.94f => Color.clear,
                    > 0.69f => Color.white,
                    > 0.48f => new Color(1f, 1f, 1f, 0.25f),
                    < 0.18f => Color.white,
                    _ => Color.clear
                };
            });
            ring = Canvas("Impact ring", 32, (x, y) =>
            {
                float distance = Mathf.Sqrt(x * x + y * y);
                return distance is > 0.78f and < 1f ? Color.white : Color.clear;
            });
            slash = MakeBladeArc("Blade arc", BladeHalfArc);
            wideSlash = MakeBladeArc("Long Edge arc", LongEdgeHalfArc);
            shadow = Canvas("Ground shadow", 16, (x, y) =>
                new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 1f, Mathf.Sqrt(x * x + y * y)))));

            chaserGlyph = Glyph("Mudskitter", ChaserPixels);
            casterGlyph = Glyph("Sporecaster", CasterPixels);
            chargerGlyph = Glyph("Glass Tusk", ChargerPixels);
            bossGlyph = Glyph("Bell Warden", BossPixels);
            stalkerGlyph = Glyph("Reed Stalker", StalkerPixels);
            sentryGlyph = Glyph("Flood Sentry", SentryPixels);
            wispGlyph = Glyph("Mire Wisp", WispPixels);
            titanGlyph = Glyph("Flood Titan", TitanPixels);
            matronGlyph = Glyph("Briar Matron", MatronPixels);
            seraphGlyph = Glyph("Glass Seraph", SeraphPixels);

            audioSource = root.gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 0.36f;
            cues = new[]
            {
                Tone("Cut", 0.13f, 490f, 165f, 0.6f),
                Tone("Glass chip", 0.10f, 690f, 395f, 0.38f),
                Tone("Keeper hurt", 0.23f, 195f, 78f, 0.75f),
                Tone("Slip", 0.15f, 135f, 440f, 0.40f),
                Tone("Boon", 0.38f, 435f, 845f, 0.15f),
                Tone("Bell", 0.46f, 154f, 123f, 0.25f),
                Tone("Shell shatter", 0.68f, 184f, 66f, 0.78f)
            };
        }

        private Sprite MakeBladeArc(string title, float halfAngle)
        {
            return Canvas(title, 64, (x, y) =>
            {
                float distance = Mathf.Sqrt(x * x + y * y);
                float angle = Mathf.Abs(Mathf.Atan2(y, x) * Mathf.Rad2Deg);
                if (distance > 1f || angle > halfAngle || distance < 0.35f)
                    return Color.clear;
                float alpha = distance > 0.86f
                    ? 1f
                    : Mathf.SmoothStep(0f, 0.75f, Mathf.InverseLerp(0.35f, 1f, distance));
                return new Color(1f, 1f, 1f, alpha * Mathf.InverseLerp(halfAngle, halfAngle * 0.60f, angle));
            });
        }

        private Sprite Glyph(string title, string[] rows)
        {
            int size = rows.Length;
            Color32[] pixels = new Color32[size * size];
            for (int row = 0; row < size; row++)
            {
                for (int col = 0; col < size; col++)
                {
                    pixels[(size - 1 - row) * size + col] = rows[row][col] switch
                    {
                        '#' => Ink,
                        'W' => new Color(1f, 0.91f, 0.72f),
                        'w' => new Color(0.79f, 0.66f, 0.48f),
                        'C' => new Color(0.34f, 0.81f, 0.71f),
                        's' => new Color(0.16f, 0.41f, 0.42f),
                        'P' => Peach,
                        'p' => new Color(0.64f, 0.25f, 0.29f),
                        'V' => Pink,
                        'v' => new Color(0.45f, 0.28f, 0.55f),
                        'G' => Gold,
                        'g' => Amber,
                        'T' => Foam,
                        't' => new Color(0.19f, 0.36f, 0.63f),
                        'L' => Leaf,
                        'l' => new Color(0.35f, 0.48f, 0.27f),
                        'Q' => Violet,
                        'q' => new Color(0.41f, 0.31f, 0.72f),
                        _ => Color.clear
                    };
                }
            }
            return CreateTextureSprite(title, size, pixels);
        }

        private Sprite Canvas(string title, int size, Func<float, float, Color> fill)
        {
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = fill((x + 0.5f) * 2f / size - 1f, (y + 0.5f) * 2f / size - 1f);
            return CreateTextureSprite(title, size, pixels);
        }

        private Sprite CreateTextureSprite(string title, int size, Color32[] pixels)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = title,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size, 0, SpriteMeshType.FullRect);
            sprite.name = title;
            ownedArt.Add(sprite);
            ownedArt.Add(texture);
            return sprite;
        }

        private SpriteRenderer CreateSprite(string title, Transform parent, Sprite sprite, int order, Color tint)
        {
            SpriteRenderer renderer = new GameObject(title).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = tint;
            if (unlit)
                renderer.sharedMaterial = unlit;
            return renderer;
        }

        private Actor MakeActor(string title, Sprite sprite, float size, Color tint, bool enemy)
        {
            Actor actor = new Actor
            {
                Anchor = new GameObject(title).transform,
                Scale = size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y)
            };
            actor.Anchor.SetParent(root, false);
            actor.Shadow = CreateSprite("Shadow", actor.Anchor, shadow, 12, new Color(0.04f, 0.05f, 0.065f, 0.8f));
            actor.Shadow.transform.localPosition = new Vector3(0f, -size * 0.27f);
            actor.Shadow.transform.localScale = new Vector3(size * 1.3f, size * 0.38f, 1f);
            actor.Body = CreateSprite("Body", actor.Anchor, sprite, enemy ? 20 : 22, tint);
            actor.Body.transform.localScale = Vector3.one * actor.Scale;

            if (enemy)
            {
                actor.Gauge = CreateSprite("Health background", actor.Anchor, slab, 21, Ink);
                actor.Gauge.transform.localPosition = new Vector3(0f, size * 0.58f);
                actor.Gauge.transform.localScale = new Vector3(size * 0.76f, 0.09f, 1f);
                actor.Fill = CreateSprite("Health", actor.Anchor, slab, 22, Peach);
                actor.Fill.transform.localPosition = actor.Gauge.transform.localPosition;
                actor.Fill.transform.localScale = actor.Gauge.transform.localScale;
            }
            return actor;
        }

        private void UpdatePlayerArt(Vector2 move)
        {
            player.Anchor.position = PlayerPosition;
            player.Body.flipX = direction.x < -0.05f;
            float stride = move.sqrMagnitude > 0.01f ? 0.055f * Mathf.Abs(Mathf.Sin(clock * 18f)) : 0.02f * Mathf.Sin(clock * 3.5f);
            player.Body.transform.localPosition = new Vector3(0f, stride);
            player.Body.transform.localRotation = Quaternion.Euler(0f, 0f, dash > 0f ? -dashDirection.x * 14f : -move.x * 6f);
            bool flashing = clock < hurtUntil && Mathf.FloorToInt(clock * 22f) % 2 == 0;
            player.Body.color = flashing ? Peach : clock < guardUntil ? Color.Lerp(Color.white, weapon.tint, 0.6f) : Color.white;
            sight.transform.position = PlayerPosition + direction * 0.64f;
            sight.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            sight.color = weapon.tint;
        }

        private void UpdateEnemyArt(Enemy enemy, Vector2 toward)
        {
            Actor art = enemy.Art;
            art.Anchor.position = enemy.Position;
            if (Mathf.Abs(toward.x) > 0.06f)
                art.Body.flipX = toward.x < 0f;
            float bob = Mathf.Sin(clock * (enemy.Phase == EnemyPhase.Move ? 12f : 5f) + enemy.Offset) * 0.045f;
            bool telegraphing = enemy.Phase is EnemyPhase.Windup or EnemyPhase.Enrage;
            float pulse = telegraphing ? 1f + 0.09f * Mathf.Sin(clock * 35f) : 1f;
            art.Body.transform.localPosition = new Vector3(0f, bob);
            art.Body.transform.localScale = Vector3.one * (art.Scale * pulse);
            Color normalTint = enemy.Enraged ? Color.Lerp(Peach, enemy.Tint, 0.3f) : Color.white;
            art.Body.color = clock < enemy.HitUntil ? new Color(1f, 0.92f, 0.74f) : normalTint;
            art.Gauge.enabled = enemy.Health < enemy.MaxHealth;
            art.Fill.enabled = art.Gauge.enabled;
            float width = art.Gauge.transform.localScale.x;
            float fraction = Mathf.Clamp01(enemy.Health / enemy.MaxHealth);
            art.Fill.transform.localScale = new Vector3(width * fraction, 0.09f, 1f);
            art.Fill.transform.localPosition = new Vector3(-width * (1f - fraction) * 0.5f, art.Gauge.transform.localPosition.y);
            art.Fill.color = enemy.Tint;

            enemy.Warning.gameObject.SetActive(enemy.Phase == EnemyPhase.Windup);
            if (enemy.Phase != EnemyPhase.Windup)
                return;

            Vector2 delta = enemy.Target - enemy.Position;
            float radius = TelegraphRadius(enemy);
            bool circle = radius > 0f;
            float warningWidth = enemy.Attack switch
            {
                EnemyAttack.Charge => enemy.Radius * 1.84f,
                EnemyAttack.Ray => enemy.Radius * 1.35f,
                EnemyAttack.Tidewall => 0.8f,
                _ => 0.1f
            };
            enemy.Warning.sprite = circle ? ring : slab;
            enemy.Warning.transform.localPosition = circle ? delta : delta * 0.5f;
            enemy.Warning.transform.localRotation = Quaternion.Euler(0f, 0f, circle ? 0f : Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            enemy.Warning.transform.localScale = circle
                ? new Vector3(radius * 2f, radius * 2f, 1f)
                : new Vector3(delta.magnitude, warningWidth, 1f);
            Color tint = enemy.Tint;
            tint.a = 0.40f + 0.17f * Mathf.Sin(clock * 27f);
            enemy.Warning.color = tint;
        }

        private void SetupShotArt(Shot shot)
        {
            bool hostile = shot.Kind == ShotKind.Hostile;
            shot.Art.gameObject.name = shot.Kind.ToString();
            shot.Art.sprite = shot.Kind switch
            {
                ShotKind.Disc or ShotKind.Orbit => disc,
                ShotKind.Mine or ShotKind.Bramble or ShotKind.Wave => ring,
                _ => diamond
            };
            shot.Art.color = hostile ? Peach : shot.Kind == ShotKind.Bramble ? new Color(Leaf.r, Leaf.g, Leaf.b, 0.65f) : weapon.tint;
            shot.Art.transform.localScale = shot.Kind switch
            {
                ShotKind.Arrow => new Vector3(0.72f, 0.15f, 1f),
                ShotKind.Disc => Vector3.one * (shot.Width * 2.5f),
                ShotKind.Echo => new Vector3(0.47f, 0.19f, 1f),
                ShotKind.Orbit => new Vector3(0.5f, 0.5f, 1f),
                ShotKind.Pellet => new Vector3(0.32f, shot.Width * 1.9f, 1f),
                ShotKind.Mine or ShotKind.Bramble => new Vector3(shot.Width * 2f, shot.Width * 2f, 1f),
                ShotKind.Wave => new Vector3(0.52f, shot.Width * 2.1f, 1f),
                _ => new Vector3(0.34f, Mathf.Max(0.23f, shot.Width * 2f), 1f)
            };
            shot.Art.gameObject.SetActive(true);
            UpdateShotArt(shot, 0f);
        }

        private void UpdateShotArt(Shot shot, float dt)
        {
            shot.Art.transform.position = shot.Position;
            shot.Angle = shot.Kind is ShotKind.Disc or ShotKind.Orbit
                ? shot.Angle + dt * 390f
                : Mathf.Atan2(shot.Direction.y, shot.Direction.x) * Mathf.Rad2Deg;
            if (shot.Kind == ShotKind.Pellet)
                shot.Art.transform.localScale = new Vector3(0.32f, shot.Width * 1.9f, 1f);
            if (shot.Kind == ShotKind.Mine)
            {
                Color marker = weapon.tint;
                marker.a = shot.Age < shot.Curve ? 0.35f : 0.65f + 0.25f * Mathf.Sin(shot.Age * 18f);
                shot.Art.color = marker;
            }
            shot.Art.transform.rotation = Quaternion.Euler(0f, 0f, shot.Angle);
        }

        private void EmitArc(Vector2 position, Vector2 direction, float reach, bool wide)
        {
            Fx item = AddFx(wide ? wideSlash : slash, position, reach * 2f, weapon.tint, 0.23f, 0.04f, Vector2.zero);
            item.Art.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        private void EmitTrace(Vector2 from, Vector2 to, Color tint)
        {
            Vector2 offset = to - from;
            Fx trace = AddFx(slab, (from + to) * 0.5f, 1f, tint, 0.19f, 0f, Vector2.zero);
            trace.Aspect = new Vector2(offset.magnitude, 0.12f);
            trace.Art.transform.localScale = new Vector3(trace.Aspect.x, trace.Aspect.y, 1f);
            trace.Art.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg);
        }

        private void EmitFx(Vector2 position, float size, Color tint, float lifetime) =>
            AddFx(ring, position, size, tint, lifetime, 0.75f, Vector2.zero);

        private void Burst(Vector2 position, Color tint, float size)
        {
            EmitFx(position, size, tint, 0.34f);
            for (int i = 0; i < 6; i++)
            {
                Vector2 radial = Rotate(Vector2.right, i * 60f + clock * 91f);
                AddFx(diamond, position + radial * size * 0.1f, 0.14f, tint, 0.33f, -0.88f, radial * size * 2.8f);
            }
        }

        private Fx AddFx(Sprite sprite, Vector2 position, float size, Color tint, float lifetime, float growth, Vector2 velocity)
        {
            Fx item = fxPool.Count > 0 ? fxPool.Pop() : new Fx
            {
                Art = CreateSprite("Combat effect", root, sprite, 30, tint)
            };
            item.Age = 0f;
            item.Lifetime = lifetime;
            item.Tint = tint;
            item.Size = size;
            item.Growth = growth;
            item.Velocity = velocity;
            item.Aspect = Vector2.one;
            item.Art.sprite = sprite;
            item.Art.color = tint;
            item.Art.transform.SetPositionAndRotation(position, Quaternion.identity);
            item.Art.transform.localScale = new Vector3(size, size, 1f);
            item.Art.gameObject.SetActive(true);
            effects.Add(item);
            return item;
        }

        private void UpdateFx(float dt)
        {
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                Fx item = effects[i];
                item.Age += dt;
                float progress = item.Age / item.Lifetime;
                if (progress >= 1f)
                {
                    ReleaseFx(i);
                    continue;
                }

                float size = item.Size * (1f + progress * item.Growth);
                item.Art.transform.localScale = new Vector3(size * item.Aspect.x, size * item.Aspect.y, 1f);
                item.Art.transform.position += (Vector3)(item.Velocity * (dt * (1f - progress)));
                Color tint = item.Tint;
                tint.a *= 1f - progress * progress;
                item.Art.color = tint;
            }
        }

        private void ReleaseFx(int index)
        {
            Fx item = effects[index];
            item.Art.gameObject.SetActive(false);
            fxPool.Push(item);
            effects.RemoveAt(index);
        }

        private void ClearFx()
        {
            for (int i = effects.Count - 1; i >= 0; i--)
                ReleaseFx(i);
        }

        private void PlayCue(Sound sound) => audioSource.PlayOneShot(cues[(int)sound]);

        private AudioClip Tone(string title, float duration, float start, float end, float overtone)
        {
            const int sampleRate = 22050;
            float[] wave = new float[Mathf.CeilToInt(duration * sampleRate)];
            float phase = 0f;
            for (int i = 0; i < wave.Length; i++)
            {
                float progress = i / (float)wave.Length;
                phase += Mathf.Lerp(start, end, progress) * (2f * Mathf.PI / sampleRate);
                float envelope = Mathf.Min(1f, progress * 85f) * Mathf.Pow(1f - progress, 2.4f);
                wave[i] = (Mathf.Sin(phase) + overtone * Mathf.Sin(phase * 2.27f)) * (0.32f * envelope);
            }

            AudioClip clip = AudioClip.Create(title, wave.Length, 1, sampleRate, false);
            clip.SetData(wave, 0);
            ownedArt.Add(clip);
            return clip;
        }
    }
}

