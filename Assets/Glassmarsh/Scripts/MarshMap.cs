using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace Glassmarsh
{
    public enum MarshAreaKind { Start, Patrol, Gauntlet, Cache, Gate, Boss }

    public sealed class MarshBiome
    {
        public int Index { get; }
        public string Name { get; }
        public string Description { get; }
        public string BossName { get; }
        public MarshEnemyKind BossKind { get; }
        public Color32 Water { get; }
        public Color32 Floor { get; }
        public Color32 Accent { get; }
        public float GateHeal { get; }

        internal MarshBiome(int index, string name, string description, string bossName, MarshEnemyKind bossKind,
            Color32 water, Color32 floor, Color32 accent, float gateHeal)
        {
            Index = index;
            Name = name;
            Description = description;
            BossName = bossName;
            BossKind = bossKind;
            Water = water;
            Floor = floor;
            Accent = accent;
            GateHeal = gateHeal;
        }
    }

    public sealed class MarshArea
    {
        public int Id { get; }
        public string Name { get; }
        public string Description { get; }
        public MarshAreaKind Kind { get; }
        public Vector2 Center => Bounds.center;
        public Rect Bounds { get; }
        public bool GrantsSeal { get; }
        public MarshBiome Biome { get; }
        public int Depth { get; }

        internal MarshArea(int id, string name, string description, MarshAreaKind kind, Rect bounds, bool grantsSeal,
            MarshBiome biome, int depth)
        {
            Id = id;
            Name = name;
            Description = description;
            Kind = kind;
            Bounds = bounds;
            GrantsSeal = grantsSeal;
            Biome = biome;
            Depth = depth;
        }
    }

    public readonly struct MarshLink
    {
        public int A { get; }
        public int B { get; }

        public MarshLink(int a, int b)
        {
            A = a;
            B = b;
        }

        public int Other(int room) => room == A ? B : room == B ? A : -1;
    }

    public sealed class MarshMap
    {
        public const int Landing = 0;
        public const int Fork = 1;
        public const int Causeway = 2;
        public const int Pools = 3;
        public const int Gardens = 4;
        public const int Reliquary = 5;
        public const int Gate = 6;
        public const int Heart = 7;
        public const int BiomeCount = 4;

        private static readonly ProfilerMarker GenerateMarker = new("Glassmarsh.Map.Generate");
        private static readonly MarshBiome[] Biomes =
        {
            new(0, "The Siltworks", "Reed-cut channels link the flooded stonework.", "Bell Warden", MarshEnemyKind.Boss,
                new Color32(8, 24, 33, 255), new Color32(44, 81, 80, 255), new Color32(130, 175, 153, 255), 24f),
            new(1, "Flooded Archive", "Sunken machinery guards the old floodgates.", "Flood Titan", MarshEnemyKind.FloodTitan,
                new Color32(9, 22, 43, 255), new Color32(42, 76, 112, 255), new Color32(126, 206, 234, 255), 30f),
            new(2, "Thornfen", "Overgrown pathways funnel packs of hunters.", "Briar Matron", MarshEnemyKind.BriarMatron,
                new Color32(20, 25, 16, 255), new Color32(68, 88, 51, 255), new Color32(191, 207, 111, 255), 36f),
            new(3, "Prism Reach", "Shards drift above the glass-walled ruin.", "Glass Seraph", MarshEnemyKind.GlassSeraph,
                new Color32(25, 15, 39, 255), new Color32(79, 52, 109, 255), new Color32(213, 157, 239, 255), 42f)
        };

        private static readonly string[][] RoomNames =
        {
            new[] { "Drift Landing", "Lantern Fork", "Crown Causeway", "Silt Pools", "Mirror Gardens", "Drowned Reliquary",
                "Lantern Gate", "Heart of Glass" },
            new[] { "Reading Steps", "Index Hall", "Sentry Stacks", "Sluice Shelves", "Intake Galleries", "Sealed Vault",
                "Pressure Lock", "Titan Reservoir" },
            new[] { "Root Landing", "Forked Briar", "Huntsman's Cut", "Fern Glade", "Pollen Court", "Hunter's Store",
                "Green Gate", "Matron's Grove" },
            new[] { "Fractured Quay", "Split Light", "Refractor Bridge", "Shard Banks", "Focusing Court", "Gleam Reliquary",
                "Spectrum Gate", "The Last Lens" }
        };

        private static readonly string[][] RouteNotes =
        {
            new[] { "A crowded ambush guards a seal.", "A longer trail through two fights with more rewards.", "An elite ambush guards salvage." },
            new[] { "Crossfire in a narrow hall guards the short route's seal.", "Broad shelves offer room to evade the sentries.", "Optional vault with concentrated sentry fire." },
            new[] { "Fast hunters can flank at close range.", "Open glades provide room to kite the hunters.", "Optional hunt with the fen's heaviest pack." },
            new[] { "Wisps and sentries guard a seal across the bridge.", "A wider path with two volleys of defenders.", "Optional skirmish with wisps at every angle." }
        };

        public int Seed { get; }
        public int Depth { get; }
        public MarshBiome Biome { get; }
        public IReadOnlyList<MarshArea> Areas { get; }
        public IReadOnlyList<MarshLink> Links { get; }
        public MarshArea Start => Areas[Landing];
        public MarshArea Boss => Areas[Heart];

        private MarshMap(int seed, int depth, MarshBiome biome, MarshArea[] areas, MarshLink[] links)
        {
            Seed = seed;
            Depth = depth;
            Biome = biome;
            Areas = Array.AsReadOnly(areas);
            Links = Array.AsReadOnly(links);
        }

        public static MarshMap Generate(int seed, int depth = 0)
        {
            using var sample = GenerateMarker.Auto();
            if (depth < 0)
                throw new ArgumentOutOfRangeException(nameof(depth));
            MarshBiome biome = Biomes[depth % BiomeCount];
            var random = new System.Random(unchecked(seed ^ depth * 73856093));
            int side = random.Next(2) == 0 ? -1 : 1;
            int cacheEntrance = random.Next(2) == 0 ? Pools : Gardens;
            if (biome.Index is 1 or 3 && random.Next(3) == 0)
                cacheEntrance = Causeway;
            var names = RoomNames[biome.Index];
            var notes = RouteNotes[biome.Index];
            float longRouteWidth = biome.Index is 1 or 2 ? 2f : 0f;
            float shortRouteWidth = biome.Index is 1 or 3 ? -2f : 0f;
            float cacheNorthing = cacheEntrance == Pools ? 3f : cacheEntrance == Gardens ? 38f : 24f;
            float cacheEasting = (cacheEntrance == Causeway ? 83f : -83f) * side;

            var areas = new[]
            {
                Make(Landing, "Follow the marked exit to " + names[Fork] + ".", MarshAreaKind.Start, 0, -40, 18, 11),
                Make(Fork, "Both trails lead to " + names[Gate] + ".", MarshAreaKind.Patrol, 0, 0, 19, 11),
                Make(Causeway, notes[0], MarshAreaKind.Gauntlet, 43 * side, 24, 17 + shortRouteWidth, 10, true),
                Make(Pools, notes[1], MarshAreaKind.Patrol, -43 * side, -4, 20 + longRouteWidth, 11),
                Make(Gardens, "The long route's seal is here.", MarshAreaKind.Patrol, -43 * side, 37, 19 + longRouteWidth, 12, true),
                Make(Reliquary, notes[2], MarshAreaKind.Cache, cacheEasting, cacheNorthing, 18, 11),
                Make(Gate, "Rest here, then use a seal to enter " + names[Heart] + ".", MarshAreaKind.Gate, 0, 58, 17, 10),
                Make(Heart, "Defeat the " + biome.BossName + ".", MarshAreaKind.Boss, 0, 98, 21 + biome.Index, 12 + biome.Index * 0.5f)
            };
            var links = new[]
            {
                new MarshLink(Landing, Fork),
                new MarshLink(Fork, Causeway),
                new MarshLink(Fork, Pools),
                new MarshLink(Causeway, Gate),
                new MarshLink(Pools, Gardens),
                new MarshLink(Gardens, Gate),
                new MarshLink(cacheEntrance, Reliquary),
                new MarshLink(Gate, Heart)
            };
            return new MarshMap(seed, depth, biome, areas, links);

            MarshArea Make(int id, string description, MarshAreaKind kind, float x, float y,
                float width, float height, bool grantsSeal = false)
            {
                var center = new Vector2(x + Range(random, -2f, 2f), y + Range(random, -2f, 2f));
                var size = new Vector2(width + Range(random, -0.7f, 0.7f), height + Range(random, -0.45f, 0.45f));
                return new MarshArea(id, names[id], description, kind, new Rect(center - size * 0.5f, size), grantsSeal, biome, depth);
            }
        }

        internal static float Range(System.Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());
    }

    public static class MarshEncounters
    {
        private const MarshEnemyKind Skitter = MarshEnemyKind.Chaser;
        private const MarshEnemyKind Caster = MarshEnemyKind.Shooter;
        private const MarshEnemyKind Tusk = MarshEnemyKind.Charger;
        private const MarshEnemyKind Sentry = MarshEnemyKind.FloodSentry;
        private const MarshEnemyKind Stalker = MarshEnemyKind.ReedStalker;
        private const MarshEnemyKind Wisp = MarshEnemyKind.MireWisp;

        private static readonly MarshEnemyKind[][][][] Waves =
        {
            new[]
            {
                Array.Empty<MarshEnemyKind[]>(),
                new[] { new[] { Skitter, Skitter, Caster, Skitter }, new[] { Caster, Skitter, Caster, Skitter } },
                new[] { new[] { Tusk, Caster, Skitter, Caster, Tusk }, new[] { Tusk, Caster, Skitter, Tusk, Caster, Tusk } },
                new[] { new[] { Skitter, Caster, Skitter, Skitter }, new[] { Caster, Skitter, Caster, Skitter, Skitter } },
                new[] { new[] { Caster, Skitter, Tusk, Skitter }, new[] { Caster, Tusk, Skitter, Caster, Skitter }, new[] { Skitter, Caster, Tusk, Caster, Skitter } },
                new[] { new[] { Tusk, Caster, Skitter, Tusk, Caster }, new[] { Caster, Tusk, Skitter, Caster, Tusk }, new[] { Tusk, Caster, Skitter, Caster, Tusk, Skitter } },
                Array.Empty<MarshEnemyKind[]>()
            },
            new[]
            {
                Array.Empty<MarshEnemyKind[]>(),
                new[] { new[] { Sentry, Skitter, Caster, Skitter }, new[] { Sentry, Skitter, Sentry, Caster } },
                new[] { new[] { Tusk, Sentry, Skitter, Caster, Sentry }, new[] { Sentry, Caster, Tusk, Sentry, Tusk } },
                new[] { new[] { Sentry, Skitter, Stalker, Skitter }, new[] { Sentry, Sentry, Caster, Skitter } },
                new[] { new[] { Sentry, Skitter, Tusk, Caster }, new[] { Caster, Skitter, Tusk, Sentry, Sentry }, new[] { Sentry, Stalker, Caster, Sentry, Tusk } },
                new[] { new[] { Sentry, Caster, Tusk, Sentry, Skitter }, new[] { Sentry, Tusk, Sentry, Caster, Stalker }, new[] { Sentry, Stalker, Caster, Sentry, Tusk, Sentry } },
                Array.Empty<MarshEnemyKind[]>()
            },
            new[]
            {
                Array.Empty<MarshEnemyKind[]>(),
                new[] { new[] { Stalker, Skitter, Skitter, Caster }, new[] { Stalker, Stalker, Skitter, Caster } },
                new[] { new[] { Stalker, Tusk, Stalker, Caster, Stalker }, new[] { Tusk, Stalker, Stalker, Skitter, Stalker, Tusk } },
                new[] { new[] { Stalker, Skitter, Wisp, Skitter }, new[] { Stalker, Stalker, Caster, Skitter, Skitter } },
                new[] { new[] { Wisp, Stalker, Tusk, Skitter }, new[] { Stalker, Tusk, Stalker, Skitter, Caster }, new[] { Stalker, Wisp, Stalker, Stalker, Caster } },
                new[] { new[] { Stalker, Tusk, Stalker, Wisp, Caster }, new[] { Tusk, Stalker, Stalker, Wisp, Stalker }, new[] { Stalker, Caster, Tusk, Wisp, Stalker, Stalker } },
                Array.Empty<MarshEnemyKind[]>()
            },
            new[]
            {
                Array.Empty<MarshEnemyKind[]>(),
                new[] { new[] { Wisp, Sentry, Skitter, Caster }, new[] { Wisp, Stalker, Wisp, Sentry } },
                new[] { new[] { Wisp, Sentry, Sentry, Wisp, Tusk }, new[] { Sentry, Wisp, Tusk, Stalker, Sentry, Wisp } },
                new[] { new[] { Wisp, Sentry, Stalker, Skitter }, new[] { Wisp, Sentry, Caster, Wisp, Stalker } },
                new[] { new[] { Sentry, Stalker, Tusk, Wisp }, new[] { Sentry, Wisp, Stalker, Sentry, Caster }, new[] { Wisp, Tusk, Sentry, Wisp, Wisp } },
                new[] { new[] { Wisp, Sentry, Tusk, Wisp, Wisp }, new[] { Sentry, Wisp, Stalker, Wisp, Sentry }, new[] { Wisp, Tusk, Sentry, Wisp, Stalker, Sentry } },
                Array.Empty<MarshEnemyKind[]>()
            }
        };

        public static int WaveCount(MarshArea area) =>
            area.Kind == MarshAreaKind.Boss ? 1 : Waves[area.Biome.Index][area.Id].Length;

        public static IReadOnlyList<MarshSpawn> GetSpawns(MarshArea area, int seed, int wave = 0)
        {
            if (wave < 0 || wave >= WaveCount(area))
                return Array.Empty<MarshSpawn>();
            if (area.Kind == MarshAreaKind.Boss)
            {
                return new[]
                {
                    new MarshSpawn(area.Biome.BossKind, area.Center + new Vector2(0f, area.Bounds.height * 0.27f))
                };
            }

            var random = new System.Random(unchecked(seed * 486187739 + area.Id * 16777619 + wave * 41591 + area.Depth * 262147));
            MarshEnemyKind[] roster = Waves[area.Biome.Index][area.Id][wave];
            var spawns = new MarshSpawn[roster.Length];
            float orientation = MarshMap.Range(random, 0f, 2f * Mathf.PI);
            for (int i = 0; i < roster.Length; i++)
            {
                float angle = orientation + i * (2f * Mathf.PI / roster.Length) + MarshMap.Range(random, -0.16f, 0.16f);
                float distance = MarshMap.Range(random, 0.29f, 0.41f);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 position = area.Center + Vector2.Scale(area.Bounds.size, direction * distance);
                spawns[i] = new MarshSpawn(roster[i], position);
            }
            return spawns;
        }
    }
}
