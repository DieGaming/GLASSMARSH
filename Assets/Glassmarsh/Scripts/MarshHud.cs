using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Glassmarsh
{
    public sealed class MarshHud : MonoBehaviour
    {
        public readonly struct Option
        {
            public readonly string Title;
            public readonly string Detail;
            public readonly bool Available;

            public Option(string title, string detail, bool available = true)
            {
                Title = title;
                Detail = detail;
                Available = available;
            }
        }

        public struct Frame
        {
            public float Health, MaxHealth, DodgeReady, Seconds, BossHealthFraction;
            public string Area, Objective, Weapon, Notice, ExitPrompt, Stage, BossName;
            public int Seed, CurrentNode;
            public bool InBossArena;
        }

        public struct RouteNode
        {
            public int Id;
            public Vector2 Position;
            public string Label;
            public bool Optional, Boss, Cleared, Locked;
        }

        public readonly struct RouteLink
        {
            public readonly int From, To;

            public RouteLink(int from, int to)
            {
                From = from;
                To = to;
            }
        }

        static readonly Color Ink = new Color32(9, 20, 23, 255);
        static readonly Color Panel = new Color32(16, 33, 36, 246);
        static readonly Color Well = new Color32(9, 25, 28, 255);
        static readonly Color Raised = new Color32(29, 53, 57, 255);
        static readonly Color Border = new Color32(59, 88, 91, 255);
        static readonly Color Paper = new Color32(234, 240, 226, 255);
        static readonly Color Muted = new Color32(169, 196, 191, 255);
        static readonly Color Quiet = new Color32(106, 140, 140, 255);
        static readonly Color Accent = new Color32(249, 207, 130, 255);
        static readonly Color Mint = new Color32(125, 218, 186, 255);
        static readonly Color Danger = new Color32(239, 135, 112, 255);
        static readonly Vector2 Center = new Vector2(.5f, .5f);
        static readonly Vector2 TopLeft = new Vector2(0, 1);
        static readonly Vector2 TopRight = Vector2.one;
        static readonly Vector2 BottomRight = new Vector2(1, 0);
        static readonly Vector2 BottomCenter = new Vector2(.5f, 0);
        static readonly Vector2 TopCenter = new Vector2(.5f, 1);

        RectTransform canvasRoot, gameHud, modal, modalBody, mapGraph, promptPanel, noticePanel, bossPanel;
        CanvasGroup modalFade;
        TextMeshProUGUI areaText, weaponText, healthText, dodgeText, objectiveText, timeText, seedText;
        TextMeshProUGUI promptText, noticeText, stageText, bossText;
        RectTransform healthFill, dodgeFill, bossFill;
        UnityEngine.UI.Image healthInk;
        readonly List<RouteMarker> markers = new List<RouteMarker>();
        int displayedNode = int.MinValue;
        int displayedSecond = -1;
        int displayedSeed;
        int displayedHealth = -1;
        int displayedMaxHealth = -1;

        sealed class RouteMarker
        {
            public RouteNode Node;
            public UnityEngine.UI.Image Rim, Dot;
        }

        public bool TouchMode { get; private set; }
        public Vector2 TouchMove => movePad && movePad.isActiveAndEnabled ? movePad.Value : Vector2.zero;
        public Vector2 TouchAim => aimPad && aimPad.isActiveAndEnabled ? aimPad.Value : Vector2.zero;
        public bool DodgeRequested, ExitRequested, PauseRequested, MusicRequested;
        MarshTouchPad movePad, aimPad;
        RectTransform touchLayer;

        void Update()
        {
            if (modalFade && modal.gameObject.activeSelf && modalFade.alpha < 1)
                modalFade.alpha = Mathf.MoveTowards(modalFade.alpha, 1, Time.unscaledDeltaTime * 5);
        }

        public void ShowStart(IReadOnlyList<Option> loadouts, int seed, int bestDepth, Action<int, int, bool> start)
        {
            var body = OpenModal("Expedition", new Vector2(930, 642), false, .79f);
            Label(body, "Title", "Glassmarsh", new Rect(29, 15, 480, 72), 54, Paper, true);
            var modeSummary = Label(body, "ModeSummary", "", new Rect(33, 94, 855, 26), 17, Muted);
            var selectedName = Label(body, "SelectedName", "", new Rect(33, 178, 527, 25), 16, Mint, true);
            int selected = -1;
            for (int i = 0; i < loadouts.Count; i++)
                if (loadouts[i].Available)
                {
                    selected = i;
                    break;
                }

            bool endless = false;
            UnityEngine.UI.Button campaign = null, survival = null;
            campaign = MakeButton(body, "CampaignMode", new Rect(33, 131, 146, 39), () =>
            {
                endless = false;
                RefreshMode();
            }, "Campaign");
            survival = MakeButton(body, "EndlessMode", new Rect(189, 131, 146, 39), () =>
            {
                endless = true;
                RefreshMode();
            }, "Endless");
            if (bestDepth > 0)
                Label(body, "DepthRecord", "ENDLESS RECORD  " + bestDepth, new Rect(610, 131, 285, 39), 14, Accent,
                    true, TextAlignmentOptions.MidlineRight);
            RefreshMode();

            void RefreshMode()
            {
                campaign.image.color = endless ? Raised : Border;
                survival.image.color = endless ? Border : Raised;
                modeSummary.text = endless
                    ? "Endless  /  Keep your upgrades as threats rise. See how many bosses you can defeat."
                    : "Campaign  /  Explore four biomes and defeat the guardians.";
            }

            const int pageSize = 6;
            const float cardWidth = 280;
            const float cardHeight = 120;
            int page = 0;
            int pages = Mathf.Max(1, (loadouts.Count + pageSize - 1) / pageSize);
            RectTransform grid = null;
            UnityEngine.UI.Button previous = null, next = null;
            TextMeshProUGUI pageLabel = null;
            previous = MakeButton(body, "PreviousWeapons", new Rect(564, 177, 83, 27), () => SetPage(page - 1), "Prev");
            pageLabel = Label(body, "Page", "", new Rect(650, 176, 148, 28), 14, Paper, true, TextAlignmentOptions.Center);
            next = MakeButton(body, "NextWeapons", new Rect(812, 177, 83, 27), () => SetPage(page + 1), "Next");
            SetPage(0);

            void SetPage(int index)
            {
                page = Mathf.Clamp(index, 0, pages - 1);
                if (grid)
                {
                    grid.gameObject.SetActive(false);
                    Destroy(grid.gameObject);
                }
                pageLabel.text = $"ARMORY  {page + 1}/{pages}";
                previous.interactable = page > 0;
                next.interactable = page + 1 < pages;
                grid = Place(body, "Armory", new Rect(33, 216, 864, 252));
                var underlines = new List<UnityEngine.UI.Image>();
                for (int slot = 0; slot < pageSize; slot++)
                {
                    int weaponIndex = page * pageSize + slot;
                    if (weaponIndex >= loadouts.Count)
                        break;
                    var option = loadouts[weaponIndex];
                    var card = MakeButton(grid, $"Weapon{weaponIndex + 1}",
                        new Rect((slot % 3) * 292, (slot / 3) * 132, cardWidth, cardHeight), () =>
                        {
                            if (!option.Available)
                                return;
                            selected = weaponIndex;
                            RefreshSelection();
                        });
                    card.interactable = option.Available;
                    underlines.Add(Fill(card.transform, "Selected", Accent, Vector2.zero,
                        new Vector2(1, 0), new Vector2(1, 0), new Vector2(-1, 3)));
                    BuildOption(card.transform, option, cardWidth, cardHeight, slot);
                }
                RefreshSelection();

                void RefreshSelection()
                {
                    selectedName.text = selected < 0 ? "CHOOSE A WEAPON" : "EQUIPPED  /  " + loadouts[selected].Title;
                    RefreshLoadout(underlines, selected - page * pageSize);
                }
            }

            Label(body, "SeedLabel", "MAP SEED", new Rect(33, 491, 140, 19), 13, Mint, true);
            TMP_InputField seedInput = MakeSeedField(body, seed, new Rect(33, 517, 150, 42));
            var seedError = Label(body, "SeedError", "Enter a valid 32-bit map seed.",
                new Rect(316, 517, 306, 42), 14, Danger, wrap: true);
            seedError.gameObject.SetActive(false);
            seedInput.onValueChanged.AddListener(_ => seedError.gameObject.SetActive(false));
            MakeButton(body, "NewSeed", new Rect(191, 517, 112, 42), () =>
                seedInput.text = UnityEngine.Random.Range(1, int.MaxValue).ToString(), "Randomize");
            var launch = MakeButton(body, "StartRun", new Rect(647, 510, 248, 49), () =>
            {
                if (selected < 0)
                    return;
                if (!int.TryParse(seedInput.text, out int parsed))
                {
                    seedError.gameObject.SetActive(true);
                    seedInput.ActivateInputField();
                    return;
                }
                start(selected, parsed, endless);
            }, "Begin run", true);
            launch.interactable = selected >= 0;
            if (TouchMode)
                MakeButton(body, "Music", new Rect(33, 572, 246, 58), () => MusicRequested = true, "Toggle music");
            else Label(body, "MusicHint", "M  Toggle music", new Rect(33, 578, 230, 26), 14, Muted);
            SetFocus(launch);
        }

        public void ShowRewards(IReadOnlyList<Option> upgrades, Action<int> choose, string nextRegion = null)
        {
            var frame = OpenModal("UpgradeChoice", new Vector2(838, 300), true, .67f);
            Label(frame, "Title", nextRegion == null ? "Choose an upgrade" : "Guardian defeated", new Rect(32, 24, 755, 55), 39, Paper, true);
            Label(frame, "Help", nextRegion == null ? "This upgrade lasts for the current expedition." : "Choose an upgrade to enter " + nextRegion + ".",
                new Rect(34, 83, 753, 25), 17, Muted);
            float cardWidth = (772 - (upgrades.Count - 1) * 12) / Mathf.Max(1, upgrades.Count);
            for (int i = 0; i < upgrades.Count; i++)
            {
                int index = i;
                var card = MakeButton(frame, $"Reward{i + 1}", new Rect(33 + i * (cardWidth + 12), 128, cardWidth, 139), () => choose(index));
                card.interactable = upgrades[i].Available;
                BuildOption(card.transform, upgrades[i], cardWidth, 139, i);
                if (i == 0) SetFocus(card);
            }
        }

        public void ShowEnd(bool won, string summary, Action restart)
        {
            var frame = OpenModal(won ? "Victory" : "Defeat", new Vector2(620, 318), false, .79f, won ? Accent : Danger);
            Label(frame, "Result", won ? "VICTORY" : "DEFEAT", new Rect(34, 29, 550, 22), 15, won ? Accent : Danger, true);
            Label(frame, "Title", won ? "The expedition is complete" : "Lost to the marsh",
                new Rect(30, 52, 556, 65), 38, Paper, true);
            Label(frame, "Summary", summary, new Rect(34, 128, 552, 92), 19, Muted, wrap: true);
            var button = MakeButton(frame, "Restart", new Rect(34, 235, 216, 48), restart, "Start a new run", true);
            SetFocus(button);
        }

        public void ShowPause(Action resume, Action restart)
        {
            var frame = OpenModal("Pause", new Vector2(460, 226), true, .67f);
            Label(frame, "Title", "Expedition paused", new Rect(32, 35, 400, 65), 36, Paper, true);
            var button = MakeButton(frame, "Resume", new Rect(33, 122, 178, 54), resume, "Resume", true);
            MakeButton(frame, "Restart", new Rect(223, 122, 204, 54), restart, "Start a new run");
            SetFocus(button);
        }

        public void ShowRun()
        {
            EnsureBuilt();
            modal.gameObject.SetActive(false);
            if (touchLayer) touchLayer.gameObject.SetActive(true);
            gameHud.gameObject.SetActive(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        public void Render(Frame frame)
        {
            EnsureBuilt();
            SetText(areaText, frame.Area);
            SetText(stageText, frame.Stage);
            if (frame.InBossArena) SetText(bossText, frame.BossName);
            SetText(weaponText, frame.Weapon);
            SetText(objectiveText, frame.Objective);
            SetOptionalText(noticePanel, noticeText, frame.Notice);
            SetOptionalText(promptPanel, promptText, frame.ExitPrompt);

            int health = Mathf.Max(0, Mathf.CeilToInt(frame.Health));
            int maxHealth = Mathf.CeilToInt(frame.MaxHealth);
            if (displayedHealth != health || displayedMaxHealth != maxHealth)
            {
                displayedHealth = health;
                displayedMaxHealth = maxHealth;
                healthText.text = $"{health} / {maxHealth} HP";
            }
            float healthFraction = frame.MaxHealth > 0 ? Mathf.Clamp01(frame.Health / frame.MaxHealth) : 0;
            healthFill.anchorMax = new Vector2(healthFraction, 1);
            healthInk.color = healthFraction > .3f ? Mint : Danger;
            dodgeFill.anchorMax = new Vector2(Mathf.Clamp01(frame.DodgeReady), 1);
            SetText(dodgeText, frame.DodgeReady >= .995f ? "DODGE READY" : "DODGE RECOVERING");
            if (bossPanel.gameObject.activeSelf != frame.InBossArena) bossPanel.gameObject.SetActive(frame.InBossArena);
            if (frame.InBossArena) bossFill.anchorMax = new Vector2(Mathf.Clamp01(frame.BossHealthFraction), 1);

            int seconds = Mathf.Max(0, Mathf.FloorToInt(frame.Seconds));
            if (displayedSecond != seconds)
            {
                displayedSecond = seconds;
                timeText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }
            if (displayedSeed != frame.Seed || seedText.text.Length == 0)
            {
                displayedSeed = frame.Seed;
                seedText.text = $"SEED {frame.Seed}";
            }
            if (displayedNode != frame.CurrentNode)
            {
                displayedNode = frame.CurrentNode;
                ColorRoute();
            }
        }

        public void SetMap(IReadOnlyList<RouteNode> nodes, IReadOnlyList<RouteLink> links)
        {
            EnsureBuilt();
            foreach (Transform child in mapGraph)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            markers.Clear();
            if (nodes.Count == 0) return;

            Vector2 low = nodes[0].Position;
            Vector2 high = low;
            foreach (RouteNode node in nodes)
            {
                low = Vector2.Min(low, node.Position);
                high = Vector2.Max(high, node.Position);
            }
            var positions = new Dictionary<int, Vector2>(nodes.Count);
            foreach (RouteNode node in nodes)
            {
                float x = high.x - low.x > .01f ? Mathf.InverseLerp(low.x, high.x, node.Position.x) : .5f;
                float y = high.y - low.y > .01f ? Mathf.InverseLerp(low.y, high.y, node.Position.y) : .5f;
                positions[node.Id] = new Vector2(12 + 188 * x, 9 + 69 * (1 - y));
            }
            foreach (RouteLink link in links)
            {
                if (!positions.TryGetValue(link.From, out var from) || !positions.TryGetValue(link.To, out var to)) continue;
                Vector2 middle = (from + to) * .5f;
                Vector2 delta = to - from;
                float length = delta.magnitude;
                var line = Box(mapGraph, "Route", new Rect(middle.x - length * .5f, middle.y - 1, length, 2), Border);
                line.rectTransform.localEulerAngles = new Vector3(0, 0, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
            foreach (RouteNode node in nodes)
            {
                Vector2 point = positions[node.Id];
                var rim = Box(mapGraph, string.IsNullOrEmpty(node.Label) ? "Area" : node.Label,
                    new Rect(point.x - 7, point.y - 7, 14, 14), Border);
                var dot = Box(rim.transform, "Status", new Rect(3, 3, 8, 8), Quiet);
                if (node.Optional || node.Boss) rim.transform.localEulerAngles = new Vector3(0, 0, 45);
                markers.Add(new RouteMarker { Node = node, Rim = rim, Dot = dot });
            }
            ColorRoute();
        }

        void ColorRoute()
        {
            foreach (RouteMarker marker in markers)
            {
                RouteNode node = marker.Node;
                bool current = node.Id == displayedNode;
                marker.Rim.color = current ? Accent : node.Boss ? Danger : node.Optional ? Mint : Border;
                marker.Dot.color = current ? Ink : node.Locked ? Well : node.Cleared ? Mint : Quiet;
            }
        }

        void EnsureBuilt()
        {
            if (canvasRoot) return;
            var canvasObject = new GameObject("Glassmarsh UI", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasRoot = (RectTransform)canvasObject.transform;
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;

            var eventSystem = FindFirstObjectByType<EventSystem>();
            if (!eventSystem)
            {
                var eventObject = new GameObject("Glassmarsh Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventObject.transform.SetParent(transform, false);
            }
            else if (!eventSystem.GetComponent<InputSystemUIInputModule>())
            {
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            TouchMode = Application.isMobilePlatform || UnityEngine.SystemInfo.deviceType == DeviceType.Handheld
                || UnityEngine.InputSystem.Touchscreen.current != null;
            gameHud = Stretch(canvasRoot, "RunHUD");
            BuildRunHud();
            modal = Stretch(canvasRoot, "Modal");
            modalFade = modal.gameObject.AddComponent<CanvasGroup>();
            var scrim = modal.gameObject.AddComponent<UnityEngine.UI.Image>();
            scrim.color = Ink;
            modal.gameObject.SetActive(false);
        }

        void BuildRunHud()
        {
            var player = Plate(gameHud, "PlayerVitals", TopLeft, new Vector2(22, -18), new Vector2(316, 124));
            areaText = Label(player, "Area", "", new Rect(16, 11, 284, 33), 24, Paper, true);
            weaponText = Label(player, "Weapon", "", new Rect(16, 42, 152, 23), 15, Muted);
            healthText = Label(player, "Health", "", new Rect(167, 42, 131, 23), 15, Mint, true, TextAlignmentOptions.MidlineRight);
            var healthTrack = Box(player, "HealthTrack", new Rect(16, 70, 284, 10), Well);
            healthInk = Fill(healthTrack.transform, "HealthFill", Mint, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            healthFill = healthInk.rectTransform;
            var dodgeTrack = Box(player, "DodgeTrack", new Rect(16, 95, 100, 5), Well);
            dodgeFill = Fill(dodgeTrack.transform, "DodgeFill", Accent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).rectTransform;
            dodgeText = Label(player, "Dodge", "", new Rect(126, 87, 174, 22), 12, Accent, true);

            var mission = Plate(gameHud, "Mission", TopRight, new Vector2(-22, -18), new Vector2(343, 103));
            stageText = Label(mission, "Stage", "", new Rect(15, 9, 313, 20), 12, Accent, true);
            objectiveText = Label(mission, "Objective", "", new Rect(15, 29, 313, 40), 16, Paper, true, wrap: true);
            seedText = Label(mission, "Seed", "", new Rect(15, 72, 230, 19), 12, Muted);
            timeText = Label(mission, "Time", "", new Rect(248, 70, 79, 23), 16, Paper, true, TextAlignmentOptions.MidlineRight);

            bossPanel = Plate(gameHud, "BossVitals", TopCenter, new Vector2(0, -18), new Vector2(498, 62), Danger);
            bossText = Label(bossPanel, "Name", "", new Rect(16, 8, 466, 24), 17, Paper, true, TextAlignmentOptions.Center);
            var bossTrack = Box(bossPanel, "BossHealthTrack", new Rect(16, 38, 466, 10), Well);
            bossFill = Fill(bossTrack.transform, "BossHealth", Danger, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero).rectTransform;
            bossPanel.gameObject.SetActive(false);

            var controls = Plate(gameHud, "Controls", Vector2.zero, new Vector2(22, 18), new Vector2(309, 64));
            Label(controls, "Movement", "WASD / Arrows   Move     Mouse   Aim", new Rect(13, 9, 284, 21), 13, Muted);
            Label(controls, "Combat", "LMB   Attack     Space   Dodge     E   Exit", new Rect(13, 33, 284, 21), 13, Paper);

            var map = Plate(gameHud, "RouteMap", BottomRight, new Vector2(-22, 18), new Vector2(236, 139));
            Label(map, "RouteCaption", "ROUTE", new Rect(12, 6, 208, 19), 12, Accent, true);
            if (TouchMode)
            {
                controls.gameObject.SetActive(false);
                map.anchorMin = map.anchorMax = map.pivot = TopRight;
                map.anchoredPosition = new Vector2(-22, -129);
                BuildTouchControls();
            }
            mapGraph = Place(map, "Connections", new Rect(12, 25, 212, 88));
            RouteLegend(map, "You", Accent, 13);
            RouteLegend(map, "Optional", Mint, 67);
            RouteLegend(map, "Boss", Danger, 153);

            promptPanel = Plate(gameHud, "Exit", BottomCenter, new Vector2(0, 18), new Vector2(450, 52));
            promptText = Label(promptPanel, "Prompt", "", new Rect(12, 4, 426, 47), 18, Accent, true,
                TextAlignmentOptions.Center, wrap: true);
            promptPanel.gameObject.SetActive(false);
            noticePanel = Plate(gameHud, "Notice", TopCenter, new Vector2(0, -93), new Vector2(506, 57));
            noticeText = Label(noticePanel, "Message", "", new Rect(12, 4, 482, 49), 18, Paper, true,
                TextAlignmentOptions.Center, wrap: true);
            noticePanel.gameObject.SetActive(false);
        }

        void BuildTouchControls()
        {
            touchLayer = Stretch(gameHud, "TouchControls");
            movePad = BuildPad("Move", Vector2.zero, new Vector2(36, 32));
            aimPad = BuildPad("Aim / fire", BottomRight, new Vector2(-36, 32));
            var actions = Plate(touchLayer, "Actions", BottomRight, new Vector2(-32, 245), new Vector2(242, 76));
            MakeButton(actions, "Dodge", new Rect(4, 4, 112, 68), () => DodgeRequested = true, "Dodge");
            MakeButton(actions, "Exit", new Rect(122, 4, 116, 68), () => ExitRequested = true, "Exit");
            var pause = Plate(touchLayer, "PausePlate", TopLeft, new Vector2(22, -152), new Vector2(112, 70));
            MakeButton(pause, "Pause", new Rect(3, 3, 106, 64), () => PauseRequested = true, "Pause");
        }

        MarshTouchPad BuildPad(string title, Vector2 anchor, Vector2 offset)
        {
            var pad = Plate(touchLayer, title, anchor, offset, new Vector2(196, 196));
            var hit = Paint(pad, Color.clear);
            hit.raycastTarget = true;
            Label(pad, "Caption", title, new Rect(0, 9, 196, 30), 22, Paper, true, TextAlignmentOptions.Center);
            var stick = pad.gameObject.AddComponent<MarshTouchPad>();
            stick.Handle = Box(pad, "Thumb", new Rect(0, 0, 42, 42), Mint).rectTransform;
            stick.Handle.anchorMin = stick.Handle.anchorMax = Center;
            stick.Handle.anchoredPosition = Vector2.zero;
            return stick;
        }

        static void RouteLegend(Transform map, string title, Color color, float x)
        {
            var swatch = Box(map, title + "Marker", new Rect(x, 120, 7, 7), color);
            if (title != "You") swatch.transform.localEulerAngles = new Vector3(0, 0, 45);
            Label(map, title, title, new Rect(x + 12, 113, 63, 21), 12, Muted);
        }

        RectTransform OpenModal(string name, Vector2 size, bool keepHud, float opacity, Color? accent = null)
        {
            EnsureBuilt();
            if (modalBody)
            {
                modalBody.gameObject.SetActive(false);
                Destroy(modalBody.gameObject);
            }
            if (touchLayer) touchLayer.gameObject.SetActive(false);
            DodgeRequested = ExitRequested = PauseRequested = false;
            gameHud.gameObject.SetActive(keepHud);
            var scrim = modal.GetComponent<UnityEngine.UI.Image>();
            scrim.color = new Color(Ink.r, Ink.g, Ink.b, opacity);
            modal.gameObject.SetActive(true);
            modalFade.alpha = .25f;
            modalBody = Plate(modal, name, Center, Vector2.zero, size, accent ?? Accent);
            return modalBody;
        }

        static void BuildOption(Transform card, Option option, float width, float height, int index)
        {
            Color accent = index == 1 ? Mint : index == 2 ? Danger : Accent;
            var glyph = Box(card, "Symbol", new Rect(16, 17, 10, 10), option.Available ? accent : Quiet);
            glyph.transform.localEulerAngles = new Vector3(0, 0, index == 1 ? 0 : 45);
            Label(card, "Name", option.Title, new Rect(35, 7, width - 49, 30), 19,
                option.Available ? Paper : Muted, true);
            Label(card, "Description", option.Detail, new Rect(15, 42, width - 29, height - 54), 15,
                option.Available ? Muted : Quiet, wrap: true, valign: TextAlignmentOptions.TopLeft);
        }

        static void RefreshLoadout(List<UnityEngine.UI.Image> cards, int selected)
        {
            for (int i = 0; i < cards.Count; i++) cards[i].enabled = selected == i;
        }

        static TMP_InputField MakeSeedField(Transform parent, int seed, Rect bounds)
        {
            var background = Box(parent, "SeedInput", bounds, Well);
            background.raycastTarget = true;
            var viewport = Place(background.transform, "TextViewport", new Rect(12, 3, bounds.width - 24, bounds.height - 6));
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var text = Label(viewport, "SeedValue", "", new Rect(0, 0, bounds.width - 24, bounds.height - 6), 17, Paper, true);
            var field = background.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = viewport;
            field.textComponent = text;
            field.targetGraphic = background;
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            field.characterLimit = 11;
            field.text = seed.ToString();
            return field;
        }

        static UnityEngine.UI.Button MakeButton(Transform parent, string name, Rect bounds, Action action,
            string text = null, bool primary = false)
        {
            var image = Box(parent, name, bounds, primary ? Accent : Raised);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(255, 249, 211, 255);
            colors.selectedColor = primary ? new Color32(255, 245, 215, 255) : new Color32(216, 255, 243, 255);
            colors.pressedColor = new Color32(173, 190, 186, 255);
            colors.disabledColor = new Color32(119, 137, 143, 255);
            colors.colorMultiplier = 1.27f;
            colors.fadeDuration = .12f;
            button.colors = colors;
            button.onClick.AddListener(() => action());
            if (text != null)
                Label(image.transform, "Label", text, new Rect(5, 0, bounds.width - 10, bounds.height), 16,
                    primary ? Ink : Paper, true, TextAlignmentOptions.Center);
            return button;
        }

        static void SetFocus(UnityEngine.UI.Button button)
        {
            if (EventSystem.current && button.interactable) button.Select();
        }

        static void SetOptionalText(RectTransform panel, TextMeshProUGUI text, string value)
        {
            bool visible = !string.IsNullOrWhiteSpace(value);
            if (panel.gameObject.activeSelf != visible) panel.gameObject.SetActive(visible);
            if (visible) SetText(text, value);
        }

        static void SetText(TextMeshProUGUI text, string value)
        {
            value ??= string.Empty;
            if (text.text != value) text.text = value;
        }

        static RectTransform Plate(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            Color? accent = null)
        {
            var plate = Container(parent, name);
            plate.anchorMin = plate.anchorMax = plate.pivot = anchor;
            plate.anchoredPosition = position;
            plate.sizeDelta = size;
            Fill(plate, "Shadow", new Color(Ink.r, Ink.g, Ink.b, .64f), Vector2.zero, Vector2.one,
                new Vector2(4, -5), new Vector2(4, -5));
            Fill(plate, "Edge", Border, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Fill(plate, "Surface", Panel, Vector2.zero, Vector2.one, Vector2.one, -Vector2.one);
            Fill(plate, "Rule", accent ?? Mint, Vector2.up, new Vector2(0, 1), new Vector2(0, -2), new Vector2(40, 0));
            return plate;
        }

        static TextMeshProUGUI Label(Transform parent, string name, string value, Rect bounds, int size,
            Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
            bool wrap = false, TextAlignmentOptions? valign = null)
        {
            var text = Place(parent, name, bounds).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = color;
            text.richText = false;
            text.alignment = valign ?? alignment;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        static UnityEngine.UI.Image Fill(Transform parent, string name, Color color, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var element = Container(parent, name);
            element.anchorMin = anchorMin;
            element.anchorMax = anchorMax;
            element.offsetMin = offsetMin;
            element.offsetMax = offsetMax;
            return Paint(element, color);
        }

        static UnityEngine.UI.Image Box(Transform parent, string name, Rect bounds, Color color)
        {
            return Paint(Place(parent, name, bounds), color);
        }

        static UnityEngine.UI.Image Paint(RectTransform element, Color color)
        {
            var image = element.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static RectTransform Place(Transform parent, string name, Rect bounds)
        {
            var element = Container(parent, name);
            element.anchorMin = element.anchorMax = TopLeft;
            element.anchoredPosition = new Vector2(bounds.center.x, -bounds.center.y);
            element.sizeDelta = bounds.size;
            return element;
        }

        static RectTransform Stretch(Transform parent, string name)
        {
            var element = Container(parent, name);
            element.anchorMin = Vector2.zero;
            element.anchorMax = Vector2.one;
            element.offsetMin = element.offsetMax = Vector2.zero;
            return element;
        }

        static RectTransform Container(Transform parent, string name)
        {
            var element = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            element.SetParent(parent, false);
            return element;
        }
    }
}



