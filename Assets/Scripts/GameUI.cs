using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// All game UI, built in code: HUD (health bar, snowballs, wave, weapons, boss bar),
// crosshair, and the menus (starting weapon, upgrade cards, pause, win / lose).
// Menus pause the game. To use your own art, put this component on an object in
// the scene and fill the sprite slots below; empty slots use plain colored boxes.
[DefaultExecutionOrder(-90)]
public class GameUI : MonoBehaviour
{
    public static GameUI Instance { get; private set; }

    [Header("Art (optional)")]
    [Tooltip("Empty or Unity's built-in font = Aclonica from Assets/Resources/Fonts.")]
    public Font font;
    [Tooltip("All text sizes are multiplied by this.")]
    public float fontScale = 1f;
    public Sprite panelSprite;
    public Sprite cardSprite;
    [Tooltip("Frame for every button and box. Empty = the upgrade card's frame (Resources/UI/CardPanel).")]
    public Sprite buttonSprite;
    [Tooltip("Bow on buttons and title boxes. Empty = Resources/UI/CardBow.")]
    public Sprite bowSprite;
    [Tooltip("Diamond on the sides of buttons and boxes. Empty = Resources/UI/CardGem.")]
    public Sprite gemSprite;
    public Sprite barBackgroundSprite;
    public Sprite healthFillSprite;
    public Sprite bossFillSprite;
    public Sprite crosshairSprite;

    [Header("Colors")]
    [Tooltip("Colour of all text.")]
    public Color textColor = Color.black;
    [Tooltip("Light-blue icy outline around every text.")]
    public Color textGlowColor = new Color(0.68f, 0.89f, 1f, 1f);
    [Tooltip("Colour of the thin ice cracks inside the letters.")]
    public Color crackColor = new Color(0.68f, 0.89f, 1f, 1f);
    [Tooltip("How many cracks: 0 = none, 1 = lots.")]
    [Range(0f, 1f)]
    public float crackAmount = 0.5f;
    [Tooltip("Material for all text. Empty = the cracked-ice look (Resources/UI/IceText.shader).")]
    public Material textMaterial;
    public Color overlayColor = new Color(0.9f, 0.95f, 1f, 0.88f);
    public Color cardColor = new Color(0.92f, 0.96f, 1f);
    public Color buttonColor = new Color(0.85f, 0.92f, 1f);
    public Color darkTextColor = Color.black;
    public Color healthColor = new Color(0.9f, 0.25f, 0.3f);
    public Color bossColor = new Color(0.65f, 0.35f, 0.9f);
    public Color barBackgroundColor = new Color(1f, 1f, 1f, 0.7f);
    public Color crosshairColor = Color.white;

    public bool IsMenuOpen => modalOpen;

