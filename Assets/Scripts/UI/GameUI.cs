using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CityLife
{
    public enum NotifyKind { Info, MissionStart, MissionComplete, Warning }

    /// <summary>Builds and drives every screen: main menu, settings, controls, pause, HUD and toasts.</summary>
    public class GameUI : MonoBehaviour
    {
        public static GameUI Instance { get; private set; }

        public MissionManager missions;
        public InteractionSystem interaction;
        public PlayerController player;

        Canvas canvas;
        RectTransform root;
        GameObject menuRoot, settingsRoot, controlsRoot, pauseRoot, hudRoot;
        bool settingsFromPause, pausedPrev;

        // HUD
        Text moneyText, speedText, speedUnit, missionTitle, missionObj, missionInfo, missionHint, promptKey, promptText, moneyDelta;
        Image speedFill;
        GameObject missionPanel, promptPanel, speedPanel, minimapPanel;
        RawImage minimapImage;
        RectTransform toastRoot;
        float moneyDeltaTimer;
        int shownMoney = -1;

        class Toast { public RectTransform rt; public CanvasGroup cg; public float life; public float total; }
        readonly List<Toast> toasts = new List<Toast>();

        // settings widgets to refresh
        Text gfxLabel, fullLabel, miniLabel;

        public static void Notify(string title, string sub, NotifyKind kind)
        {
            if (Instance != null) Instance.AddToast(title, sub, kind);
        }

        void Awake()
        {
            Instance = this;
            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            BuildCanvas();
            BuildMenu();
            BuildSettings();
            BuildControls();
            BuildPause();
            BuildHud();
        }

        void Start()
        {
            var gm = GameManager.Instance;
            gm.StateChanged += OnState;
            gm.MoneyChanged += OnMoney;
            OnState(gm.State);
            RefreshMoney(true);
            if (Minimap.Instance != null) minimapImage.texture = Minimap.Instance.Texture;
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null) { gm.StateChanged -= OnState; gm.MoneyChanged -= OnMoney; }
        }

        // ------------------------------------------------------------ construction
        void BuildCanvas()
        {
            var go = new GameObject("UI Canvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            root = go.GetComponent<RectTransform>();
        }

        RectTransform FullScreen(string name, bool dim)
        {
            var r = UIFactory.Rect(name, root);
            UIFactory.Stretch(r);
            if (dim)
            {
                var img = r.gameObject.AddComponent<Image>();
                img.sprite = UIFactory.White();
                img.color = new Color(0.02f, 0.04f, 0.09f, 0.55f);
                img.raycastTarget = true;
            }
            return r;
        }

        void BuildMenu()
        {
            var r = FullScreen("MainMenu", false);
            menuRoot = r.gameObject;

            // left gradient-ish panel
            var side = UIFactory.Box(r, "SidePanel", new Color(0.04f, 0.06f, 0.12f, 0.78f), false);
            UIFactory.Place(side.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(760, 1200));

            var title = UIFactory.Shadowed(UIFactory.Label(r, "CITY LIFE", 120, UIFactory.Accent, TextAnchor.MiddleLeft, "Title"));
            UIFactory.Place(title.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(90, 300), new Vector2(660, 130));
            var title2 = UIFactory.Shadowed(UIFactory.Label(r, "3D", 120, UIFactory.TextMain, TextAnchor.MiddleLeft, "Title3D"));
            UIFactory.Place(title2.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(470, 300), new Vector2(200, 130));
            var sub = UIFactory.Label(r, "Explore. Drive. Deliver.", 34, UIFactory.TextDim, TextAnchor.MiddleLeft, "Subtitle");
            UIFactory.Place(sub.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(96, 220), new Vector2(600, 50));

            string[] names = { "PLAY", "SETTINGS", "CONTROLS", "QUIT" };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                var b = UIFactory.MakeButton(r, names[i], new Vector2(420, 82), () => MenuClick(idx),
                    i == 0 ? UIFactory.Accent : UIFactory.PanelLight, 38);
                UIFactory.Place(b.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(96, 90 - i * 100), new Vector2(420, 82));
                if (i == 0) b.GetComponentInChildren<Text>().color = new Color(0.1f, 0.08f, 0.02f);
            }

            var credit = UIFactory.Label(r, "Low-poly models by Kenney (CC0)  -  Unity 2022.3", 22, UIFactory.TextDim, TextAnchor.LowerLeft, "Credits");
            UIFactory.Place(credit.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 30), new Vector2(900, 40));
        }

        void MenuClick(int i)
        {
            var gm = GameManager.Instance;
            switch (i)
            {
                case 0: gm.StartGame(); break;
                case 1: OpenSettings(false); break;
                case 2: controlsRoot.transform.SetAsLastSibling(); controlsRoot.SetActive(true); break;
                case 3: gm.QuitGame(); break;
            }
        }

        void BuildSettings()
        {
            var r = FullScreen("Settings", true);
            settingsRoot = r.gameObject;

            var card = UIFactory.Box(r, "Card", UIFactory.Panel);
            UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 820));
            var t = UIFactory.Label(card.rectTransform, "SETTINGS", 62, UIFactory.Accent, TextAnchor.MiddleCenter);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(600, 80));

            float y = -150f;
            AddSlider(card.rectTransform, "Master volume", ref y, 0f, 1f, GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
            AddSlider(card.rectTransform, "Effects volume", ref y, 0f, 1f, GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);
            AddSlider(card.rectTransform, "Ambient volume", ref y, 0f, 1f, GameSettings.AmbientVolume, v => GameSettings.AmbientVolume = v);
            AddSlider(card.rectTransform, "Mouse sensitivity", ref y, 0.2f, 3f, GameSettings.MouseSensitivity, v => GameSettings.MouseSensitivity = v);

            gfxLabel = AddToggleRow(card.rectTransform, "Graphics quality", ref y, () => { GameSettings.GraphicsPreset = (GameSettings.GraphicsPreset + 1) % 3; RefreshSettingsLabels(); });
            fullLabel = AddToggleRow(card.rectTransform, "Fullscreen", ref y, () => { GameSettings.Fullscreen = !GameSettings.Fullscreen; RefreshSettingsLabels(); });
            miniLabel = AddToggleRow(card.rectTransform, "Minimap", ref y, () => { GameSettings.ShowMinimap = !GameSettings.ShowMinimap; RefreshSettingsLabels(); });

            var back = UIFactory.MakeButton(card.rectTransform, "BACK", new Vector2(300, 74), CloseSettings, UIFactory.Accent, 36);
            UIFactory.Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(300, 74));
            back.GetComponentInChildren<Text>().color = new Color(0.1f, 0.08f, 0.02f);

            RefreshSettingsLabels();
            settingsRoot.SetActive(false);
        }

        void AddSlider(RectTransform parent, string label, ref float y, float min, float max, float val, System.Action<float> cb)
        {
            var l = UIFactory.Label(parent, label, 32, UIFactory.TextMain, TextAnchor.MiddleLeft);
            UIFactory.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(60, y), new Vector2(360, 50));
            var s = UIFactory.MakeSlider(parent, new Vector2(400, 50), min, max, val, cb);
            UIFactory.Place(s.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-60, y), new Vector2(400, 50));
            y -= 78f;
        }

        Text AddToggleRow(RectTransform parent, string label, ref float y, System.Action click)
        {
            var l = UIFactory.Label(parent, label, 32, UIFactory.TextMain, TextAnchor.MiddleLeft);
            UIFactory.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(60, y), new Vector2(360, 50));
            var b = UIFactory.MakeButton(parent, "", new Vector2(400, 58), click, UIFactory.PanelLight, 30);
            UIFactory.Place(b.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-60, y), new Vector2(400, 58));
            y -= 78f;
            return b.GetComponentInChildren<Text>();
        }

        void RefreshSettingsLabels()
        {
            if (gfxLabel != null) gfxLabel.text = GameSettings.GraphicsNames[GameSettings.GraphicsPreset];
            if (fullLabel != null) fullLabel.text = GameSettings.Fullscreen ? "On" : "Off";
            if (miniLabel != null) miniLabel.text = GameSettings.ShowMinimap ? "On" : "Off";
        }

        void OpenSettings(bool fromPause)
        {
            settingsFromPause = fromPause;
            RefreshSettingsLabels();
            settingsRoot.transform.SetAsLastSibling();
            settingsRoot.SetActive(true);
        }

        void CloseSettings()
        {
            settingsRoot.SetActive(false);
            PlayerPrefs.Save();
        }

        void BuildControls()
        {
            var r = FullScreen("Controls", true);
            controlsRoot = r.gameObject;
            var card = UIFactory.Box(r, "Card", UIFactory.Panel);
            UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 860));
            var t = UIFactory.Label(card.rectTransform, "CONTROLS", 62, UIFactory.Accent, TextAnchor.MiddleCenter);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(600, 80));

            string[,] rows =
            {
                { "W A S D", "Move / drive" }, { "Mouse", "Look around" }, { "Shift", "Run" }, { "Space", "Jump  /  handbrake in car" },
                { "E", "Enter or exit a car" }, { "F", "Start a delivery job at a depot" }, { "R", "Reset a flipped car" }, { "H", "Horn" },
                { "C", "Change camera view (in car)" }, { "Backspace", "Cancel current job" }, { "Esc", "Pause" },
            };
            float y = -140f;
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                var k = UIFactory.Box(card.rectTransform, "Key", UIFactory.PanelLight);
                UIFactory.Place(k.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(70, y), new Vector2(240, 54));
                var kt = UIFactory.Label(k.rectTransform, rows[i, 0], 30, UIFactory.Accent, TextAnchor.MiddleCenter);
                UIFactory.Stretch(kt.rectTransform);
                var d = UIFactory.Label(card.rectTransform, rows[i, 1], 32, UIFactory.TextMain, TextAnchor.MiddleLeft);
                UIFactory.Place(d.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(340, y), new Vector2(620, 54));
                y -= 58f;
            }
            var back = UIFactory.MakeButton(card.rectTransform, "BACK", new Vector2(300, 74), () => controlsRoot.SetActive(false), UIFactory.Accent, 36);
            UIFactory.Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(300, 74));
            back.GetComponentInChildren<Text>().color = new Color(0.1f, 0.08f, 0.02f);
            controlsRoot.SetActive(false);
        }

        void BuildPause()
        {
            var r = FullScreen("Pause", true);
            pauseRoot = r.gameObject;
            var card = UIFactory.Box(r, "Card", UIFactory.Panel);
            UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 640));
            var t = UIFactory.Label(card.rectTransform, "PAUSED", 70, UIFactory.Accent, TextAnchor.MiddleCenter);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(500, 90));
            string[] names = { "RESUME", "SETTINGS", "CONTROLS", "MAIN MENU", "QUIT GAME" };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                var b = UIFactory.MakeButton(card.rectTransform, names[i], new Vector2(400, 70), () => PauseClick(idx),
                    i == 0 ? UIFactory.Accent : UIFactory.PanelLight, 34);
                UIFactory.Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170 - i * 90), new Vector2(400, 70));
                if (i == 0) b.GetComponentInChildren<Text>().color = new Color(0.1f, 0.08f, 0.02f);
            }
            pauseRoot.SetActive(false);
        }

        void PauseClick(int i)
        {
            var gm = GameManager.Instance;
            switch (i)
            {
                case 0: gm.Resume(); break;
                case 1: OpenSettings(true); break;
                case 2: controlsRoot.transform.SetAsLastSibling(); controlsRoot.SetActive(true); break;
                case 3: gm.QuitToMenu(); break;
                case 4: gm.QuitGame(); break;
            }
        }

        void BuildHud()
        {
            var r = FullScreen("HUD", false);
            hudRoot = r.gameObject;

            // --- money (top right)
            var mp = UIFactory.Box(r, "Money", UIFactory.Panel);
            UIFactory.Place(mp.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -32), new Vector2(330, 80));
            var coin = UIFactory.Box(mp.rectTransform, "Coin", UIFactory.Accent, false);
            coin.sprite = UIFactory.Circle(); coin.type = Image.Type.Simple;
            UIFactory.Place(coin.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(46, 46));
            var coinT = UIFactory.Label(coin.rectTransform, "$", 34, new Color(0.25f, 0.16f, 0f), TextAnchor.MiddleCenter);
            UIFactory.Stretch(coinT.rectTransform);
            moneyText = UIFactory.Label(mp.rectTransform, "0", 46, UIFactory.TextMain, TextAnchor.MiddleRight);
            UIFactory.Place(moneyText.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(240, 70));
            moneyDelta = UIFactory.Label(r, "", 36, UIFactory.Good, TextAnchor.MiddleRight, "MoneyDelta");
            UIFactory.Place(moneyDelta.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -122), new Vector2(330, 50));

            // --- mission panel (top left)
            var mi = UIFactory.Box(r, "MissionPanel", UIFactory.Panel);
            missionPanel = mi.gameObject;
            UIFactory.Place(mi.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -32), new Vector2(520, 190));
            var accent = UIFactory.Box(mi.rectTransform, "Accent", UIFactory.Accent, false);
            UIFactory.Place(accent.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(8, 150));
            missionTitle = UIFactory.Label(mi.rectTransform, "", 36, UIFactory.Accent, TextAnchor.MiddleLeft);
            UIFactory.Place(missionTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -18), new Vector2(470, 44));
            missionObj = UIFactory.Label(mi.rectTransform, "", 28, UIFactory.TextMain, TextAnchor.UpperLeft);
            missionObj.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.Place(missionObj.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -68), new Vector2(470, 40));
            missionInfo = UIFactory.Label(mi.rectTransform, "", 28, UIFactory.Accent2, TextAnchor.MiddleLeft);
            UIFactory.Place(missionInfo.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -112), new Vector2(470, 36));
            missionHint = UIFactory.Label(mi.rectTransform, "Backspace: cancel job", 20, UIFactory.TextDim, TextAnchor.MiddleLeft);
            UIFactory.Place(missionHint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 12), new Vector2(400, 30));
            missionPanel.SetActive(false);

            // --- minimap (bottom left)
            var mm = UIFactory.Box(r, "MinimapPanel", new Color(0.04f, 0.06f, 0.12f, 0.95f), false);
            mm.sprite = UIFactory.Circle(); mm.type = Image.Type.Simple;
            minimapPanel = mm.gameObject;
            UIFactory.Place(mm.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(36, 36), new Vector2(292, 292));
            var mask = UIFactory.Box(mm.rectTransform, "Mask", Color.white, false);
            mask.sprite = UIFactory.Circle(); mask.type = Image.Type.Simple;
            UIFactory.Stretch(mask.rectTransform, 8, 8, 8, 8);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var raw = UIFactory.Rect("Map", mask.rectTransform);
            UIFactory.Stretch(raw);
            minimapImage = raw.gameObject.AddComponent<RawImage>();
            minimapImage.raycastTarget = false;
            var ring = UIFactory.Box(mm.rectTransform, "Ring", new Color(1f, 0.72f, 0.16f, 0.9f), false);
            ring.sprite = RingSprite(); ring.type = Image.Type.Simple;
            UIFactory.Stretch(ring.rectTransform);
            var north = UIFactory.Label(mm.rectTransform, "", 20, UIFactory.TextDim, TextAnchor.MiddleCenter);
            north.gameObject.SetActive(false);

            // --- speedometer (bottom right)
            var sp = UIFactory.Box(r, "Speedometer", UIFactory.Panel);
            speedPanel = sp.gameObject;
            UIFactory.Place(sp.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 36), new Vector2(340, 150));
            speedText = UIFactory.Shadowed(UIFactory.Label(sp.rectTransform, "0", 82, UIFactory.TextMain, TextAnchor.MiddleRight));
            UIFactory.Place(speedText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-110, -14), new Vector2(200, 90));
            speedUnit = UIFactory.Label(sp.rectTransform, "KM/H", 30, UIFactory.Accent, TextAnchor.MiddleLeft);
            UIFactory.Place(speedUnit.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -42), new Vector2(110, 40));
            var track = UIFactory.Box(sp.rectTransform, "Track", new Color(0.02f, 0.04f, 0.09f, 1f));
            UIFactory.Place(track.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(300, 22));
            speedFill = UIFactory.Box(track.rectTransform, "Fill", UIFactory.Accent, false);
            speedFill.type = Image.Type.Filled; speedFill.fillMethod = Image.FillMethod.Horizontal; speedFill.fillOrigin = 0;
            UIFactory.Stretch(speedFill.rectTransform, 3, 3, 3, 3);
            speedPanel.SetActive(false);

            // --- interaction prompt (bottom center)
            var pp = UIFactory.Box(r, "Prompt", UIFactory.Panel);
            promptPanel = pp.gameObject;
            UIFactory.Place(pp.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(660, 84));
            var key = UIFactory.Box(pp.rectTransform, "Key", UIFactory.Accent);
            UIFactory.Place(key.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(56, 56));
            promptKey = UIFactory.Label(key.rectTransform, "E", 38, new Color(0.15f, 0.1f, 0f), TextAnchor.MiddleCenter);
            UIFactory.Stretch(promptKey.rectTransform);
            promptText = UIFactory.Label(pp.rectTransform, "", 32, UIFactory.TextMain, TextAnchor.MiddleLeft);
            UIFactory.Place(promptText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(94, 0), new Vector2(550, 60));
            promptPanel.SetActive(false);

            // --- toasts (top center)
            toastRoot = UIFactory.Rect("Toasts", r);
            UIFactory.Place(toastRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(760, 600));

            hudRoot.SetActive(false);
        }

        static Sprite ringSprite;
        static Sprite RingSprite()
        {
            if (ringSprite != null) return ringSprite;
            const int S = 256;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            float c = (S - 1) * 0.5f, ro = S * 0.5f - 1f, ri = ro - 7f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Clamp01(ro - d + 0.5f) * Mathf.Clamp01(d - ri + 0.5f);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            ringSprite = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return ringSprite;
        }

        // ------------------------------------------------------------ state
        void OnState(GameState s)
        {
            menuRoot.SetActive(s == GameState.Menu);
            hudRoot.SetActive(s != GameState.Menu);
            pauseRoot.SetActive(s == GameState.Paused);
            if (s == GameState.Paused) pauseRoot.transform.SetAsLastSibling();
            if (s != GameState.Paused && s != GameState.Menu) { settingsRoot.SetActive(false); controlsRoot.SetActive(false); }
            if (s == GameState.Playing) PlayerPrefs.Save();
        }

        void OnMoney(int m)
        {
            int diff = m - Mathf.Max(0, shownMoney);
            if (shownMoney >= 0 && diff != 0)
            {
                moneyDelta.text = (diff > 0 ? "+$" : "-$") + Mathf.Abs(diff);
                moneyDelta.color = diff > 0 ? UIFactory.Good : UIFactory.Bad;
                moneyDeltaTimer = 2.5f;
            }
            RefreshMoney(false);
        }

        void RefreshMoney(bool force)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            shownMoney = gm.Money;
            moneyText.text = gm.Money.ToString("N0");
        }

        // ------------------------------------------------------------ per frame
        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            // Escape handling inside menus
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (settingsRoot.activeSelf) { AudioManager.PlayUI("ui_back"); CloseSettings(); }
                else if (controlsRoot.activeSelf) { AudioManager.PlayUI("ui_back"); controlsRoot.SetActive(false); }
                else if (gm.State == GameState.Paused && pausedPrev) { AudioManager.PlayUI("ui_back"); gm.Resume(); }
            }

            pausedPrev = gm.State == GameState.Paused;
            if (gm.State == GameState.Menu) { UpdateToasts(); return; }

            UpdateHud(gm);
            UpdateToasts();
        }

        void UpdateHud(GameManager gm)
        {
            if (moneyDeltaTimer > 0f)
            {
                moneyDeltaTimer -= Time.unscaledDeltaTime;
                var c = moneyDelta.color; c.a = Mathf.Clamp01(moneyDeltaTimer); moneyDelta.color = c;
                if (moneyDeltaTimer <= 0f) moneyDelta.text = "";
            }

            bool playing = gm.State == GameState.Playing;
            minimapPanel.SetActive(GameSettings.ShowMinimap);

            // speedometer
            bool inCar = player != null && player.InVehicle && player.Vehicle != null;
            speedPanel.SetActive(inCar);
            if (inCar)
            {
                float kmh = Mathf.Abs(player.Vehicle.SpeedKmh);
                speedText.text = Mathf.RoundToInt(kmh).ToString();
                speedFill.fillAmount = Mathf.Clamp01(kmh / 140f);
                speedFill.color = Color.Lerp(UIFactory.Accent2, UIFactory.Bad, Mathf.InverseLerp(80f, 140f, kmh));
            }

            // prompt
            bool showPrompt = playing && interaction != null && !string.IsNullOrEmpty(interaction.CurrentPrompt);
            promptPanel.SetActive(showPrompt);
            if (showPrompt) { promptKey.text = interaction.CurrentKey; promptText.text = interaction.CurrentPrompt; }

            // mission
            var m = missions != null ? missions.Active : null;
            missionPanel.SetActive(m != null);
            if (m != null && m.Current != null)
            {
                missionTitle.text = m.title;
                missionObj.text = m.Current.description;
                int dist = Mathf.RoundToInt(missions.DistanceToObjective);
                int t = Mathf.RoundToInt(m.elapsed);
                string par = m.elapsed < m.parTime ? "  (bonus until " + FormatTime(m.parTime) + ")" : "";
                missionInfo.text = dist + " m   |   " + FormatTime(t) + "   |   $" + m.reward;
                missionHint.text = "Backspace: cancel job" + par;
            }
        }

        static string FormatTime(float s)
        {
            int t = Mathf.RoundToInt(s);
            return (t / 60) + ":" + (t % 60).ToString("00");
        }

        // ------------------------------------------------------------ toasts
        void AddToast(string title, string sub, NotifyKind kind)
        {
            Color accent = UIFactory.Accent2;
            float life = 4f;
            float h = 96f;
            switch (kind)
            {
                case NotifyKind.MissionStart: accent = UIFactory.Accent; life = 5f; break;
                case NotifyKind.MissionComplete: accent = UIFactory.Good; life = 6f; h = 120f; break;
                case NotifyKind.Warning: accent = UIFactory.Bad; break;
            }
            if (kind != NotifyKind.MissionStart && kind != NotifyKind.MissionComplete) AudioManager.PlayUI("notify", 0.7f);

            var box = UIFactory.Box(toastRoot, "Toast", UIFactory.Panel);
            var cg = box.gameObject.AddComponent<CanvasGroup>();
            cg.interactable = false; cg.blocksRaycasts = false;
            box.rectTransform.sizeDelta = new Vector2(640, h);
            var bar = UIFactory.Box(box.rectTransform, "Bar", accent, false);
            UIFactory.Place(bar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(10, h - 20));
            var tt = UIFactory.Shadowed(UIFactory.Label(box.rectTransform, title, kind == NotifyKind.MissionComplete ? 46 : 34, accent, TextAnchor.MiddleLeft));
            UIFactory.Place(tt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -12), new Vector2(580, 50));
            var st = UIFactory.Label(box.rectTransform, sub ?? "", 26, UIFactory.TextMain, TextAnchor.MiddleLeft);
            UIFactory.Place(st.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(34, 14), new Vector2(590, 40));

            toasts.Add(new Toast { rt = box.rectTransform, cg = cg, life = life, total = life });
        }

        void UpdateToasts()
        {
            float y = 0f;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var t = toasts[i];
                if (t.rt == null) { toasts.RemoveAt(i); continue; }
                t.life -= Time.unscaledDeltaTime;
                if (t.life <= 0f) { Destroy(t.rt.gameObject); toasts.RemoveAt(i); }
            }
            // newest on top
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var t = toasts[i];
                float age = t.total - t.life;
                float a = Mathf.Clamp01(age / 0.25f) * Mathf.Clamp01(t.life / 0.6f);
                t.cg.alpha = a;
                float slide = (1f - Mathf.Clamp01(age / 0.25f)) * 40f;
                UIFactory.Place(t.rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -y + slide), t.rt.sizeDelta);
                y += t.rt.sizeDelta.y + 12f;
            }
        }
    }
}
