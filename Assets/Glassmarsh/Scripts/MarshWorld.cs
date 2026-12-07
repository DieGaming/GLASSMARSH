using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace Glassmarsh
{
    public sealed class MarshWorld : MonoBehaviour
    {
        public static readonly Color Water = new Color32(8, 24, 33, 255);
        private static readonly Color DeepWater = new Color32(13, 38, 47, 255);
        private static readonly Color WaterSheen = new Color32(56, 106, 103, 255);
        private static readonly Color ShoreStone = new Color32(23, 40, 54, 255);
        private static readonly Color TileSeam = new Color32(27, 55, 59, 255);
        private static readonly Color ReedTint = new Color32(148, 184, 165, 255);

        private const int PixelsPerUnit = 14;
        private const int RowsPerWarmupFrame = 16;
        private const float WaterMargin = 4f;
        private static readonly ProfilerMarker ShowMarker = new("Glassmarsh.World.ShowArea");
        private static readonly ProfilerMarker GroundMarker = new("Glassmarsh.World.PaintGround");

        private sealed class RoomVisuals
        {
            public readonly GameObject Root;
            public readonly List<Object> Assets = new();
            public long GroundBytes;

            public RoomVisuals(GameObject root) => Root = root;
        }

        private readonly Dictionary<int, RoomVisuals> rooms = new();
        private readonly List<int> unload = new();
        private MarshMap map;
        private Sprite reeds;
        private int current = -1;
        private float nextWarmup;
        private int warming = -1;
        private IEnumerator warmup;

        public int RenderedAreaCount => rooms.Count;
        public long GroundTextureBytes { get; private set; }

        public static GameObject Draw(Transform parent, MarshMap map, Sprite reeds = null)
        {
            var root = new GameObject("Glassmarsh scenery");
            root.transform.SetParent(parent, false);
            var world = root.AddComponent<MarshWorld>();
            world.map = map;
            world.reeds = reeds;
            world.ShowArea(map.Start);
            return root;
        }

        public void ShowArea(MarshArea area)
        {
            if (area.Id == current)
                return;

            using var sample = ShowMarker.Auto();
            current = area.Id;
            IEnumerator pending = current == warming ? warmup : null;
            warmup = null;
            warming = -1;
            nextWarmup = Time.unscaledTime + 0.1f;
            foreach (var room in rooms)
            {
                room.Value.Root.SetActive(room.Key == current);
                if (room.Key != current && !Adjacent(room.Key))
                    unload.Add(room.Key);
            }
            foreach (int id in unload)
            {
                Release(rooms[id]);
                rooms.Remove(id);
            }
            unload.Clear();

            if (rooms.ContainsKey(current))
                return;

            IEnumerator work = pending ?? BakeArea(area);
            while (work.MoveNext())
            {
                // Finish a cold destination before the camera switches to it.
            }
        }

        private bool Adjacent(int id)
        {
            foreach (MarshLink link in map.Links)
                if (link.Other(current) == id)
                    return true;

            return false;
        }

        private void LateUpdate()
        {
            if (current < 0 || Time.unscaledTime < nextWarmup)
                return;

            if (warmup == null)
            {
                foreach (MarshLink link in map.Links)
                {
                    int neighbor = link.Other(current);
                    if (neighbor < 0 || rooms.ContainsKey(neighbor))
                        continue;
                    warming = neighbor;
                    warmup = BakeArea(map.Areas[neighbor]);
                    break;
                }
            }

            if (warmup != null && !warmup.MoveNext())
            {
                warmup = null;
                warming = -1;
            }
        }

        private IEnumerator BakeArea(MarshArea area)
        {
            var random = new System.Random(unchecked(map.Seed * 776531419 + area.Id * 1753 + area.Depth * 3109));
            Vector2 half = area.Bounds.size * 0.5f;
            int width = Mathf.CeilToInt((area.Bounds.width + WaterMargin * 2f) * PixelsPerUnit);
            int height = Mathf.CeilToInt((area.Bounds.height + WaterMargin * 2f) * PixelsPerUnit);
            var pixels = new Color32[width * height];
            var floor = FloorColor(area);
            var inlay = InlayColor(area);
            MarshBiome biome = area.Biome;
            Color water = biome.Water;
            Color deepWater = biome.Index == 0 ? DeepWater : Color.Lerp(water, biome.Floor, 0.36f);
            Color sheen = biome.Index == 0 ? WaterSheen : Color.Lerp(water, biome.Accent, 0.47f);
            Color shore = biome.Index == 0 ? ShoreStone : Color.Lerp(water, biome.Floor, 0.28f);
            Color seam = biome.Index == 0 ? TileSeam : Color.Lerp(water, biome.Floor, 0.42f);
            float offsetX = MarshMap.Range(random, 10f, 500f);
            float offsetY = MarshMap.Range(random, 10f, 500f);
            float ringRadius = Mathf.Min(half.x * 0.63f, half.y * 0.66f);

            var slabNoise = new float[Mathf.CeilToInt(area.Bounds.width / 1.92f) + 2];
            int lastTileRow = int.MinValue;
            int firstTileColumn = 0;
            for (int start = 0; start < height; start += RowsPerWarmupFrame)
            {
                int end = Mathf.Min(start + RowsPerWarmupFrame, height);
                using (GroundMarker.Auto())
                {
                    for (int y = start; y < end; y++)
                    {
                        float fy = (y - (height - 1) * 0.5f) / PixelsPerUnit;
                        float ay = Mathf.Abs(fy);
                        int tileRow = Mathf.FloorToInt((fy + 0.23f) / 1.24f);
                        float shift = tileRow * 0.96f;
                        float tileY = Mathf.Repeat(fy + 0.23f, 1.24f);
                        if (ay <= half.y && tileRow != lastTileRow)
                        {
                            lastTileRow = tileRow;
                            firstTileColumn = Mathf.FloorToInt((-half.x + shift) / 1.92f);
                            for (int tile = 0; tile < slabNoise.Length; tile++)
                                slabNoise[tile] = Mathf.PerlinNoise(offsetX + firstTileColumn + tile, offsetY + tileRow);
                        }

                        for (int x = 0; x < width; x++)
                        {
                            float fx = (x - (width - 1) * 0.5f) / PixelsPerUnit;
                            float ax = Mathf.Abs(fx);
                            float edge = Mathf.Min(half.x - ax, half.y - ay);
                            edge = Mathf.Min(edge, half.x + half.y - ax - ay - 0.24f);
                            float noise = Mathf.PerlinNoise(offsetX + fx * 0.43f, offsetY + fy * 0.58f);
                            if (edge < 0f)
                            {
                                pixels[y * width + x] = PaintWater(fx, fy, edge, noise, water, deepWater, sheen, shore);
                                continue;
                            }

                            float tileX = Mathf.Repeat(fx + shift, 1.92f);
                            int tile = Mathf.FloorToInt((fx + shift) / 1.92f) - firstTileColumn;
                            float shade = 0.72f + 0.19f * slabNoise[tile] + 0.23f * noise;
                            Color stone = floor * shade;
                            stone.a = 1f;
                            if (tileX < 0.065f || tileY < 0.055f)
                                stone = Color.Lerp(stone, seam, 0.52f);
                            if (tileY > 1.15f && noise > 0.43f)
                                stone = Color.Lerp(stone, inlay, 0.08f);

                            pixels[y * width + x] = edge < 0.52f
                                ? PaintBorder(fx, fy, half, edge, noise, stone, inlay, shore)
                                : PaintInlay(area, fx, fy, ringRadius, stone, inlay);
                        }
                    }
                }

                if (end < height)
                    yield return null;
            }

            BuildArea(area, random, pixels, width, height);
        }

        private void BuildArea(MarshArea area, System.Random random, Color32[] pixels, int width, int height)
        {
            var room = new GameObject(area.Name);
            room.SetActive(area.Id == current);
            room.transform.SetParent(transform, false);
            room.transform.position = area.Center;
            var visuals = new RoomVisuals(room);
            rooms.Add(area.Id, visuals);

            Sprite ground = CreateSprite(area.Name + " ground", width, height, pixels, PixelsPerUnit, visuals);
            visuals.GroundBytes = (long)width * height * 4;
            GroundTextureBytes += visuals.GroundBytes;
            MakeSprite(room.transform, "Ground and shallows", ground, Vector2.zero, Vector2.one, Color.white, -20);
            MakeLantern(area, room.transform, visuals);
            PaintReedBanks(area, room.transform, reeds, random);
        }

        private static Color PaintWater(float x, float y, float edge, float noise, Color water, Color deepWater,
            Color sheen, Color shore)
        {
            float fade = 1f - Mathf.SmoothStep(0f, 1f, -edge / WaterMargin);
            Color color = Color.Lerp(water, deepWater, fade * (0.27f + noise * 0.54f));
            float ripple = Mathf.Repeat(y * 1.75f + Mathf.Sin(x * 0.76f) * 0.14f, 1f);
            if (ripple < 0.095f && noise > 0.49f)
                color = Color.Lerp(color, sheen, fade * 0.45f * Mathf.InverseLerp(0.49f, 0.74f, noise));
            if (edge > -0.36f && noise > 0.39f)
                color = Color.Lerp(color, shore, fade * (1f + edge / 0.36f));
            return color;
        }

        private static Color PaintBorder(float x, float y, Vector2 half, float edge, float noise, Color stone, Color inlay, Color shore)
        {
            if (edge < 0.15f)
                return shore;
            if (edge >= 0.42f)
                return Color.Lerp(stone, inlay, 0.44f);
            float alongEdge = half.x - Mathf.Abs(x) < half.y - Mathf.Abs(y) ? y : x;
            bool seam = Mathf.Repeat(alongEdge, 1.07f) < 0.1f;
            return Color.Lerp(shore, inlay, seam ? 0.12f : 0.30f + noise * 0.28f);
        }

        private static Color PaintInlay(MarshArea area, float x, float y, float radius, Color stone, Color inlay)
        {
            float ax = Mathf.Abs(x);
            float ay = Mathf.Abs(y);
            if (area.Biome.Index != 0)
            {
                bool crest = area.Biome.Index switch
                {
                    1 => (Mathf.Abs(ax - radius * 0.9f) < 0.08f && ay < radius)
                        || (Mathf.Abs(ay - radius * 0.62f) < 0.07f && ax < radius * 2f),
                    2 => Mathf.Abs(ay - 0.9f - Mathf.Sin(x * 1.13f) * 0.52f) < 0.09f && ax < radius * 1.42f,
                    _ => Mathf.Abs(Mathf.Repeat(ax + ay * 1.5f, 1.65f) - 0.5f) < 0.065f && ax + ay < radius * 1.25f
                };
                if (crest)
                    stone = Color.Lerp(stone, inlay, 0.23f);
            }

            if (area.Kind == MarshAreaKind.Boss || area.Kind == MarshAreaKind.Gate)
            {
                float distance = Mathf.Sqrt(x * x + y * y);
                bool ring = Mathf.Abs(distance - radius) < 0.07f ||
                    Mathf.Abs(distance - (radius + 0.32f)) < 0.05f;
                bool lozenge = Mathf.Abs(ax + ay - radius * 0.84f) < 0.07f;
                return ring || lozenge ? Color.Lerp(stone, inlay, 0.47f) : stone;
            }

            if (area.Kind == MarshAreaKind.Gauntlet)
            {
                bool track = Mathf.Abs(ay - 1.26f) < 0.075f;
                bool crossing = Mathf.Repeat(x + 0.35f, 1.75f) < 0.08f && ay < 1.26f;
                return track || crossing ? Color.Lerp(stone, inlay, 0.39f) : stone;
            }

            if (area.Id == MarshMap.Pools)
            {
                Vector2 pool = new Vector2(ax - radius * 1.55f, (ay - radius * 0.64f) * 2.3f);
                float bank = pool.magnitude;
                if (bank < radius * 0.72f)
                {
                    float ripple = Mathf.Repeat(pool.y + Mathf.Sin(pool.x * 2f) * 0.08f, 0.46f);
                    return Color.Lerp(stone, ripple < 0.08f ? inlay : DeepWater, 0.28f);
                }
            }

            if (area.Id == MarshMap.Gardens)
            {
                float diamond = Mathf.Abs(ax - radius * 1.45f) + Mathf.Abs(ay - radius * 0.62f);
                if (Mathf.Abs(diamond - 0.82f) < 0.09f || diamond < 0.26f)
                    return Color.Lerp(stone, inlay, 0.52f);
            }

            bool flourish = Mathf.Abs(ax + ay * 1.7f - radius * 0.9f) < 0.07f && ay < radius * 0.5f;
            bool dash = ay < 0.13f && ax > 0.46f && ax < radius * 1.15f && Mathf.Repeat(ax, 0.32f) < 0.11f;
            return flourish || dash ? Color.Lerp(stone, inlay, 0.46f) : stone;
        }

        private void PaintReedBanks(MarshArea area, Transform parent, Sprite reeds, System.Random random)
        {
            if (reeds == null)
                return;
            Vector2 half = area.Bounds.size * 0.5f;
            Vector2[] banks =
            {
                new(-half.x - 0.35f, half.y - 0.95f),
                new(half.x + 0.35f, half.y - 0.95f),
                new(-half.x - 0.35f, -half.y + 1.4f),
                new(half.x + 0.35f, -half.y + 1.4f)
            };
            for (int bank = 0; bank < banks.Length; bank++)
            {
                float side = Mathf.Sign(banks[bank].x);
                for (int cluster = 0; cluster < 4; cluster++)
                {
                    float size = MarshMap.Range(random, 0.38f, 0.75f);
                    Vector2 position = banks[bank] + new Vector2(side * cluster * 0.33f, MarshMap.Range(random, -0.6f, 0.6f));
                    Vector2 scale = Vector2.one * (size / reeds.bounds.size.x);
                    Color tint = area.Biome.Index == 0 ? ReedTint : Color.Lerp(Color.white, area.Biome.Accent, 0.72f);
                    SpriteRenderer plant = MakeSprite(parent, "Bank growth", reeds, position, scale, tint, -17);
                    plant.flipX = random.Next(2) == 0;
                }
            }
        }

        private void MakeLantern(MarshArea area, Transform parent, RoomVisuals visuals)
        {
            const int width = 17;
            const int height = 25;
            var pixels = new Color32[width * height];
            Color inlay = InlayColor(area);
            Color glint = Color.Lerp(inlay, new Color32(253, 240, 169, 255), 0.55f);
            Color deep = new Color32(24, 43, 56, 255);
            Color cap = Color.Lerp(area.Biome.Floor, inlay, 0.48f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int dx = Mathf.Abs(x - width / 2);
                    int dy = Mathf.Abs(y - 14);
                    Color color = default;
                    if (dx <= 8 && y <= 3)
                        color = deep;
                    if (dx <= 5 && y > 3 && y < 21)
                        color = y < 9 || y > 18 ? cap : deep;
                    if (dx + dy <= 6)
                        color = dx + dy <= 3 ? glint : inlay;
                    if ((y == 21 && dx <= 6) || (y == 22 && dx <= 4) || (y == 23 && dx <= 2))
                        color = cap;
                    pixels[y * width + x] = color;
                }
            }

            Sprite sprite = CreateSprite(area.Name + " lantern", width, height, pixels, 24, visuals);
            Vector2 position = new Vector2(0f, area.Bounds.height * 0.5f + 0.34f);
            MakeSprite(parent, "Signal lantern", sprite, position, Vector2.one, Color.white, -16);
        }

        private Sprite CreateSprite(string label, int width, int height, Color32[] pixels, int pixelsPerUnit, RoomVisuals visuals)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = label,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f),
                pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = label;
            visuals.Assets.Add(texture);
            visuals.Assets.Add(sprite);
            return sprite;
        }

        private static SpriteRenderer MakeSprite(Transform parent, string label, Sprite sprite, Vector2 position,
            Vector2 scale, Color color, int sortingOrder)
        {
            var item = new GameObject(label);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            SpriteRenderer renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private static Color FloorColor(MarshArea area)
        {
            if (area.Biome.Index != 0)
            {
                float brightness = area.Kind switch
                {
                    MarshAreaKind.Gauntlet => 0.9f,
                    MarshAreaKind.Cache => 0.84f,
                    MarshAreaKind.Gate => 1.14f,
                    MarshAreaKind.Boss => 1.16f,
                    _ => 1f
                };
                return (Color)area.Biome.Floor * brightness;
            }

            if (area.Id == MarshMap.Pools)
                return new Color32(38, 77, 84, 255);
            if (area.Id == MarshMap.Gardens)
                return new Color32(53, 83, 71, 255);
            return area.Kind switch
            {
                MarshAreaKind.Gauntlet => new Color32(67, 84, 83, 255),
                MarshAreaKind.Cache => new Color32(51, 67, 84, 255),
                MarshAreaKind.Gate => new Color32(51, 93, 84, 255),
                MarshAreaKind.Boss => new Color32(61, 67, 95, 255),
                _ => new Color32(44, 81, 80, 255)
            };
        }

        private static Color InlayColor(MarshArea area)
        {
            if (area.Biome.Index != 0)
            {
                return area.Kind switch
                {
                    MarshAreaKind.Gauntlet => Color.Lerp(area.Biome.Accent, new Color32(241, 145, 97, 255), 0.46f),
                    MarshAreaKind.Cache => Color.Lerp(area.Biome.Accent, new Color32(234, 180, 101, 255), 0.63f),
                    MarshAreaKind.Gate => Color.Lerp(area.Biome.Accent, Color.white, 0.23f),
                    _ => area.Biome.Accent
                };
            }

            return area.Kind switch
            {
                MarshAreaKind.Gauntlet => new Color32(190, 136, 79, 255),
                MarshAreaKind.Cache => new Color32(146, 132, 180, 255),
                MarshAreaKind.Gate => new Color32(135, 186, 150, 255),
                MarshAreaKind.Boss => new Color32(169, 133, 193, 255),
                _ => new Color32(130, 175, 153, 255)
            };
        }

        private void Release(RoomVisuals room)
        {
            GroundTextureBytes -= room.GroundBytes;
            room.Root.SetActive(false);
            Destroy(room.Root);
            ReleaseAssets(room);
        }

        private static void ReleaseAssets(RoomVisuals room)
        {
            for (int i = room.Assets.Count - 1; i >= 0; i--)
                Destroy(room.Assets[i]);
        }

        private void OnDestroy()
        {
            foreach (RoomVisuals room in rooms.Values)
                ReleaseAssets(room);
        }
    }
}



