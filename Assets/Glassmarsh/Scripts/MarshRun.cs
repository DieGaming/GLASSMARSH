using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Glassmarsh
{
    [DisallowMultipleComponent]
    public sealed class MarshRun : MonoBehaviour
    {
        private const string ClearsKey = "Glassmarsh.BellWardenClears";
        private const string EndlessBestKey = "Glassmarsh.EndlessBest";
        private const float ExitRange = 2.15f;

        private enum RunPhase { Loadout, Exploring, Reward, Pause, Won, Lost }

        [SerializeField] private Camera worldCamera;
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private Sprite keeper;
        [SerializeField] private Sprite reeds;
        [SerializeField] private MarshCatalog catalog;
        [SerializeField] private AudioClip titleMusic;
        [SerializeField] private AudioClip[] biomeMusic;
        [SerializeField] private AudioClip guardianMusic;

        private readonly HashSet<int> cleared = new();
        private readonly List<RoomExit> exits = new();
        private MarshHud.Frame frame = new();

        private MarshHud hud;
        private MarshCombat combat;
        private MarshMap map;
        private MarshArea area;
        private GameObject world;
        private GameObject markers;
        private InputActionAsset runControls;
        private InputAction move;
        private InputAction attack;
        private InputAction dodge;
        private InputAction interact;
        private System.Random rewards;
        private MarshWeapon weapon;
        private RunPhase phase;
        private int seed;
        private int clears;
        private int bestEndlessDepth;
        private int depth;
        private int bossesDefeated;
        private int newlyUnlocked;
        private int initialRewardCount;
        private bool endless;
        private float seconds;
        private float roomAge;
        private int waveIndex;
        private int waveCount;
        private float nextWaveIn;
        private bool hasSeal;
        private bool waitForAttackRelease;
        private string notice;
        private float noticeUntil;
        private MarshSound sound;
        private MarshMusic music;

        private sealed class RoomExit
        {
            public MarshArea Target;
            public Vector2 Position;
            public SpriteRenderer Marker;
            public TextMesh Label;
        }

        private bool gameplayReported;

        private void SetPhase(RunPhase next)
        {
            phase = next;
            SyncGameplay();
        }

        private void SyncGameplay()
        {
            if (!this || !CrazyGames.CrazySDK.IsInitialized || CrazyGames.CrazySDK.IsShutDown)
                return;
            bool playing = phase == RunPhase.Exploring && isActiveAndEnabled;
            if (playing == gameplayReported)
                return;
            gameplayReported = playing;
            if (playing)
                CrazyGames.CrazySDK.Game.GameplayStart();
            else
                CrazyGames.CrazySDK.Game.GameplayStop();
        }

        private void OnEnable() => SyncGameplay();
        private void OnDisable() => SyncGameplay();

        private void Awake()
        {
            runControls = Instantiate(controls);
            var player = runControls.FindActionMap("Player", true);
            player.devices = null;
            move = player.FindAction("Move", true);
            attack = player.FindAction("Attack", true);
            dodge = player.FindAction("Jump", true);
            interact = player.FindAction("Interact", true);
            // Touch attacks are driven by the aim pad, not by taps on menus or the move pad.
            for (int i = 0; i < attack.bindings.Count; i++)
                if (attack.bindings[i].path.StartsWith("<Touchscreen>", StringComparison.Ordinal))
                    attack.ApplyBindingOverride(i, string.Empty);
            player.Enable();

            sound = new MarshSound(gameObject);
            music = new MarshMusic(gameObject);
            hud = gameObject.AddComponent<MarshHud>();
            clears = PlayerPrefs.GetInt(ClearsKey, 0);
            bestEndlessDepth = PlayerPrefs.GetInt(EndlessBestKey, 0);
            if (CrazyGames.CrazySDK.IsAvailable)
                CrazyGames.CrazySDK.Init(SyncGameplay);
            ShowLoadout();
        }

        private void ShowLoadout()
        {
            SetPhase(RunPhase.Loadout);
            var weapons = catalog.weapons;
            var options = new MarshHud.Option[weapons.Length];
            for (int index = 0; index < weapons.Length; index++)
            {
                var choice = weapons[index];
                int remaining = Mathf.Max(0, choice.unlockAfterClears - clears);
                string detail = remaining == 0 ? choice.description
                    : remaining == 1 ? "Locked. Defeat one more guardian."
                    : $"Locked. Defeat {remaining} more guardians.";
                options[index] = new MarshHud.Option(choice.displayName, detail, remaining == 0);
            }

            int suggestedSeed = UnityEngine.Random.Range(100000, 1000000);
            DrawMap(MarshMap.Generate(suggestedSeed));
            area = map.Start;
            PositionCamera();
            music.Play(titleMusic);
            hud.ShowStart(options, suggestedSeed, bestEndlessDepth, StartRun);
        }

        private void StartRun(int weaponIndex, int chosenSeed, bool endlessMode)
        {
            var weapons = catalog.weapons;
            if (phase != RunPhase.Loadout || weaponIndex < 0 || weaponIndex >= weapons.Length)
                return;
            weapon = weapons[weaponIndex];
            if (clears < weapon.unlockAfterClears)
                return;

            seed = chosenSeed;
            endless = endlessMode;
            depth = 0;
            bossesDefeated = 0;
            newlyUnlocked = 0;
            cleared.Clear();
            hasSeal = false;
            initialRewardCount = 0;
            seconds = 0f;
            notice = string.Empty;
            rewards = new System.Random(seed ^ 0x4C0FFEE);
            if (map.Seed != seed)
                DrawMap(MarshMap.Generate(seed));
            combat = new MarshCombat(transform, weapon, keeper);
            SetPhase(RunPhase.Exploring);
            waitForAttackRelease = true;
            EnterArea(map.Start, null);
            hud.ShowRun();
            RenderHud();
        }

        private void DrawMap(MarshMap next)
        {
            Retire(world);
            map = next;
            worldCamera.backgroundColor = map.Biome.Water;
            world = MarshWorld.Draw(transform, map, reeds);
        }

        private void EnterArea(MarshArea next, MarshArea previous)
        {
            area = next;
            world.GetComponent<MarshWorld>().ShowArea(area);
            music.Play(area == map.Boss ? guardianMusic : biomeMusic[map.Biome.Index]);
            roomAge = 0f;
            waveIndex = 0;
            nextWaveIn = 1.4f;
            waveCount = cleared.Contains(area.Id) ? 0 : MarshEncounters.WaveCount(area);
            BuildExits();

            Vector2 spawn = area.Center;
            if (previous != null)
            {
                foreach (var exit in exits)
                {
                    if (exit.Target != previous)
                        continue;
                    spawn = Vector2.MoveTowards(exit.Position, area.Center, 1.1f);
                    break;
                }
            }

            var spawns = waveCount == 0 ? Array.Empty<MarshSpawn>() : MarshEncounters.GetSpawns(area, seed);
            float beyondCampaign = Mathf.Max(0, depth - (MarshMap.BiomeCount - 1));
            combat.SetThreat(1f + depth * 0.11f + beyondCampaign * 0.15f,
                1f + depth * 0.055f + beyondCampaign * 0.035f);
            combat.SetRoom(area.Center, spawn, area.Bounds.size * 0.5f - Vector2.one * 0.18f, spawns);
            if (spawns.Count == 0 && cleared.Add(area.Id) && area.Kind == MarshAreaKind.Gate)
            {
                combat.Heal(map.Biome.GateHeal);
                SetNotice($"The sanctuary restored up to {map.Biome.GateHeal} health.");
                sound.Play(MarshSound.Cue.Reward);
            }

            PositionCamera();
            UpdateRoute();
            UpdateExitMarkers();
        }

        private void PositionCamera()
        {
            Vector2 center = area.Center;
            worldCamera.transform.position = new Vector3(center.x, center.y + 0.05f, -10f);
            worldCamera.orthographicSize = Mathf.Max(
                area.Bounds.height * 0.5f + 2.05f,
                (area.Bounds.width * 0.5f + 0.8f) / worldCamera.aspect);
        }

        private void Update()
        {
            if (hud.MusicRequested || Keyboard.current?.mKey.wasPressedThisFrame == true)
            {
                hud.MusicRequested = false;
                bool enabled = music.Toggle();
                SetNotice(enabled ? "Music on" : "Music muted");
            }
            music.Tick(Time.unscaledDeltaTime);
            if (area != null)
                PositionCamera();

            bool escape = hud.PauseRequested || Keyboard.current?.escapeKey.wasPressedThisFrame == true;
            hud.PauseRequested = false;
            if (phase == RunPhase.Pause && escape)
            {
                Resume();
                return;
            }
            if (phase != RunPhase.Exploring)
                return;
            if (escape)
            {
                SetPhase(RunPhase.Pause);
                hud.ShowPause(Resume, Restart);
                return;
            }

            Vector2 position = combat.PlayerPosition;
            var pointer = Mouse.current;
            Vector2 aim = pointer == null
                ? position + Vector2.right
                : (Vector2)worldCamera.ScreenToWorldPoint(pointer.position.ReadValue());
            var rightStick = Gamepad.current?.rightStick.ReadValue() ?? Vector2.zero;
            if (rightStick.sqrMagnitude > 0.08f)
                aim = position + rightStick;

            var motion = move.ReadValue<Vector2>();
            if (hud.TouchMove.sqrMagnitude > .01f)
                motion = hud.TouchMove;
            bool touchFire = hud.TouchAim.sqrMagnitude > .05f;
            if (touchFire) aim = position + hud.TouchAim;
            bool held = touchFire || attack.IsPressed();
            if (!held)
                waitForAttackRelease = false;
            float dt = Time.deltaTime;
            seconds += dt;
            roomAge += dt;
            combat.Tick(dt, motion, aim, held && !waitForAttackRelease, hud.DodgeRequested || dodge.WasPressedThisFrame());
            hud.DodgeRequested = false;

            if (combat.Health <= 0f)
            {
                EndRun(false);
                return;
            }
            AdvanceEncounter(dt);
            if (phase != RunPhase.Exploring)
                return;

            RoomExit nearest = FindNearestExit();
            if (nearest != null && roomAge > 0.3f && (hud.ExitRequested || interact.WasPressedThisFrame()))
                UseExit(nearest);
            hud.ExitRequested = false;

            RenderHud();
        }

        private void AdvanceEncounter(float dt)
        {
            if (combat.RemainingEnemies != 0 || cleared.Contains(area.Id))
                return;
            if (waveIndex + 1 == waveCount)
            {
                CompleteArea();
                return;
            }

            nextWaveIn -= dt;
            if (nextWaveIn > 0f)
                return;
            waveIndex++;
            nextWaveIn = 1.4f;
            combat.SpawnWave(MarshEncounters.GetSpawns(area, seed, waveIndex));
        }

        private void CompleteArea()
        {
            cleared.Add(area.Id);
            if (area == map.Boss)
            {
                CompleteGuardian();
                return;
            }

            if (area.GrantsSeal && !hasSeal)
            {
                hasSeal = true;
                SetNotice("Seal recovered. The guardian's gate is open.");
            }

            combat.Heal(area.Kind == MarshAreaKind.Cache ? 22f : 14f);
            OfferUpgrade();
        }

        private void CompleteGuardian()
        {
            bossesDefeated++;
            int previousClears = clears;
            if (clears < int.MaxValue)
                clears++;
            foreach (var entry in catalog.weapons)
                if (entry.unlockAfterClears > previousClears && entry.unlockAfterClears <= clears)
                    newlyUnlocked++;
            if (endless && bossesDefeated > bestEndlessDepth)
            {
                bestEndlessDepth = bossesDefeated;
                PlayerPrefs.SetInt(EndlessBestKey, bestEndlessDepth);
            }
            PlayerPrefs.SetInt(ClearsKey, clears);
            PlayerPrefs.Save();

            if (!endless && bossesDefeated == MarshMap.BiomeCount)
            {
                EndRun(true);
                return;
            }
            var nextMap = MarshMap.Generate(seed, depth + 1);
            OfferUpgrade(nextMap);
        }

        private void AdvanceBiome(MarshMap nextMap)
        {
            depth++;
            cleared.Clear();
            hasSeal = false;
            combat.Heal(combat.MaxHealth * 0.42f);
            DrawMap(nextMap);
            EnterArea(map.Start, null);
            SetNotice("Entered " + map.Biome.Name);
            Resume();
        }

        private void OfferUpgrade(MarshMap nextMap = null)
        {
            var pool = new List<MarshUpgrade>();
            foreach (var upgrade in catalog.upgrades)
                if (combat.CanOffer(upgrade))
                    pool.Add(upgrade);

            // The first reward includes the equipped weapon's behavior upgrade when available.
            int randomStart = 0;
            if (initialRewardCount == 0)
            {
                int signature = pool.FindIndex(upgrade => upgrade.IsSignatureFor(weapon));
                if (signature >= 0)
                {
                    (pool[0], pool[signature]) = (pool[signature], pool[0]);
                    randomStart = 1;
                }
            }
            int offerCount = Mathf.Min(3, pool.Count);
            for (int index = randomStart; index < offerCount; index++)
            {
                int swap = rewards.Next(index, pool.Count);
                (pool[index], pool[swap]) = (pool[swap], pool[index]);
            }
            initialRewardCount++;
            UpdateRoute();
            UpdateExitMarkers();
            if (offerCount == 0)
            {
                if (nextMap != null)
                    AdvanceBiome(nextMap);
                return;
            }

            SetPhase(RunPhase.Reward);
            var options = new MarshHud.Option[offerCount];
            for (int index = 0; index < offerCount; index++)
                options[index] = new MarshHud.Option(pool[index].displayName, pool[index].description);
            sound.Play(MarshSound.Cue.Reward);
            RenderHud();
            hud.ShowRewards(options, index =>
            {
                if (phase != RunPhase.Reward || index < 0 || index >= offerCount)
                    return;
                combat.AddUpgrade(pool[index]);
                SetNotice(pool[index].displayName + " equipped.");
                if (nextMap != null)
                    AdvanceBiome(nextMap);
                else
                    Resume();
            }, nextMap?.Biome.Name);
        }

        private void Resume()
        {
            SetPhase(RunPhase.Exploring);
            waitForAttackRelease = true;
            hud.ShowRun();
            RenderHud();
        }

        private void EndRun(bool won)
        {
            SetPhase(won ? RunPhase.Won : RunPhase.Lost);
            if (won)
                UpdateRoute();
            sound.Play(won ? MarshSound.Cue.Victory : MarshSound.Cue.Defeat);
            int elapsed = Mathf.FloorToInt(seconds);
            string mode = endless ? $"Endless  /  Best {bestEndlessDepth}" : "Campaign";
            string summary = $"{mode}  /  Guardians defeated {bossesDefeated}\n"
                + $"{elapsed / 60}:{elapsed % 60:00}  /  Seed {seed}  /  {weapon.displayName}";
            if (newlyUnlocked > 0)
                summary += $"\nArmory unlocked {newlyUnlocked} new {(newlyUnlocked == 1 ? "weapon" : "weapons")}.";
            hud.ShowEnd(won, summary, Restart);
        }

        private void Restart()
        {
            combat?.Dispose();
            combat = null;
            Retire(markers);
            exits.Clear();
            ShowLoadout();
        }

        private static void Retire(GameObject instance)
        {
            if (instance == null)
                return;
            instance.SetActive(false);
            Destroy(instance);
        }

        private void OnDestroy()
        {
            combat?.Dispose();
            sound?.Dispose();
            if (runControls == null)
                return;
            runControls.Disable();
            Destroy(runControls);
        }

        private void SetNotice(string message)
        {
            notice = message;
            noticeUntil = seconds + 3.5f;
        }

        private void BuildExits()
        {
            Retire(markers);
            markers = new GameObject("Route markers");
            markers.transform.SetParent(transform, false);
            exits.Clear();

            foreach (var link in map.Links)
            {
                int target = link.A == area.Id ? link.B : link.B == area.Id ? link.A : -1;
                if (target < 0)
                    continue;

                MarshArea destination = map.Areas[target];
                Vector2 delta = (destination.Center - area.Center).normalized;
                Vector2 limit = area.Bounds.size * 0.5f - new Vector2(1.2f, 1.05f);
                float edgeDistance = Mathf.Min(limit.x / Mathf.Max(0.001f, Mathf.Abs(delta.x)),
                    limit.y / Mathf.Max(0.001f, Mathf.Abs(delta.y)));
                Vector2 position = area.Center + delta * edgeDistance;
                var marker = new GameObject("Exit to " + destination.Name);
                marker.transform.SetParent(markers.transform, false);
                marker.transform.position = position;
                var renderer = marker.AddComponent<SpriteRenderer>();
                renderer.sprite = sound.RouteMarker;
                renderer.sortingOrder = 5;
                marker.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                var labelObject = new GameObject("Route label");
                labelObject.transform.SetParent(markers.transform, false);
                labelObject.transform.position = position + new Vector2(0, position.y > area.Center.y ? -0.55f : 0.55f);
                var label = labelObject.AddComponent<TextMesh>();
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.fontSize = 36;
                label.characterSize = 0.1f;
                label.text = destination.Name;
                labelObject.GetComponent<MeshRenderer>().sortingOrder = 6;

                exits.Add(new RoomExit { Target = destination, Position = position, Marker = renderer, Label = label });
            }
        }

        private bool ExitUnlocked(MarshArea target)
        {
            // A return route is available after a clear. The boss always requires a seal.
            return cleared.Contains(area.Id) && (target != map.Boss || hasSeal);
        }

        private void UseExit(RoomExit exit)
        {
            if (!ExitUnlocked(exit.Target))
            {
                SetNotice(exit.Target == map.Boss && !hasSeal
                    ? "The guardian's gate requires a seal."
                    : "Clear the encounter before leaving.");
                return;
            }

            sound.Play(MarshSound.Cue.Travel);
            EnterArea(exit.Target, area);
        }

        private RoomExit FindNearestExit()
        {
            RoomExit nearest = null;
            float nearestDistance = ExitRange * ExitRange;
            foreach (var exit in exits)
            {
                float distance = (combat.PlayerPosition - exit.Position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearest = exit;
                    nearestDistance = distance;
                }
            }
            return nearest;
        }

        private void UpdateExitMarkers()
        {
            foreach (var exit in exits)
            {
                bool available = ExitUnlocked(exit.Target);
                exit.Marker.color = available ? new Color32(243, 201, 111, 255) : new Color32(148, 172, 172, 190);
                exit.Label.color = available ? new Color32(255, 225, 160, 255) : new Color32(177, 201, 200, 180);
            }
        }

        private void UpdateRoute()
        {
            var nodes = new List<MarshHud.RouteNode>();
            var links = new List<MarshHud.RouteLink>();
            foreach (var node in map.Areas)
            {
                nodes.Add(new MarshHud.RouteNode
                {
                    Id = node.Id,
                    Position = node.Center,
                    Label = node.Name,
                    Optional = node.Kind == MarshAreaKind.Cache,
                    Boss = node == map.Boss,
                    Cleared = cleared.Contains(node.Id),
                    Locked = node == map.Boss && !hasSeal
                });
            }
            foreach (var link in map.Links)
                links.Add(new MarshHud.RouteLink(link.A, link.B));
            hud.SetMap(nodes, links);
        }

        private void RenderHud()
        {
            frame.Area = area.Name;
            frame.Stage = endless ? $"Endless {depth + 1}  /  {map.Biome.Name}"
                : $"Biome {depth + 1}/{MarshMap.BiomeCount}  /  {map.Biome.Name}";
            frame.BossName = map.Biome.BossName.ToUpperInvariant();
            frame.Objective = area == map.Boss ? "Defeat " + map.Biome.BossName
                : !hasSeal ? "Recover a seal on either route"
                : "Reach " + map.Biome.BossName;
            frame.Health = combat.Health;
            frame.InBossArena = area == map.Boss;
            frame.BossHealthFraction = frame.InBossArena ? combat.BossHealthFraction : 0f;
            frame.MaxHealth = combat.MaxHealth;
            frame.DodgeReady = combat.DodgeCooldownFraction;
            frame.Seconds = seconds;
            frame.Seed = seed;
            frame.CurrentNode = area.Id;
            frame.Weapon = weapon.displayName;
            frame.Notice = seconds < noticeUntil ? notice : string.Empty;

            RoomExit nearest = FindNearestExit();
            if (string.IsNullOrEmpty(frame.Notice) && nearest != null && ExitUnlocked(nearest.Target)
                && nearest.Target.Id is MarshMap.Causeway or MarshMap.Pools or MarshMap.Reliquary)
                frame.Notice = nearest.Target.Description;
            if (!cleared.Contains(area.Id) && waveCount > 0 && area != map.Boss)
                frame.ExitPrompt = combat.RemainingEnemies == 0
                    ? "Next wave incoming"
                    : $"Wave {waveIndex + 1}/{waveCount}   ·   {combat.RemainingEnemies} remaining";
            else if (phase == RunPhase.Reward)
                frame.ExitPrompt = string.Empty;
            else if (nearest != null && ExitUnlocked(nearest.Target))
                frame.ExitPrompt = (hud.TouchMode ? "Tap Exit: " : "[E] ") + RouteHint(nearest.Target);
            else
                frame.ExitPrompt = area == map.Boss ? string.Empty : area.Description;
            hud.Render(frame);
        }

        private static string RouteHint(MarshArea destination) => destination.Id switch
        {
            MarshMap.Causeway => destination.Name + "  ·  Short, harder route",
            MarshMap.Pools => destination.Name + "  ·  Longer route",
            MarshMap.Reliquary => destination.Name + "  ·  Optional salvage",
            _ => destination.Name
        };
    }
}