    // Bumped when the default colours change, so a Game UI saved in the scene gets them once.
    private const int CurrentStyleVersion = 3;
    [SerializeField, HideInInspector]
    private int styleVersion;

#if UNITY_EDITOR
    void OnValidate()
    {
        if (styleVersion < CurrentStyleVersion)
        {
            textColor = Color.black;
            textGlowColor = new Color(0.68f, 0.89f, 1f, 1f);
            darkTextColor = Color.black;
            overlayColor = new Color(0.9f, 0.95f, 1f, 0.88f);
            barBackgroundColor = new Color(1f, 1f, 1f, 0.7f);
            styleVersion = CurrentStyleVersion;
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif

    private class CardInfo
    {
        public string tag;
        public string title;
        public string body;
        public Sprite icon;
        public bool disabled;
        public bool infoOnly;   // just a panel of text: no number key, not clickable
    }

    private RectTransform canvasRect;

    // HUD
    private RectTransform healthFill;
    private Image healthFillImage;      // penguin health bar: filled image (null = plain bar)
    private Image healthFace;
    private Sprite[] faceSprites;       // happy, worried, hurt
    private Text healthText;
    private Text infoText;
    private Text waveText;
    private Text weaponsText;
    private Text aimHintText;
    private GameObject bossBar;
    private RectTransform bossFill;
    private Text bossText;
    private CanvasGroup announceGroup;
    private Text announceTitle;
    private Text announceSubtitle;
    private float announceTimer;
    private RectTransform crosshair;

    // Menus
    private GameObject modalRoot;
    private Text modalTitle;
    private Text modalSubtitle;
    private RectTransform cardRow;
    private RectTransform buttonColumn;
    private RectTransform footerRow;
    private readonly List<(Key key, Action action)> footerHotkeys = new List<(Key, Action)>();
    private readonly List<Action> cardHotkeys = new List<Action>();
    private readonly Queue<Action> pendingMenus = new Queue<Action>();
    private bool modalOpen;
    private bool pauseMenuOpen;
    private bool endScreenShown;

    private Snowman snowman;

    void Awake()
    {
        Instance = this;
        if (font == null || font.name == "LegacyRuntime")
        {
            Font aclonica = Resources.Load<Font>("Fonts/Aclonica");
            font = aclonica != null ? aclonica : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // Aclonica is already a heavy font; only the built-in one needs faking bold.
        boldStyle = font != null && font.name == "LegacyRuntime" ? FontStyle.Bold : FontStyle.Normal;

        if (textMaterial == null)
        {
            Shader ice = Resources.Load<Shader>("UI/IceText");
            if (ice != null && ice.isSupported)
            {
                textMaterial = new Material(ice);
                ApplyCrackSettings();
            }
        }

        LoadCardArt();
        EnsureEventSystem();
        BuildCanvas();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        Cursor.visible = true;
    }

    void Start()
    {
        snowman = FindAnyObjectByType<Snowman>();
    }

    // Sends the crack colour and amount to the text material (also live while playing).
    private void ApplyCrackSettings()
    {
        if (textMaterial != null && textMaterial.HasProperty("_CrackColor"))
        {
            textMaterial.SetColor("_CrackColor", crackColor);
            textMaterial.SetFloat("_CrackAmount", crackAmount);
        }
    }

    void Update()
    {
        ApplyCrackSettings();
        UpdateHud();
        UpdateAnnouncement();
        UpdateCrosshair();
        HandleKeys();
    }

    // ================= Public API =================

    // Shown once at the start. onStart runs when the player presses Play.
    public void ShowHowToPlay(Action onStart)
    {
        List<CardInfo> cards = new List<CardInfo>
        {
            new CardInfo { infoOnly = true, tag = "MOVE & FIGHT", title = "Move & Throw",
                body = "WASD or arrow keys to move.\n\nYou throw snowballs at the nearest enemy by yourself.\n\nEsc: pause, or switch to mouse aim." },
            new CardInfo { infoOnly = true, tag = "GOAL", title = "Build the Snowman",
                body = "Enemies drop snowballs. Pick them up, then stand next to the snowman to add them.\n\nFinish this wave's part to end the wave." },
            new CardInfo { infoOnly = true, tag = "SHOPS", title = "Get Stronger",
                body = "Each finished part opens the Gun Shop (new weapons) or the Upgrade Shop (boosts).\n\nYou start with the Pistol." },
            new CardInfo { infoOnly = true, tag = "WATCH OUT", title = "Survive",
                body = "A red ! means a dash is coming: step aside!\n\nDodge the thrown ornaments.\n\nLast 5 waves and beat Evil Santa." },
        };

        Request(() => OpenCardsModal("How to Play", "", cards, index => { }, new List<FooterButton>
        {
            new FooterButton { label = "Play   [Enter]", key = Key.Enter, action = () =>
            {
                CloseModal(true);
                onStart?.Invoke();
            } },
        }));
    }

    // What the two shops need from the Game Manager.
    public class ShopSetup
    {
        public Func<List<UpgradeCard>> buildGunShop;      // new weapons
        public Func<List<UpgradeCard>> buildUpgradeShop;  // stat boosts and weapon upgrades
        public Func<int> rerollsLeft;
        public Action spendReroll;
        public Action onDone;                             // called after a card is picked

        // Dealt once, so going Back and in again doesn't give free new cards.
        public List<UpgradeCard> gunCards;
        public List<UpgradeCard> upgradeCards;
    }

    // After a snowman stage: pick the Gun Shop or the Upgrade Shop, then one card in it.
    public void ShowShops(ShopSetup setup)
    {
        Request(() => OpenShopChoice(setup));
    }

    private void OpenShopChoice(ShopSetup setup)
    {
        if (setup.gunCards == null) setup.gunCards = setup.buildGunShop();
        if (setup.upgradeCards == null) setup.upgradeCards = setup.buildUpgradeShop();
        bool hasGuns = setup.gunCards.Count > 0;
        bool hasUpgrades = setup.upgradeCards.Count > 0;

        List<CardInfo> shops = new List<CardInfo>
        {
            new CardInfo
            {
                tag = "GUN SHOP",
                title = "New Weapon",
                body = hasGuns
                    ? $"Add a new snowball weapon. It fires together with the ones you have.\n\n{setup.gunCards.Count} for sale"
                    : "You already own every weapon.",
                disabled = !hasGuns,
            },
            new CardInfo
            {
                tag = "UPGRADE SHOP",
                title = "Upgrades",
                body = "Stat boosts and weapon level-ups.\n\n" + RerollText(setup),
                disabled = !hasUpgrades,
            },
        };

        OpenCardsModal("Snowman stage finished!", "Choose a shop", shops, index => OpenShop(setup, index == 0), null);
    }

    private void OpenShop(ShopSetup setup, bool gunShop)
    {
        List<UpgradeCard> upgrades = gunShop ? setup.gunCards : setup.upgradeCards;
        List<CardInfo> cards = new List<CardInfo>();
        foreach (UpgradeCard card in upgrades)
        {
            cards.Add(new CardInfo
            {
                tag = card.kind == CardKind.Stat ? "STAT UPGRADE" : card.kind == CardKind.NewWeapon ? "NEW WEAPON" : "WEAPON UPGRADE",
                title = card.title,
                body = card.description,
                icon = card.icon,
            });
        }

        List<FooterButton> footer = new List<FooterButton>
        {
            new FooterButton { label = "Back   [B]", action = () => OpenShopChoice(setup), key = Key.B },
        };

        if (!gunShop && setup.rerollsLeft != null)
        {
            int left = setup.rerollsLeft();
            footer.Add(new FooterButton
            {
                label = left > 0 ? $"Reroll  ({left} left)   [R]" : "No rerolls left",
                key = Key.R,
                action = left > 0
                    ? () =>
                    {
                        setup.spendReroll();
                        setup.upgradeCards = setup.buildUpgradeShop();
                        OpenShop(setup, false);
                    }
                    : (Action)null,
            });
        }

        OpenCardsModal(gunShop ? "Gun Shop" : "Upgrade Shop", gunShop ? "Pick a new weapon" : "Pick an upgrade", cards, index =>
        {
            CloseModal(true);
            upgrades[index].apply?.Invoke();
            setup.onDone?.Invoke();
        }, footer);
    }

    private static string RerollText(ShopSetup setup)
    {
        if (setup.rerollsLeft == null) return "";
        int left = setup.rerollsLeft();
        return left == 1 ? "1 reroll left" : $"{left} rerolls left";
    }

    public void ShowEndScreen(bool won)
    {
        endScreenShown = true;
        pendingMenus.Clear();
        if (modalOpen)
        {
            CloseModal(false);
        }

        GameManager gm = GameManager.Instance;
        string subtitle = won
            ? $"All {(gm != null ? gm.TotalWaves : 5)} waves survived. The elves are defeated!"
            : gm != null ? $"You fell on wave {gm.CurrentWave} of {gm.TotalWaves}" : "";

        OpenModal(won ? "Victory!" : "Game Over", subtitle, () =>
        {
            AddButton("Play again", () => GameManager.Instance?.Restart());
        });
    }

    public void Announce(string title, string subtitle, float seconds)
    {
        announceTitle.text = title;
        announceSubtitle.text = subtitle;
        announceSubtitle.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
        announceTimer = seconds;
    }

    // ================= Menus =================

    private class FooterButton
    {
        public string label;
        public Action action;   // null = greyed out
        public Key key;
    }

    // onPick must close the menu itself (or open the next screen in it).
    private void OpenCardsModal(string title, string subtitle, List<CardInfo> cards, Action<int> onPick,
                                List<FooterButton> footer)
    {
        OpenModal(title, subtitle, () =>
        {
            for (int i = 0; i < cards.Count; i++)
            {
                int index = i;
                bool disabled = cards[i].disabled;
                bool infoOnly = cards[i].infoOnly;
                Action pick = disabled || infoOnly ? () => { } : () => onPick(index);
                Button card = CreateCard(cards[i], i + 1, pick);
                card.interactable = !disabled && !infoOnly;
                if (!infoOnly)
                {
                    cardHotkeys.Add(pick);
                }
            }

            if (footer != null)
            {
                foreach (FooterButton f in footer)
                {
                    Button button = AddButton(f.label, f.action ?? (() => { }), footerRow);
                    button.interactable = f.action != null;
                    LayoutElement size = button.GetComponent<LayoutElement>();
                    size.preferredWidth = 440f;
                    if (f.action != null)
                    {
                        footerHotkeys.Add((f.key, f.action));
                    }
                }
            }
        });
    }

    private void OpenPauseMenu()
    {
        pauseMenuOpen = true;
        OpenModal("Paused", "", BuildPauseButtons);
    }

    private void BuildPauseButtons()
    {
        AddButton("Resume", ClosePauseMenu);
        string aimLabel = PlayerWeapons.Aim == AimMode.AutoNearest ? "Aim: Auto (nearest enemy)" : "Aim: Crosshair (hold left mouse)";
        AddButton(aimLabel, () =>
        {
            PlayerWeapons.Aim = PlayerWeapons.Aim == AimMode.AutoNearest ? AimMode.Crosshair : AimMode.AutoNearest;
            ClearModalContent();
            BuildPauseButtons();
        });
        AddButton("Restart", () => GameManager.Instance?.Restart());
    }

    private void ClosePauseMenu()
    {
        pauseMenuOpen = false;
        CloseModal(true);
    }

    // Menus wait their turn if one is already open.
    private void Request(Action open)
    {
        if (modalOpen || endScreenShown)
        {
            if (!endScreenShown)
            {
                pendingMenus.Enqueue(open);
            }

            return;
        }

        open();
    }

    private void OpenModal(string title, string subtitle, Action buildContent)
    {
        ClearModalContent();
        SetPanelText(modalTitle, title);
        SetPanelText(modalSubtitle, subtitle);
        buildContent();
        buttonWindow.SetActive(HasActiveChild(buttonColumn));

        modalRoot.SetActive(true);
        modalOpen = true;
        Time.timeScale = 0f;
    }

    private void CloseModal(bool showNext)
    {
        modalRoot.SetActive(false);
        modalOpen = false;
        pauseMenuOpen = false;
        ClearModalContent();

        if (showNext && pendingMenus.Count > 0)
        {
            pendingMenus.Dequeue()();
            return;
        }

        if (!endScreenShown)
        {
            Time.timeScale = 1f;
        }
    }

    private void ClearModalContent()
    {
        cardHotkeys.Clear();
        footerHotkeys.Clear();
        foreach (RectTransform parent in new[] { cardRow, buttonColumn, footerRow })
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }
    }

    private void HandleKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (modalOpen)
        {
            foreach ((Key key, Action action) in footerHotkeys)
            {
                if (keyboard[key].wasPressedThisFrame)
                {
                    action();
                    return;
                }
            }
        }

        if (modalOpen && cardHotkeys.Count > 0)
        {
            Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
            for (int i = 0; i < cardHotkeys.Count && i < keys.Length; i++)
            {
                if (keyboard[keys[i]].wasPressedThisFrame)
                {
                    cardHotkeys[i]();
                    return;
                }
            }
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (pauseMenuOpen)
            {
                ClosePauseMenu();
            }
            else if (!modalOpen && GameManager.Instance != null && GameManager.Instance.IsPlaying)
            {
                OpenPauseMenu();
            }
        }
    }

    // ================= HUD =================

    private void UpdateHud()
    {
        GameManager gm = GameManager.Instance;
        PlayerHealth health = gm != null ? gm.Health : null;
        PlayerWeapons weapons = gm != null ? gm.Weapons : null;

        if (health != null)
        {
            if (healthFillImage != null)
            {
                healthFillImage.fillAmount = Mathf.Clamp01(health.Fraction);
                healthFace.sprite = FaceFor(health.Fraction);
            }
            else
            {
                SetFill(healthFill, health.Fraction);
            }

            healthText.text = $"{Mathf.CeilToInt(health.Current)} / {Mathf.CeilToInt(health.maxHealth)}";
        }

        string info = $"Snowballs: {(gm != null && gm.player != null ? gm.player.coinCount : 0)}";
        if (snowman != null)
        {
            info += $"\nSnowman: {snowman.Deposited} / {snowman.Required}";
        }

        SetPanelText(infoText, info);

        if (gm != null)
        {
            switch (gm.State)
            {
                case GameState.Fighting:
                    if (gm.SnowmanFinishedThisWave && gm.ActiveBoss != null)
                    {
                        SetPanelText(waveText, $"Wave {gm.CurrentWave} / {gm.TotalWaves}    Defeat the {gm.ActiveBoss.typeName}!");
                    }
                    else if (snowman != null)
                    {
                        SetPanelText(waveText, $"Wave {gm.CurrentWave} / {gm.TotalWaves}    Build the snowman: {snowman.Deposited} / {snowman.Required}");
                    }
                    else
                    {
                        SetPanelText(waveText, $"Wave {gm.CurrentWave} / {gm.TotalWaves}");
                    }
                    break;
                case GameState.Break:
                    SetPanelText(waveText, $"Next wave in {Mathf.CeilToInt(gm.BreakTimeLeft)}");
                    break;
                case GameState.WaveIntro:
                    SetPanelText(waveText, $"Wave {gm.CurrentWave} / {gm.TotalWaves}");
                    break;
                default:
                    SetPanelText(waveText, "");
                    break;
            }
        }

        if (weapons != null)
        {
            string list = "";
            foreach (PlayerWeapons.OwnedWeapon weapon in weapons.Owned)
            {
                list += $"{weapon.definition.displayName}  <color=#1f5fa8>Lv {weapon.level}</color>\n";
            }

            SetPanelText(weaponsText, list.TrimEnd('\n'));
        }

        SetPanelText(aimHintText, PlayerWeapons.Aim == AimMode.AutoNearest
            ? "Aim: Auto    [Esc] Pause"
            : "Aim: Crosshair (hold left mouse)    [Esc] Pause");

        Enemy boss = null;
        foreach (Enemy enemy in Enemy.All)
        {
            if (enemy != null && enemy.isBoss && !enemy.IsDead)
            {
                boss = enemy;
                break;
            }
        }

        bossBar.SetActive(boss != null);
        if (boss != null)
        {
            SetFill(bossFill, boss.MaxHealth > 0f ? boss.health / boss.MaxHealth : 0f);
            bossText.text = boss.typeName;
        }
    }

    private void UpdateAnnouncement()
    {
        if (announceTimer > 0f)
        {
            announceTimer -= Time.unscaledDeltaTime;
        }

        announceGroup.alpha = Mathf.Clamp01(announceTimer / 0.4f);
    }

    private void UpdateCrosshair()
    {
        bool show = PlayerWeapons.Aim == AimMode.Crosshair && !modalOpen &&
                    GameManager.Instance != null && GameManager.Instance.IsPlaying;
        crosshair.gameObject.SetActive(show);
        Cursor.visible = !show;

        if (show && Mouse.current != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Mouse.current.position.ReadValue(), null, out Vector2 local);
            crosshair.anchoredPosition = local;
        }
    }

