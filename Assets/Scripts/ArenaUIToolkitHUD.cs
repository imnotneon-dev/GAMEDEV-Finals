using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ArenaUIToolkitHUD : MonoBehaviour
{
    public static ArenaUIToolkitHUD Instance { get; private set; }

    private const string BestWaveKey = "ENDLESS_BEST_WAVE";
    private const string PrefVolumeKey = "CELLSHOCK_VOLUME";
    private const string PrefMusicVolumeKey = "CELLSHOCK_MUSIC_VOLUME";
    private const string PrefSfxVolumeKey = "CELLSHOCK_SFX_VOLUME";
    private const string PrefZoomKey = "CELLSHOCK_CAMERA_FOV";
    private const string PrefQualityKey = "CELLSHOCK_QUALITY";
    private const string PrefFullscreenKey = "CELLSHOCK_FULLSCREEN";

    private static bool skipMainMenuOnLoad = false;

    private struct SkillCardUI
    {
        public SkillType type;
        public VisualElement card;
        public VisualElement fill;
        public Label status;
        public Button upgradeBtn;
        public List<VisualElement> pips;
    }

    // HUD Elements
    private VisualElement rootElement;
    private VisualElement infectionFill;
    private Label infectionPercent;
    private VisualElement wavePanel;
    private Label waveSubtitle;
    private Label waveLabel;
    private VisualElement atpBadge;
    private Label atpLabel;
    private Button pauseHudButton;

    // Interactive Controls for Hover/Click Audio
    private List<Button> boundButtons = new List<Button>();
    private List<Toggle> boundToggles = new List<Toggle>();

    // Custom Bio-Reticle Cursor
    private VisualElement bioCursor;
    private VisualElement bioCursorRing;
    private WhiteBloodCellController cachedPlayer;

    // Center Wave Announcement Banner
    private VisualElement waveBannerOverlay;
    private VisualElement waveBannerCard;
    private Label waveBannerKicker;
    private Label waveBannerTitle;
    private Label waveBannerSub;
    private Coroutine waveBannerRoutine;

    private SkillCardUI cardC;
    private SkillCardUI cardQ;
    private SkillCardUI cardE;
    private SkillCardUI cardX;

    // Main Menu & Animated Background Cells
    private VisualElement mainMenuOverlay;
    private Label mainBestWaveLabel;
    private Button mainStartBtn;
    private Button mainSettingsBtn;
    private Button mainExitBtn;

    private VisualElement petriRingOuter;
    private VisualElement petriRingInner;
    private VisualElement decoWbc;
    private VisualElement decoWbcMembrane;
    private VisualElement decoVirus1;
    private VisualElement decoVirus2;
    private VisualElement decoVirus3;
    private VisualElement decoVirus4;
    private VisualElement decoVesicle1;
    private VisualElement decoVesicle2;
    private VisualElement decoVesicle3;
    private VisualElement decoVesicle4;

    // Pause, Settings, Exit & End Game Overlays
    private VisualElement pauseMenuOverlay;
    private Button pauseResumeBtn;
    private Button pauseRestartBtn;
    private Button pauseSettingsBtn;
    private Button pauseMainMenuBtn;
    private Button pauseExitBtn;

    private VisualElement settingsMenuOverlay;
    private Slider volumeSlider;
    private Label volumeValueLabel;
    private Slider musicSlider;
    private Label musicValueLabel;
    private Slider sfxSlider;
    private Label sfxValueLabel;
    private Slider zoomSlider;
    private Label zoomValueLabel;
    private Button qualityCycleBtn;
    private Toggle fullscreenToggle;
    private Button settingsBackBtn;

    private VisualElement exitModalOverlay;
    private Button exitConfirmBtn;
    private Button exitCancelBtn;

    private VisualElement endGameOverlay;
    private Label endGameStats;
    private Button restartButton;
    private Button endGameMainMenuBtn;

    // State
    private bool isInMainMenu;
    private bool isPaused;
    private bool isSettingsOpen;
    private bool isExitModalOpen;
    private bool settingsOpenedFromMainMenu;
    private int currentQualityIndex;

    private int latestWaveNumber = 1;
    private bool latestWaveIsBoss = false;

    private void Awake()
    {
        Instance = this;
        HideSystemCursor();
    }

    private void OnEnable()
    {
        HideSystemCursor();
        BindUI();
        LoadAndApplySettings();
        InitializeScreenState();
    }

    private void OnDisable()
    {
        UnbindUI();
        UnityEngine.Cursor.visible = true;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            HideSystemCursor();
    }

    private void HideSystemCursor()
    {
        UnityEngine.Cursor.visible = false;
#if !UNITY_EDITOR
        UnityEngine.Cursor.lockState = CursorLockMode.Confined;
#endif
    }

    private void Update()
    {
        if (UnityEngine.Cursor.visible)
            UnityEngine.Cursor.visible = false;

        UpdateBioCursor();

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            HandleEscapeKey();
        }

        if (isInMainMenu)
        {
            AnimateMainMenuCells();
        }
        else if (!isPaused)
        {
            RefreshSkillsHUD();
        }
    }

    private void UpdateBioCursor()
    {
        if (bioCursor == null || rootElement == null) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        bioCursor.style.display = DisplayStyle.Flex;
        bioCursor.style.visibility = Visibility.Visible;

        Vector2 screenPos = mouse.position.ReadValue();
        Vector2 topLeftScreen = new Vector2(screenPos.x, Screen.height - screenPos.y);

        if (rootElement.panel != null)
        {
            Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(rootElement.panel, topLeftScreen);
            if (!float.IsNaN(panelPos.x) && !float.IsNaN(panelPos.y))
            {
                bioCursor.style.left = panelPos.x;
                bioCursor.style.top = panelPos.y;
            }
        }
        else if (Screen.width > 0 && Screen.height > 0)
        {
            float panelW = rootElement.resolvedStyle.width;
            float panelH = rootElement.resolvedStyle.height;
            if (!float.IsNaN(panelW) && panelW > 0f && !float.IsNaN(panelH) && panelH > 0f)
            {
                bioCursor.style.left = (screenPos.x / Screen.width) * panelW;
                bioCursor.style.top = (topLeftScreen.y / Screen.height) * panelH;
            }
        }

        if (bioCursorRing != null)
        {
            float spin = (Time.unscaledTime * 55f) % 360f;
            bioCursorRing.style.rotate = new Rotate(Angle.Degrees(spin));
        }

        if (cachedPlayer == null)
            cachedPlayer = FindAnyObjectByType<WhiteBloodCellController>();

        bool aimingE = !isInMainMenu && !isPaused && cachedPlayer != null && cachedPlayer.IsAimingSkillE;
        bioCursor.EnableInClassList("bio-cursor--aim-e", aimingE);
    }

    private void AnimateMainMenuCells()
    {
        float t = Time.unscaledTime;

        if (petriRingOuter != null)
        {
            float s = 1f + Mathf.Sin(t * 0.7f) * 0.025f;
            petriRingOuter.style.scale = new Scale(new Vector2(s, s));
        }
        if (petriRingInner != null)
        {
            float s = 1f + Mathf.Cos(t * 0.9f) * 0.03f;
            petriRingInner.style.scale = new Scale(new Vector2(s, s));
        }

        if (decoWbc != null)
        {
            float dx = Mathf.Sin(t * 0.85f) * 26f + Mathf.Cos(t * 0.45f) * 12f;
            float dy = Mathf.Cos(t * 0.72f) * 22f;
            decoWbc.style.translate = new Translate(dx, dy);
        }
        if (decoWbcMembrane != null)
        {
            float pulseX = 1f + Mathf.Sin(t * 1.9f) * 0.055f;
            float pulseY = 1f + Mathf.Cos(t * 1.9f) * 0.055f;
            decoWbcMembrane.style.scale = new Scale(new Vector2(pulseX, pulseY));
            decoWbcMembrane.style.rotate = new Rotate(Angle.Degrees(t * 14f));
        }

        AnimateOrbitingVirus(decoVirus1, t, speed: 1.05f, radiusX: 30f, radiusY: 24f, spinSpeed: 28f, phase: 0.2f);
        AnimateOrbitingVirus(decoVirus2, t, speed: 1.35f, radiusX: 24f, radiusY: 28f, spinSpeed: -42f, phase: 1.7f);
        AnimateOrbitingVirus(decoVirus3, t, speed: 0.95f, radiusX: 28f, radiusY: 20f, spinSpeed: 34f, phase: 3.1f);
        AnimateOrbitingVirus(decoVirus4, t, speed: 1.50f, radiusX: 22f, radiusY: 22f, spinSpeed: -50f, phase: 4.5f);

        AnimateDriftingVesicle(decoVesicle1, t, 1.1f, 35f, 25f, 0.5f);
        AnimateDriftingVesicle(decoVesicle2, t, 0.9f, -30f, 32f, 2.1f);
        AnimateDriftingVesicle(decoVesicle3, t, 1.25f, 28f, -28f, 3.8f);
        AnimateDriftingVesicle(decoVesicle4, t, 0.8f, -34f, -22f, 5.0f);
    }

    private void AnimateOrbitingVirus(VisualElement virus, float t, float speed, float radiusX, float radiusY, float spinSpeed, float phase)
    {
        if (virus == null) return;

        float x = Mathf.Cos(t * speed + phase) * radiusX;
        float y = Mathf.Sin(t * (speed * 0.85f) + phase) * radiusY;
        float pulse = 1f + Mathf.Sin(t * 2.4f + phase) * 0.06f;

        virus.style.translate = new Translate(x, y);
        virus.style.rotate = new Rotate(Angle.Degrees((t * spinSpeed) % 360f));
        virus.style.scale = new Scale(new Vector2(pulse, pulse));
    }

    private void AnimateDriftingVesicle(VisualElement vesicle, float t, float speed, float rangeX, float rangeY, float phase)
    {
        if (vesicle == null) return;

        float x = Mathf.Sin(t * speed + phase) * rangeX;
        float y = Mathf.Cos(t * (speed * 0.75f) + phase) * rangeY;
        vesicle.style.translate = new Translate(x, y);
    }

    private void HandleEscapeKey()
    {
        if (isExitModalOpen)
        {
            CloseExitModal();
            return;
        }

        if (isSettingsOpen)
        {
            CloseSettingsMenu();
            return;
        }

        if (isInMainMenu)
            return;

        if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
            return;

        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    private void InitializeScreenState()
    {
        int bestWave = PlayerPrefs.GetInt(BestWaveKey, 1);
        if (mainBestWaveLabel != null)
            mainBestWaveLabel.text = $"RECORD SURVIVED: WAVE {bestWave:00}";

        if (skipMainMenuOnLoad)
        {
            skipMainMenuOnLoad = false;
            isInMainMenu = false;
            isPaused = false;
            HideElement(mainMenuOverlay);
            HideElement(pauseMenuOverlay);
            HideElement(settingsMenuOverlay);
            HideElement(exitModalOverlay);
            Time.timeScale = 1f;
            AudioManager.Instance?.PlayGameplayMusic();
        }
        else
        {
            isInMainMenu = true;
            isPaused = false;
            ShowElement(mainMenuOverlay);
            HideElement(pauseMenuOverlay);
            HideElement(settingsMenuOverlay);
            HideElement(exitModalOverlay);
            Time.timeScale = 0f;
            AudioManager.Instance?.PlayMainMenuMusic();
        }
    }

    private void BindUI()
    {
        UIDocument doc = GetComponent<UIDocument>();
        if (doc == null || doc.rootVisualElement == null)
        {
            Debug.LogWarning("[ArenaUIToolkitHUD] Missing UIDocument root! Assign Panel Settings and ArenaHUD.uxml.", this);
            return;
        }

        rootElement = doc.rootVisualElement;
        VisualElement root = rootElement;

        // Bind hover & click sound effects across every button and toggle
        boundButtons = root.Query<Button>().ToList();
        for (int i = 0; i < boundButtons.Count; i++)
        {
            boundButtons[i].RegisterCallback<PointerEnterEvent>(OnControlPointerEnter);
            boundButtons[i].RegisterCallback<ClickEvent>(OnControlClick);
        }

        boundToggles = root.Query<Toggle>().ToList();
        for (int i = 0; i < boundToggles.Count; i++)
        {
            boundToggles[i].RegisterCallback<PointerEnterEvent>(OnControlPointerEnter);
            boundToggles[i].RegisterCallback<ClickEvent>(OnControlClick);
        }

        // Custom Bio-Reticle Cursor
        bioCursor = root.Q<VisualElement>("bio-cursor");
        bioCursorRing = root.Q<VisualElement>("bio-cursor-ring");

        // Top HUD
        infectionFill = root.Q<VisualElement>("infection-fill");
        infectionPercent = root.Q<Label>("infection-percent");
        wavePanel = root.Q<VisualElement>("wave-panel");
        waveSubtitle = root.Q<Label>("wave-subtitle");
        waveLabel = root.Q<Label>("wave-label");
        atpBadge = root.Q<VisualElement>("atp-badge");
        atpLabel = root.Q<Label>("atp-label");
        pauseHudButton = root.Q<Button>("pause-hud-btn");
        if (pauseHudButton != null) pauseHudButton.clicked += PauseGame;

        // Inset top-left and top-right HUD panels away from screen edges
        ApplyHudEdgeMargins(root);

        // Center Wave Banner
        waveBannerOverlay = root.Q<VisualElement>("wave-banner-overlay");
        waveBannerCard = root.Q<VisualElement>("wave-banner-card");
        waveBannerKicker = root.Q<Label>("wave-banner-kicker");
        waveBannerTitle = root.Q<Label>("wave-banner-title");
        waveBannerSub = root.Q<Label>("wave-banner-sub");

        // Skill Cards: [C] GULP, [Q] ZAP, [E] POP, [X] CELL SHOCK
        cardC = BindSkillCard(root, SkillType.Engulf, "c");
        cardQ = BindSkillCard(root, SkillType.Blink, "q");
        cardE = BindSkillCard(root, SkillType.BioTech, "e");
        cardX = BindSkillCard(root, SkillType.Ult, "x");

        if (cardC.upgradeBtn != null) cardC.upgradeBtn.clicked += OnUpgradeC;
        if (cardQ.upgradeBtn != null) cardQ.upgradeBtn.clicked += OnUpgradeQ;
        if (cardE.upgradeBtn != null) cardE.upgradeBtn.clicked += OnUpgradeE;
        if (cardX.upgradeBtn != null) cardX.upgradeBtn.clicked += OnUpgradeX;

        // Main Menu & Decorative Cells
        mainMenuOverlay = root.Q<VisualElement>("main-menu-overlay");
        mainBestWaveLabel = root.Q<Label>("main-best-wave");
        mainStartBtn = root.Q<Button>("main-start-btn");
        mainSettingsBtn = root.Q<Button>("main-settings-btn");
        mainExitBtn = root.Q<Button>("main-exit-btn");

        petriRingOuter = root.Q<VisualElement>("petri-ring-outer");
        petriRingInner = root.Q<VisualElement>("petri-ring-inner");
        decoWbc = root.Q<VisualElement>("deco-wbc");
        decoWbcMembrane = root.Q<VisualElement>("deco-wbc-membrane");
        decoVirus1 = root.Q<VisualElement>("deco-virus-1");
        decoVirus2 = root.Q<VisualElement>("deco-virus-2");
        decoVirus3 = root.Q<VisualElement>("deco-virus-3");
        decoVirus4 = root.Q<VisualElement>("deco-virus-4");
        decoVesicle1 = root.Q<VisualElement>("deco-vesicle-1");
        decoVesicle2 = root.Q<VisualElement>("deco-vesicle-2");
        decoVesicle3 = root.Q<VisualElement>("deco-vesicle-3");
        decoVesicle4 = root.Q<VisualElement>("deco-vesicle-4");

        if (mainStartBtn != null) mainStartBtn.clicked += StartFromMainMenu;
        if (mainSettingsBtn != null) mainSettingsBtn.clicked += OpenSettingsFromMainMenu;
        if (mainExitBtn != null) mainExitBtn.clicked += OpenExitModal;

        // Pause Menu
        pauseMenuOverlay = root.Q<VisualElement>("pause-menu-overlay");
        pauseResumeBtn = root.Q<Button>("pause-resume-btn");
        pauseRestartBtn = root.Q<Button>("pause-restart-btn");
        pauseSettingsBtn = root.Q<Button>("pause-settings-btn");
        pauseMainMenuBtn = root.Q<Button>("pause-mainmenu-btn");
        pauseExitBtn = root.Q<Button>("pause-exit-btn");

        if (pauseResumeBtn != null) pauseResumeBtn.clicked += ResumeGame;
        if (pauseRestartBtn != null) pauseRestartBtn.clicked += RestartImmediate;
        if (pauseSettingsBtn != null) pauseSettingsBtn.clicked += OpenSettingsFromPause;
        if (pauseMainMenuBtn != null) pauseMainMenuBtn.clicked += ReturnToMainMenu;
        if (pauseExitBtn != null) pauseExitBtn.clicked += OpenExitModal;

        // Settings Menu
        settingsMenuOverlay = root.Q<VisualElement>("settings-menu-overlay");
        volumeSlider = root.Q<Slider>("setting-volume-slider");
        volumeValueLabel = root.Q<Label>("setting-volume-value");
        musicSlider = root.Q<Slider>("setting-music-slider");
        musicValueLabel = root.Q<Label>("setting-music-value");
        sfxSlider = root.Q<Slider>("setting-sfx-slider");
        sfxValueLabel = root.Q<Label>("setting-sfx-value");
        zoomSlider = root.Q<Slider>("setting-zoom-slider");
        zoomValueLabel = root.Q<Label>("setting-zoom-value");
        qualityCycleBtn = root.Q<Button>("setting-quality-btn");
        fullscreenToggle = root.Q<Toggle>("setting-fullscreen-toggle");
        settingsBackBtn = root.Q<Button>("settings-back-btn");

        if (volumeSlider != null) volumeSlider.RegisterValueChangedCallback(OnVolumeChanged);
        if (musicSlider != null) musicSlider.RegisterValueChangedCallback(OnMusicVolumeChanged);
        if (sfxSlider != null) sfxSlider.RegisterValueChangedCallback(OnSfxVolumeChanged);
        if (zoomSlider != null) zoomSlider.RegisterValueChangedCallback(OnZoomChanged);
        if (qualityCycleBtn != null) qualityCycleBtn.clicked += CycleGraphicsQuality;
        if (fullscreenToggle != null) fullscreenToggle.RegisterValueChangedCallback(OnFullscreenChanged);
        if (settingsBackBtn != null) settingsBackBtn.clicked += CloseSettingsMenu;

        // Exit Confirmation Modal
        exitModalOverlay = root.Q<VisualElement>("exit-modal-overlay");
        exitConfirmBtn = root.Q<Button>("exit-confirm-btn");
        exitCancelBtn = root.Q<Button>("exit-cancel-btn");

        if (exitConfirmBtn != null) exitConfirmBtn.clicked += ConfirmExitApplication;
        if (exitCancelBtn != null) exitCancelBtn.clicked += CloseExitModal;

        // End Game
        endGameOverlay = root.Q<VisualElement>("endgame-overlay");
        endGameStats = root.Q<Label>("endgame-stats");
        restartButton = root.Q<Button>("restart-button");
        endGameMainMenuBtn = root.Q<Button>("endgame-mainmenu-btn");

        if (restartButton != null) restartButton.clicked += RestartImmediate;
        if (endGameMainMenuBtn != null) endGameMainMenuBtn.clicked += ReturnToMainMenu;
    }

    private void ApplyHudEdgeMargins(VisualElement root)
    {
        if (root == null) return;

        const float topMargin = 22f;
        const float sideMargin = 28f;

        VisualElement topLeftContainer = FindTopCornerContainer(root, infectionFill, wavePanel);
        if (topLeftContainer != null)
        {
            topLeftContainer.style.marginTop = topMargin;
            topLeftContainer.style.marginLeft = sideMargin;
        }

        VisualElement topRightContainer = FindTopCornerContainer(root, wavePanel, infectionFill);
        if (topRightContainer != null && topRightContainer != topLeftContainer)
        {
            topRightContainer.style.marginTop = topMargin;
            topRightContainer.style.marginRight = sideMargin;
        }
    }

    private VisualElement FindTopCornerContainer(VisualElement root, VisualElement target, VisualElement otherCorner)
    {
        if (target == null) return null;

        VisualElement curr = target;
        while (curr.parent != null && curr.parent != root)
        {
            if (otherCorner != null && IsDescendantOf(otherCorner, curr.parent))
                break;

            curr = curr.parent;
        }

        return curr;
    }

    private bool IsDescendantOf(VisualElement element, VisualElement potentialAncestor)
    {
        VisualElement p = element;
        while (p != null)
        {
            if (p == potentialAncestor) return true;
            p = p.parent;
        }
        return false;
    }

    private void UnbindUI()
    {
        for (int i = 0; i < boundButtons.Count; i++)
        {
            if (boundButtons[i] != null)
            {
                boundButtons[i].UnregisterCallback<PointerEnterEvent>(OnControlPointerEnter);
                boundButtons[i].UnregisterCallback<ClickEvent>(OnControlClick);
            }
        }
        boundButtons.Clear();

        for (int i = 0; i < boundToggles.Count; i++)
        {
            if (boundToggles[i] != null)
            {
                boundToggles[i].UnregisterCallback<PointerEnterEvent>(OnControlPointerEnter);
                boundToggles[i].UnregisterCallback<ClickEvent>(OnControlClick);
            }
        }
        boundToggles.Clear();

        if (pauseHudButton != null) pauseHudButton.clicked -= PauseGame;

        if (cardC.upgradeBtn != null) cardC.upgradeBtn.clicked -= OnUpgradeC;
        if (cardQ.upgradeBtn != null) cardQ.upgradeBtn.clicked -= OnUpgradeQ;
        if (cardE.upgradeBtn != null) cardE.upgradeBtn.clicked -= OnUpgradeE;
        if (cardX.upgradeBtn != null) cardX.upgradeBtn.clicked -= OnUpgradeX;

        if (mainStartBtn != null) mainStartBtn.clicked -= StartFromMainMenu;
        if (mainSettingsBtn != null) mainSettingsBtn.clicked -= OpenSettingsFromMainMenu;
        if (mainExitBtn != null) mainExitBtn.clicked -= OpenExitModal;

        if (pauseResumeBtn != null) pauseResumeBtn.clicked -= ResumeGame;
        if (pauseRestartBtn != null) pauseRestartBtn.clicked -= RestartImmediate;
        if (pauseSettingsBtn != null) pauseSettingsBtn.clicked -= OpenSettingsFromPause;
        if (pauseMainMenuBtn != null) pauseMainMenuBtn.clicked -= ReturnToMainMenu;
        if (pauseExitBtn != null) pauseExitBtn.clicked -= OpenExitModal;

        if (volumeSlider != null) volumeSlider.UnregisterValueChangedCallback(OnVolumeChanged);
        if (musicSlider != null) musicSlider.UnregisterValueChangedCallback(OnMusicVolumeChanged);
        if (sfxSlider != null) sfxSlider.UnregisterValueChangedCallback(OnSfxVolumeChanged);
        if (zoomSlider != null) zoomSlider.UnregisterValueChangedCallback(OnZoomChanged);
        if (qualityCycleBtn != null) qualityCycleBtn.clicked -= CycleGraphicsQuality;
        if (fullscreenToggle != null) fullscreenToggle.UnregisterValueChangedCallback(OnFullscreenChanged);
        if (settingsBackBtn != null) settingsBackBtn.clicked -= CloseSettingsMenu;

        if (exitConfirmBtn != null) exitConfirmBtn.clicked -= ConfirmExitApplication;
        if (exitCancelBtn != null) exitCancelBtn.clicked -= CloseExitModal;

        if (restartButton != null) restartButton.clicked -= RestartImmediate;
        if (endGameMainMenuBtn != null) endGameMainMenuBtn.clicked -= ReturnToMainMenu;
    }

    private void OnControlPointerEnter(PointerEnterEvent evt)
    {
        if (evt.currentTarget is VisualElement el && el.enabledSelf)
            AudioManager.Instance?.PlayButtonHover();
    }

    private void OnControlClick(ClickEvent evt)
    {
        if (evt.currentTarget is VisualElement el && el.enabledSelf)
            AudioManager.Instance?.PlayButtonClick();
    }

    // =========================================================
    // SCREEN & MODAL NAVIGATION
    // =========================================================

    private void StartFromMainMenu()
    {
        isInMainMenu = false;
        isPaused = false;
        HideElement(mainMenuOverlay);
        Time.timeScale = 1f;

        AudioManager.Instance?.PlayGameplayMusic();
        TriggerWaveAnnouncement(latestWaveNumber, latestWaveIsBoss);
    }

    public void PauseGame()
    {
        if (isInMainMenu) return;
        if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded) return;

        isPaused = true;
        Time.timeScale = 0f;
        ShowElement(pauseMenuOverlay);
    }

    public void ResumeGame()
    {
        isPaused = false;
        isSettingsOpen = false;
        isExitModalOpen = false;
        HideElement(pauseMenuOverlay);
        HideElement(settingsMenuOverlay);
        HideElement(exitModalOverlay);
        Time.timeScale = 1f;
    }

    private void OpenSettingsFromMainMenu()
    {
        settingsOpenedFromMainMenu = true;
        isSettingsOpen = true;
        HideElement(mainMenuOverlay);
        ShowElement(settingsMenuOverlay);
    }

    private void OpenSettingsFromPause()
    {
        settingsOpenedFromMainMenu = false;
        isSettingsOpen = true;
        HideElement(pauseMenuOverlay);
        ShowElement(settingsMenuOverlay);
    }

    private void CloseSettingsMenu()
    {
        isSettingsOpen = false;
        PlayerPrefs.Save();
        HideElement(settingsMenuOverlay);

        if (settingsOpenedFromMainMenu)
            ShowElement(mainMenuOverlay);
        else
            ShowElement(pauseMenuOverlay);
    }

    private void OpenExitModal()
    {
        isExitModalOpen = true;
        ShowElement(exitModalOverlay);
    }

    private void CloseExitModal()
    {
        isExitModalOpen = false;
        HideElement(exitModalOverlay);
    }

    private void ConfirmExitApplication()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void RestartImmediate()
    {
        skipMainMenuOnLoad = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        skipMainMenuOnLoad = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // =========================================================
    // CONFIGURABLE SETTINGS LOGIC
    // =========================================================

    private void LoadAndApplySettings()
    {
        float savedVol = PlayerPrefs.GetFloat(PrefVolumeKey, 100f);
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(savedVol);
        ApplyVolume(savedVol);

        float savedMusic = PlayerPrefs.GetFloat(PrefMusicVolumeKey, 75f);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(savedMusic);
        ApplyMusicVolume(savedMusic);

        float savedSfx = PlayerPrefs.GetFloat(PrefSfxVolumeKey, 85f);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(savedSfx);
        ApplySfxVolume(savedSfx);

        float defaultFov = Camera.main != null ? Camera.main.fieldOfView : 60f;
        float savedFov = PlayerPrefs.GetFloat(PrefZoomKey, defaultFov);
        if (zoomSlider != null) zoomSlider.SetValueWithoutNotify(savedFov);
        ApplyCameraZoom(savedFov);

        string[] names = QualitySettings.names;
        int fallbackQuality = names.Length > 0 ? names.Length - 1 : 0;
        currentQualityIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefQualityKey, fallbackQuality), 0, Mathf.Max(0, names.Length - 1));
        ApplyQuality(currentQualityIndex);

        bool savedFullscreen = PlayerPrefs.GetInt(PrefFullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        if (fullscreenToggle != null) fullscreenToggle.SetValueWithoutNotify(savedFullscreen);
        ApplyFullscreen(savedFullscreen);
    }

    private void OnVolumeChanged(ChangeEvent<float> evt)
    {
        ApplyVolume(evt.newValue);
        PlayerPrefs.SetFloat(PrefVolumeKey, evt.newValue);
    }

    private void ApplyVolume(float percent)
    {
        AudioListener.volume = Mathf.Clamp01(percent / 100f);
        if (volumeValueLabel != null)
            volumeValueLabel.text = $"{Mathf.RoundToInt(percent)}%";
    }

    private void OnMusicVolumeChanged(ChangeEvent<float> evt)
    {
        ApplyMusicVolume(evt.newValue);
        PlayerPrefs.SetFloat(PrefMusicVolumeKey, evt.newValue);
    }

    private void ApplyMusicVolume(float percent)
    {
        AudioManager.Instance?.SetMusicVolume(percent / 100f);
        if (musicValueLabel != null)
            musicValueLabel.text = $"{Mathf.RoundToInt(percent)}%";
    }

    private void OnSfxVolumeChanged(ChangeEvent<float> evt)
    {
        ApplySfxVolume(evt.newValue);
        PlayerPrefs.SetFloat(PrefSfxVolumeKey, evt.newValue);
    }

    private void ApplySfxVolume(float percent)
    {
        AudioManager.Instance?.SetSfxVolume(percent / 100f);
        if (sfxValueLabel != null)
            sfxValueLabel.text = $"{Mathf.RoundToInt(percent)}%";
    }

    private void OnZoomChanged(ChangeEvent<float> evt)
    {
        ApplyCameraZoom(evt.newValue);
        PlayerPrefs.SetFloat(PrefZoomKey, evt.newValue);
    }

    private void ApplyCameraZoom(float fov)
    {
        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            if (cam.orthographic)
                cam.orthographicSize = Mathf.Lerp(7f, 15f, Mathf.InverseLerp(45f, 80f, fov));
            else
                cam.fieldOfView = fov;
        }

        if (zoomValueLabel != null)
        {
            string tag = fov <= 52f ? "CLOSE" : (fov >= 70f ? "WIDE" : "STANDARD");
            zoomValueLabel.text = $"{tag} ({Mathf.RoundToInt(fov)}°)";
        }
    }

    private void CycleGraphicsQuality()
    {
        string[] names = QualitySettings.names;
        if (names == null || names.Length == 0) return;

        currentQualityIndex = (currentQualityIndex + 1) % names.Length;
        ApplyQuality(currentQualityIndex);
        PlayerPrefs.SetInt(PrefQualityKey, currentQualityIndex);
    }

    private void ApplyQuality(int index)
    {
        string[] names = QualitySettings.names;
        if (names == null || names.Length == 0) return;

        int clamped = Mathf.Clamp(index, 0, names.Length - 1);
        QualitySettings.SetQualityLevel(clamped, true);
        if (qualityCycleBtn != null)
            qualityCycleBtn.text = names[clamped].ToUpperInvariant();
    }

    private void OnFullscreenChanged(ChangeEvent<bool> evt)
    {
        ApplyFullscreen(evt.newValue);
        PlayerPrefs.SetInt(PrefFullscreenKey, evt.newValue ? 1 : 0);
    }

    private void ApplyFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
    }

    // =========================================================
    // LIVE SKILL CARDS & TELEMETRY HUD
    // =========================================================

    private SkillCardUI BindSkillCard(VisualElement root, SkillType type, string suffix)
    {
        SkillCardUI ui = new SkillCardUI
        {
            type = type,
            card = root.Q<VisualElement>($"skill-card-{suffix}"),
            fill = root.Q<VisualElement>($"fill-{suffix}"),
            status = root.Q<Label>($"status-{suffix}"),
            upgradeBtn = root.Q<Button>($"upgrade-btn-{suffix}"),
            pips = new List<VisualElement>()
        };

        VisualElement pipRow = root.Q<VisualElement>($"pips-{suffix}");
        if (pipRow != null)
        {
            foreach (VisualElement child in pipRow.Children())
            {
                ui.pips.Add(child);
            }
        }

        return ui;
    }

    private void OnUpgradeC() => TryUpgrade(SkillType.Engulf);
    private void OnUpgradeQ() => TryUpgrade(SkillType.Blink);
    private void OnUpgradeE() => TryUpgrade(SkillType.BioTech);
    private void OnUpgradeX() => TryUpgrade(SkillType.Ult);

    private void TryUpgrade(SkillType skill)
    {
        if (SkillUpgradeManager.Instance != null && SkillUpgradeManager.Instance.TryUpgradeSkill(skill))
        {
            AudioManager.Instance?.PlaySkillUpgrade();
            RefreshSkillsHUD();
        }
    }

    private void RefreshSkillsHUD()
    {
        SkillUpgradeManager mgr = SkillUpgradeManager.Instance;
        if (mgr == null) return;

        bool hasAnyPoints = mgr.availableUpgradePoints > 0 || mgr.availableUltPoints > 0;
        if (atpLabel != null)
        {
            atpLabel.text = mgr.availableUltPoints > 0
                ? $"ATP: {mgr.availableUpgradePoints}   |   ULT CORE: {mgr.availableUltPoints}"
                : $"ATP UPGRADES: {mgr.availableUpgradePoints}";
            atpLabel.EnableInClassList("atp-label--active", hasAnyPoints);
        }
        if (atpBadge != null)
        {
            atpBadge.EnableInClassList("atp-badge--active", hasAnyPoints);
        }

        UpdateCooldownCard(cardC, mgr.EngulfRemainingCD, mgr.EngulfCooldown, mgr, isUlt: false);
        UpdateCooldownCard(cardQ, mgr.BlinkRemainingCD, mgr.BlinkCooldown, mgr, isUlt: false);
        UpdateCooldownCard(cardE, mgr.BioTechRemainingCD, mgr.BioTechCooldown, mgr, isUlt: false);
        UpdateCooldownCard(cardX, mgr.UltRemainingCD, mgr.UltCooldown, mgr, isUlt: true);
    }

    private void UpdateCooldownCard(SkillCardUI ui, float remaining, float maxCD, SkillUpgradeManager mgr, bool isUlt)
    {
        if (ui.card == null) return;

        if (!mgr.IsUnlocked(ui.type))
        {
            if (isUlt)
            {
                ui.card.EnableInClassList("skill-card--ult-ready", false);
                if (ui.fill != null)
                {
                    ui.fill.style.width = Length.Percent(0f);
                    ui.fill.EnableInClassList("skill-fill--ult-ready", false);
                }
            }
            else
            {
                ui.card.EnableInClassList("skill-card--cooldown", true);
                if (ui.fill != null)
                    ui.fill.style.width = Length.Percent(0f);
            }

            if (ui.status != null)
            {
                ui.status.text = isUlt ? "LOCKED  //  WAVE 10" : "LOCKED";
                ui.status.EnableInClassList("skill-status--cooldown", true);
            }

            UpdateUpgradeControls(ui, mgr);
            return;
        }

        bool onCooldown = remaining > 0.05f;
        float readyPct = onCooldown ? Mathf.Clamp01(1f - (remaining / Mathf.Max(0.1f, maxCD))) * 100f : 100f;

        if (isUlt)
        {
            ui.card.EnableInClassList("skill-card--ult-ready", !onCooldown);
            if (ui.fill != null)
            {
                ui.fill.style.width = Length.Percent(readyPct);
                ui.fill.EnableInClassList("skill-fill--ult-ready", !onCooldown);
            }
        }
        else
        {
            ui.card.EnableInClassList("skill-card--cooldown", onCooldown);
            if (ui.fill != null)
                ui.fill.style.width = Length.Percent(readyPct);
        }

        if (ui.status != null)
        {
            ui.status.text = onCooldown ? $"COOLDOWN  //  {remaining:0.0}s" : $"READY  //  {maxCD:0.0}s";
            ui.status.EnableInClassList("skill-status--cooldown", onCooldown);
        }

        UpdateUpgradeControls(ui, mgr);
    }

    private void UpdateUpgradeControls(SkillCardUI ui, SkillUpgradeManager mgr)
    {
        int level = mgr.GetLevel(ui.type);
        int maxLevel = mgr.GetMaxLevel(ui.type);
        bool isMaxed = level >= maxLevel;
        bool canUpgrade = mgr.CanUpgrade(ui.type);

        for (int i = 0; i < ui.pips.Count; i++)
        {
            ui.pips[i].EnableInClassList("pip--filled", i < level);
        }

        if (ui.upgradeBtn != null)
        {
            ui.upgradeBtn.SetEnabled(canUpgrade);
            ui.upgradeBtn.EnableInClassList("upgrade-btn--max", isMaxed);
            ui.upgradeBtn.EnableInClassList("upgrade-btn--disabled", !isMaxed && !canUpgrade);
            ui.upgradeBtn.text = isMaxed ? "MAX" : "+";
        }
    }

    public void SetInfection(float currentInfection, float maxInfection = 100f)
    {
        float pct = Mathf.Clamp((currentInfection / Mathf.Max(1f, maxInfection)) * 100f, 0f, 100f);

        if (infectionFill != null)
            infectionFill.style.width = Length.Percent(pct);

        if (infectionPercent != null)
            infectionPercent.text = $"{Mathf.RoundToInt(pct)}%";
    }

    public void SetWave(int currentWave, bool isBossWave)
    {
        latestWaveNumber = currentWave;
        latestWaveIsBoss = isBossWave;

        if (waveLabel != null)
            waveLabel.text = $"WAVE {currentWave:00}";

        bool isSpecial = WaveSpawner.Instance != null
            && WaveSpawner.Instance.IsCurrentWaveSpecial
            && !string.IsNullOrEmpty(WaveSpawner.Instance.CurrentSpecialEnemyName);

        if (waveSubtitle != null)
        {
            if (isSpecial)
                waveSubtitle.text = $"SPECIAL // {WaveSpawner.Instance.CurrentSpecialEnemyName} SWARM";
            else if (isBossWave)
                waveSubtitle.text = "WARNING // O.M.G. OUTBREAK";
            else
                waveSubtitle.text = "ENDLESS BIO-PROTOCOL";

            waveSubtitle.EnableInClassList("wave-subtitle--boss", isBossWave || isSpecial);
        }

        if (wavePanel != null)
            wavePanel.EnableInClassList("wave-panel--boss", isBossWave || isSpecial);

        if (!isInMainMenu)
        {
            TriggerWaveAnnouncement(currentWave, isBossWave);
        }
    }

    private void TriggerWaveAnnouncement(int waveNumber, bool isBossWave)
    {
        if (waveBannerOverlay == null) return;

        bool isSpecial = WaveSpawner.Instance != null
            && WaveSpawner.Instance.IsCurrentWaveSpecial
            && !string.IsNullOrEmpty(WaveSpawner.Instance.CurrentSpecialEnemyName);

        bool alertStyle = isSpecial || isBossWave;

        AudioManager.Instance?.PlayWaveStart(alertStyle);

        if (waveBannerTitle != null)
            waveBannerTitle.text = $"WAVE {waveNumber:00}";

        if (waveBannerKicker != null)
        {
            if (isSpecial)
                waveBannerKicker.text = "ANOMALY DETECTED // MONOTYPE SWARM";
            else if (isBossWave)
                waveBannerKicker.text = "CRITICAL BIO-HAZARD";
            else if (waveNumber == 10 || waveNumber == 20 || waveNumber == 30)
                waveBannerKicker.text = "ULTIMATE CORE AVAILABLE (+1)";
            else if (waveNumber >= 2 && waveNumber % 2 == 0)
                waveBannerKicker.text = "ATP UPGRADE AVAILABLE (+1)";
            else
                waveBannerKicker.text = "INCOMING PATHOGEN WAVE";

            waveBannerKicker.EnableInClassList("wave-banner-kicker--special", alertStyle);
        }

        if (waveBannerSub != null)
        {
            if (isSpecial)
                waveBannerSub.text = $"ALL-{WaveSpawner.Instance.CurrentSpecialEnemyName} OUTBREAK";
            else if (isBossWave)
                waveBannerSub.text = "O.M.G. COLOSSUS BREACH";
            else
                waveBannerSub.text = GetWaveMilestoneHint(waveNumber);

            waveBannerSub.EnableInClassList("wave-banner-sub--special", alertStyle);
        }

        if (waveBannerCard != null)
            waveBannerCard.EnableInClassList("wave-banner-card--special", alertStyle);

        if (waveBannerRoutine != null)
            StopCoroutine(waveBannerRoutine);

        waveBannerRoutine = StartCoroutine(ShowWaveBannerRoutine());
    }

    private string GetWaveMilestoneHint(int wave)
    {
        return wave switch
        {
            1 => "DEFEND THE CELL MEMBRANE",
            2 => "NEW STRAIN: ZIP  //  UNLOCK A SKILL [C / Q / E]",
            4 => "NEW STRAIN: B.O.M.B. KNOCKBACK BRUISER",
            6 => "NEW STRAIN: G.L.I.T.C.H. PHASE SHIFTER",
            8 => "NEW STRAIN: GOO-POD BIO-SPAWNER",
            10 => "CELL SHOCK [X] UNLOCKABLE",
            15 => "NEW STRAIN: M.I.T.O. SPLITTER",
            20 => "APEX THREAT: O.M.G. ERUPTOR",
            _ => "PURGE ALL PATHOGENS"
        };
    }

    private IEnumerator ShowWaveBannerRoutine()
    {
        ShowElement(waveBannerOverlay);
        yield return null;
        waveBannerOverlay.AddToClassList("wave-banner-overlay--visible");

        float timer = 0f;
        while (timer < 2.2f)
        {
            if (!isPaused)
                timer += Time.deltaTime;
            yield return null;
        }

        waveBannerOverlay.RemoveFromClassList("wave-banner-overlay--visible");
        yield return new WaitForSeconds(0.26f);
        HideElement(waveBannerOverlay);
        waveBannerRoutine = null;
    }

    public void ShowEndGame(int waveReached, int bestWave)
    {
        if (endGameOverlay == null) return;

        AudioManager.Instance?.PlayGameOver();
        ShowElement(endGameOverlay);

        if (endGameStats != null)
            endGameStats.text = $"WAVE REACHED: {waveReached:00}   |   BEST: {bestWave:00}";
    }

    private void ShowElement(VisualElement el)
    {
        if (el != null) el.RemoveFromClassList("hidden");
    }

    private void HideElement(VisualElement el)
    {
        if (el != null) el.AddToClassList("hidden");
    }
}