    private static void SetFill(RectTransform fill, float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        fill.gameObject.SetActive(fraction > 0.005f);
        fill.anchorMax = new Vector2(fraction, 1f);
    }

    // ================= Building =================

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<InputSystemUIInputModule>();
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject("Game Canvas");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();
        canvasRect = canvasObject.GetComponent<RectTransform>();
        Transform root = canvasObject.transform;

        // Every HUD element sits in a small box made from the upgrade card's frame.
        // Health bar, top-left.
        float infoY = -98f;
        if (!BuildPenguinHealthBar(root))
        {
            RectTransform healthBar = CreateBar(root, "Health Bar", new Vector2(440f, 54f), healthFillSprite, healthColor, out healthFill);
            Place(healthBar, new Vector2(0f, 1f), new Vector2(30f, -30f));
            healthText = CreateText("Health Text", healthBar, 24, TextAnchor.MiddleCenter);
            Stretch(healthText.rectTransform);
        }
        else
        {
            infoY = -150f;
        }

        infoText = CreateTextPanel("Info", root, 28, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(30f, infoY), HudFrame, false);

        // Wave, top-center.
        waveText = CreateTextPanel("Wave", root, 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -22f), HudFrame, false);

        // Boss bar, under the wave box.
        RectTransform bossRect = CreateBar(root, "Boss Bar", new Vector2(800f, 48f), bossFillSprite, bossColor, out bossFill);
        Place(bossRect, new Vector2(0.5f, 1f), new Vector2(0f, -170f));
        bossBar = bossRect.gameObject;
        bossText = CreateText("Boss Name", bossRect, 28, TextAnchor.LowerCenter);
        Place(bossText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 42f), new Vector2(760f, 40f));
        AddShadow(bossText);

        // Weapons, bottom-left. Aim hint, bottom-right.
        weaponsText = CreateTextPanel("Weapons", root, 26, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(30f, 30f), HudFrame, false);
        aimHintText = CreateTextPanel("Aim Hint", root, 22, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-30f, 30f), HudFrame, false);

        // Announcement, upper middle: a card-style box with the bow on top.
        Image announceFrame = CreateFrame("Announcement", root, PanelFrame);
        announceFrame.raycastTarget = false;
        GameObject announce = announceFrame.gameObject;
        announceGroup = announce.AddComponent<CanvasGroup>();
        announceGroup.alpha = 0f;
        announceGroup.blocksRaycasts = false;
        Place(announceFrame.rectTransform, new Vector2(0.5f, 0.7f), Vector2.zero);
        FitToContent(announceFrame, PanelFrame, true);
        announceTitle = CreateText("Title", announce.transform, 84, TextAnchor.MiddleCenter);
        announceTitle.fontStyle = boldStyle;
        announceTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
        AddShadow(announceTitle);
        announceSubtitle = CreateText("Subtitle", announce.transform, 36, TextAnchor.MiddleCenter);
        announceSubtitle.horizontalOverflow = HorizontalWrapMode.Overflow;
        AddShadow(announceSubtitle);
        Decorate(announceFrame.rectTransform, PanelFrame, true, 0.5f, 0.75f);

        BuildCrosshair(root);
        BuildModal(root);
    }

    private void BuildCrosshair(Transform root)
    {
        GameObject go = new GameObject("Crosshair", typeof(RectTransform));
        go.transform.SetParent(root, false);
        crosshair = go.GetComponent<RectTransform>();
        crosshair.anchorMin = crosshair.anchorMax = new Vector2(0.5f, 0.5f);
        crosshair.sizeDelta = new Vector2(56f, 56f);

        if (crosshairSprite != null)
        {
            Image image = go.AddComponent<Image>();
            image.sprite = crosshairSprite;
            image.color = crosshairColor;
            image.raycastTarget = false;
        }
        else
        {
            // Four short lines around the center.
            Vector2[] offsets = { new Vector2(0, 17), new Vector2(0, -17), new Vector2(17, 0), new Vector2(-17, 0) };
            for (int i = 0; i < offsets.Length; i++)
            {
                Image line = CreateImage("Line", go.transform, null, crosshairColor);
                line.raycastTarget = false;
                RectTransform rect = line.rectTransform;
                rect.anchoredPosition = offsets[i];
                rect.sizeDelta = i < 2 ? new Vector2(4f, 16f) : new Vector2(16f, 4f);
                line.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);
            }
        }

        go.SetActive(false);
    }

    private void BuildModal(Transform root)
    {
        Image overlay = CreateImage("Menu", root, panelSprite, overlayColor);
        modalRoot = overlay.gameObject;
        Stretch(overlay.rectTransform);

        modalTitle = CreateTextPanel("Title", modalRoot.transform, 70, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -70f), TitleFrame, true);
        modalTitle.fontStyle = boldStyle;
        AddShadow(modalTitle);
        modalSubtitle = CreateTextPanel("Subtitle", modalRoot.transform, 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -212f), HudFrame, false);

        GameObject row = new GameObject("Cards", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(modalRoot.transform, false);
        cardRow = row.GetComponent<RectTransform>();
        Place(cardRow, new Vector2(0.5f, 0.46f), Vector2.zero, new Vector2(1700f, 500f));
        HorizontalLayoutGroup rowLayout = row.GetComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 36f;
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.childControlWidth = rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;

        // Pause / end menus: the buttons sit in a big card-style window with the bow on top.
        Image window = CreateFrame("Button Window", modalRoot.transform, PanelFrame);
        buttonWindow = window.gameObject;
        Place(window.rectTransform, new Vector2(0.5f, 0.45f), Vector2.zero);
        FitToContent(window, PanelFrame, true);
        Decorate(window.rectTransform, PanelFrame, true, 0.5f, 0.9f);

        GameObject column = new GameObject("Buttons", typeof(RectTransform), typeof(VerticalLayoutGroup));
        column.transform.SetParent(window.transform, false);
        buttonColumn = column.GetComponent<RectTransform>();

        GameObject footer = new GameObject("Footer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        footer.transform.SetParent(modalRoot.transform, false);
        footerRow = footer.GetComponent<RectTransform>();
        Place(footerRow, new Vector2(0.5f, 0.08f), Vector2.zero, new Vector2(1000f, 90f));
        HorizontalLayoutGroup footerLayout = footer.GetComponent<HorizontalLayoutGroup>();
        footerLayout.childAlignment = TextAnchor.MiddleCenter;
        footerLayout.spacing = 30f;
        footerLayout.childControlWidth = footerLayout.childControlHeight = true;
        footerLayout.childForceExpandWidth = footerLayout.childForceExpandHeight = false;
        VerticalLayoutGroup columnLayout = column.GetComponent<VerticalLayoutGroup>();
        columnLayout.spacing = 34f;
        columnLayout.padding = new RectOffset(0, 0, 14, 0);
        columnLayout.childAlignment = TextAnchor.MiddleCenter;
        columnLayout.childControlWidth = columnLayout.childControlHeight = true;
        columnLayout.childForceExpandWidth = columnLayout.childForceExpandHeight = false;

        modalRoot.SetActive(false);
    }

    // Card on the Christmas card frame: card type on the top plaque, text in the blue area.
    // Positions are fractions of the card, so it works at any size.
    private Button CreateCard(CardInfo info, int number, Action onClick)
    {
        Sprite frame = CardFrame;
        Button button = CreateButtonBase("Card " + number, cardRow, frame, frame != null ? Color.white : cardColor, new Vector2(330f, 490f), onClick);
        ((Image)button.targetGraphic).preserveAspect = true;
        if (!info.infoOnly)
        {
            button.gameObject.AddComponent<UIHoverScale>().hoverScale = 1.04f;
        }

        ColorBlock colors = button.colors;
        colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
        button.colors = colors;
        Transform card = button.transform;

        Text tag = CreateText("Tag", card, 19, TextAnchor.MiddleCenter);
        tag.fontStyle = boldStyle;
        tag.color = Color.black;
        tag.text = info.tag;
        tag.resizeTextForBestFit = true;
        tag.resizeTextMinSize = 12;
        tag.resizeTextMaxSize = Scaled(19);
        tag.verticalOverflow = VerticalWrapMode.Truncate; // best fit only shrinks text that would be cut off
        Anchor(tag.rectTransform, 0.22f, 0.735f, 0.8f, 0.8f);

        float titleTop = 0.7f;
        if (info.icon != null)
        {
            Image icon = CreateImage("Icon", card, info.icon, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Anchor(icon.rectTransform, 0.3f, 0.52f, 0.7f, 0.7f);
            titleTop = 0.52f;
        }

        Text title = CreateText("Title", card, 32, TextAnchor.MiddleCenter);
        title.fontStyle = boldStyle;
        title.color = darkTextColor;
        title.text = info.title;
        title.resizeTextForBestFit = true;
        title.resizeTextMinSize = 14;
        title.resizeTextMaxSize = Scaled(32);
        title.verticalOverflow = VerticalWrapMode.Truncate;
        Anchor(title.rectTransform, 0.1f, titleTop - 0.12f, 0.9f, titleTop);

        Text body = CreateText("Body", card, 23, TextAnchor.UpperCenter);
        body.color = darkTextColor;
        body.text = info.body;
        body.resizeTextForBestFit = true;
        body.resizeTextMinSize = 10;
        body.resizeTextMaxSize = Scaled(23);
        body.verticalOverflow = VerticalWrapMode.Truncate;
        Anchor(body.rectTransform, 0.1f, 0.15f, 0.9f, titleTop - 0.14f);

        if (info.infoOnly)
        {
            // Not a choice: full colour, no number key.
            colors.disabledColor = Color.white;
            button.colors = colors;
            return button;
        }

        Text key = CreateText("Key", card, 22, TextAnchor.MiddleCenter);
        key.color = new Color(darkTextColor.r, darkTextColor.g, darkTextColor.b, 0.6f);
        key.text = $"[{number}]";
        Anchor(key.rectTransform, 0.1f, 0.05f, 0.9f, 0.13f);

        return button;
    }

    private Sprite CardFrame
    {
        get
        {
            if (cardSprite == null)
            {
                cardSprite = Resources.Load<Sprite>("UI/UpgradeCard");
            }

            return cardSprite;
        }
    }

    // ---------- Penguin health bar ----------
    // Art in Resources/UI/Health: HealthFrame, HealthFill and three faces.
    // The face changes with health: above 60% happy, above 30% worried, below that hurt.
    [Header("Penguin health bar")]
    [Tooltip("Face shows 'worried' at or below this health fraction.")]
    [Range(0f, 1f)] public float worriedBelow = 0.6f;
    [Tooltip("Face shows 'hurt' at or below this health fraction.")]
    [Range(0f, 1f)] public float hurtBelow = 0.3f;

    private Sprite FaceFor(float fraction)
    {
        int i = fraction <= hurtBelow ? 2 : fraction <= worriedBelow ? 1 : 0;
        return faceSprites[i] != null ? faceSprites[i] : faceSprites[0];
    }

    private bool BuildPenguinHealthBar(Transform root)
    {
        Sprite frameArt = MakeSprite("UI/Health/HealthFrame", 0f);
        Sprite fillArt = MakeSprite("UI/Health/HealthFill", 0f);
        faceSprites = new[]
        {
            MakeSprite("UI/Health/FaceHappy", 0f),
            MakeSprite("UI/Health/FaceWorried", 0f),
            MakeSprite("UI/Health/FaceHurt", 0f),
        };
        if (frameArt == null || fillArt == null || faceSprites[0] == null)
        {
            return false;
        }

        const float faceSize = 112f;
        Vector2 barSize = new Vector2(480f, 60f);   // art is 192 x 24, keep that shape

        GameObject group = new GameObject("Player Health", typeof(RectTransform));
        group.transform.SetParent(root, false);
        RectTransform groupRect = group.GetComponent<RectTransform>();
        Place(groupRect, new Vector2(0f, 1f), new Vector2(26f, -24f), new Vector2(faceSize + barSize.x, faceSize));

        // Bar, to the right of the face (drawn first so the face overlaps its left end).
        Image frame = CreateImage("Bar Frame", group.transform, frameArt, Color.white);
        frame.raycastTarget = false;
        RectTransform frameRect = frame.rectTransform;
        frameRect.anchorMin = frameRect.anchorMax = new Vector2(0f, 0.5f);
        frameRect.pivot = new Vector2(0f, 0.5f);
        frameRect.sizeDelta = barSize;
        frameRect.anchoredPosition = new Vector2(faceSize - 12f, 0f);

        // Red fill inside the dark slot of the frame (positions measured on the 192 x 24 art).
        healthFillImage = CreateImage("Bar Fill", frame.transform, fillArt, Color.white);
        healthFillImage.raycastTarget = false;
        healthFillImage.type = Image.Type.Filled;
        healthFillImage.fillMethod = Image.FillMethod.Horizontal;
        healthFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        Anchor(healthFillImage.rectTransform, 16f / 192f, 8f / 24f, 175f / 192f, 18f / 24f);
        healthFill = healthFillImage.rectTransform;

        healthText = CreateText("Health Text", frame.transform, 22, TextAnchor.MiddleCenter);
        healthText.color = Color.white;
        Stretch(healthText.rectTransform);
        healthText.GetComponent<IceOutline>().color = new Color(0.05f, 0.08f, 0.25f, 1f);

        healthFace = CreateImage("Face", group.transform, faceSprites[0], Color.white);
        healthFace.raycastTarget = false;
        healthFace.preserveAspect = true;
        RectTransform faceRect = healthFace.rectTransform;
        faceRect.anchorMin = faceRect.anchorMax = new Vector2(0f, 0.5f);
        faceRect.pivot = new Vector2(0f, 0.5f);
        faceRect.sizeDelta = new Vector2(faceSize, faceSize);
        faceRect.anchoredPosition = Vector2.zero;
        return true;
    }

    // ---------- Card-style frames for buttons, boxes and bars ----------
    // The frame art is a 9-slice made from the upgrade card (border 44 px). A bigger number
    // here = a thinner border on screen.
    private const float FrameBorder = 44f;
    private const float InnerLine = 22f;      // how far in (art pixels) the inner line of the frame ends
    private const float PanelFrame = 1f;      // windows and the announcement
    private const float TitleFrame = 1.15f;   // menu titles
    private const float ButtonFrame = 1.3f;   // buttons
    private const float HudFrame = 1.7f;      // small HUD boxes
    private const float BarFrame = 2f;        // health and boss bars

    private Sprite cardFrameSlice;
    private Sprite cardBow;
    private Sprite cardGem;
    private GameObject buttonWindow;

    private Sprite CardFrameSlice => cardFrameSlice;

    private void LoadCardArt()
    {
        cardFrameSlice = buttonSprite != null ? buttonSprite : MakeSprite("UI/CardPanel", FrameBorder);
        cardBow = bowSprite != null ? bowSprite : MakeSprite("UI/CardBow", 0f);
        cardGem = gemSprite != null ? gemSprite : MakeSprite("UI/CardGem", 0f);
    }

    private static Sprite MakeSprite(string path, float border)
    {
        Texture2D texture = Resources.Load<Texture2D>(path);
        if (texture == null)
        {
            return null;
        }

        texture.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                             100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
    }

    private Image CreateFrame(string name, Transform parent, float thinness)
    {
        Image image = CreateImage(name, parent, cardFrameSlice, cardFrameSlice != null ? Color.white : buttonColor);
        image.pixelsPerUnitMultiplier = thinness;
        return image;
    }

    // The frame grows to fit what is inside it.
    private static void FitToContent(Image frame, float thinness, bool vertical)
    {
        int padX = Mathf.RoundToInt(InnerLine / thinness) + 22;
        int padY = Mathf.RoundToInt(InnerLine / thinness) + 6;
        HorizontalOrVerticalLayoutGroup layout = vertical
            ? frame.gameObject.AddComponent<VerticalLayoutGroup>()
            : (HorizontalOrVerticalLayoutGroup)frame.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(padX, padX, padY, padY);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = frame.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    // A text inside a card-style box that grows to fit it and hides while the text is empty.
    private Text CreateTextPanel(string name, Transform parent, int fontSize, TextAnchor alignment,
                                 Vector2 anchor, Vector2 offset, float thinness, bool bow)
    {
        Image frame = CreateFrame(name, parent, thinness);
        frame.raycastTarget = false;
        Place(frame.rectTransform, anchor, offset);
        FitToContent(frame, thinness, false);
        Text text = CreateText("Text", frame.transform, fontSize, alignment);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        AddShadow(text);
        Decorate(frame.rectTransform, thinness, bow, 0.5f, 0.6f);
        return text;
    }

    private static void SetPanelText(Text text, string value)
    {
        text.text = value;
        text.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(value));
    }

    private static bool HasActiveChild(Transform parent)
    {
        foreach (Transform child in parent)
        {
            if (child.gameObject.activeSelf) return true;
        }

        return false;
    }

    // The card's diamonds on both sides and (optionally) its bow on the top edge.
    private void Decorate(RectTransform target, float thinness, bool bow, float bowX, float bowScale)
    {
        if (cardGem != null)
        {
            for (int side = 0; side < 2; side++)
            {
                Image gem = CreateImage("Gem", target, cardGem, Color.white);
                gem.raycastTarget = false;
                gem.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                RectTransform rect = gem.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(side, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = cardGem.rect.size / thinness;
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = new Vector3(side == 0 ? 1f : -1f, 1f, 1f);
            }
        }

        if (bow && cardBow != null)
        {
            Image image = CreateImage("Bow", target, cardBow, Color.white);
            image.raycastTarget = false;
            image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(bowX, 1f);
            rect.pivot = new Vector2(0.5f, 0.72f);   // the frame's top line runs through the bow here
            rect.sizeDelta = cardBow.rect.size * bowScale;
            rect.anchoredPosition = Vector2.zero;
        }
    }

    private static void Anchor(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
    {
        rect.anchorMin = new Vector2(xMin, yMin);
        rect.anchorMax = new Vector2(xMax, yMax);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private Button AddButton(string label, Action onClick, Transform parent = null)
    {
        // Same frame, bow and diamonds as the upgrade cards.
        Button button = CreateButtonBase(label, parent != null ? parent : buttonColumn, CardFrameSlice, CardFrameSlice != null ? Color.white : buttonColor, new Vector2(560f, 90f), onClick);
        Image image = (Image)button.targetGraphic;
        image.pixelsPerUnitMultiplier = ButtonFrame;
        button.gameObject.AddComponent<UIHoverScale>();
        Text text = CreateText("Label", button.transform, 32, TextAnchor.MiddleCenter);
        text.color = darkTextColor;
        text.fontStyle = boldStyle;
        text.text = label;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 16;
        text.resizeTextMaxSize = Scaled(32);
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(34f, 8f);
        text.rectTransform.offsetMax = new Vector2(-34f, -8f);
        Decorate(image.rectTransform, ButtonFrame, true, 0.9f, 0.42f);
        return button;
    }

    private Button CreateButtonBase(string name, Transform parent, Sprite sprite, Color color, Vector2 size, Action onClick)
    {
        Image image = CreateImage(name, parent, sprite, color);
        LayoutElement layout = image.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = size.x;
        layout.preferredHeight = size.y;

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.8f, 0.8f, 0.85f);
        colors.colorMultiplier = 1.2f;
        button.colors = colors;
        button.onClick.AddListener(() => onClick());
        return button;
    }

    private RectTransform CreateBar(Transform parent, string name, Vector2 size, Sprite fillSprite, Color fillColor, out RectTransform fill)
    {
        // Card-style frame; the fill runs inside its inner line.
        Image background = barBackgroundSprite != null
            ? CreateImage(name, parent, barBackgroundSprite, barBackgroundColor)
            : CreateFrame(name, parent, BarFrame);
        background.rectTransform.sizeDelta = size;
        float inset = barBackgroundSprite != null ? 3f : Mathf.Min(InnerLine / BarFrame, size.y * 0.3f);

        Image fillImage = CreateImage("Fill", background.transform, fillSprite, fillColor);
        fill = fillImage.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(inset, inset);
        fill.offsetMax = new Vector2(-inset, -inset);
        Decorate(background.rectTransform, BarFrame, false, 0f, 0f);   // after the fill, so the diamonds sit on top
        fill.pivot = new Vector2(0f, 0.5f);
        return background.rectTransform;
    }

    private Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        if (sprite != null && sprite.border != Vector4.zero)
        {
            image.type = Image.Type.Sliced;
        }

        return image;
    }

    private FontStyle boldStyle = FontStyle.Bold;

    private int Scaled(int size) => Mathf.RoundToInt(size * Mathf.Max(0.5f, fontScale));

    private Text CreateText(string name, Transform parent, int fontSize, TextAnchor alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = Scaled(fontSize);
        text.alignment = alignment;
        text.color = textColor;
        text.supportRichText = true;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        // Icy look: bold black letters with a few light-blue cracks and a light-blue outline.
        text.fontStyle = boldStyle;
        if (textMaterial != null)
        {
            text.material = textMaterial;
        }

        IceOutline outline = go.AddComponent<IceOutline>();
        outline.thickness = fontSize >= 40 ? 3f : fontSize >= 28 ? 2.2f : 1.6f;
        outline.color = textGlowColor;
        return text;
    }

    // Every text already has its light-blue outline (CreateText); HUD text gets a slightly thicker one
    // so it reads over the snowy map.
    private void AddShadow(Text text)
    {
        IceOutline glow = text.GetComponent<IceOutline>();
        if (glow == null)
        {
            glow = text.gameObject.AddComponent<IceOutline>();
        }

        glow.thickness = Mathf.Max(2.2f, glow.thickness);
        glow.color = textGlowColor;
    }

    // Anchor at a point of the parent, with an offset and optional size.
    private static void Place(RectTransform rect, Vector2 anchor, Vector2 offset, Vector2? size = null)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = offset;
        if (size.HasValue)
        {
            rect.sizeDelta = size.Value;
        }
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
