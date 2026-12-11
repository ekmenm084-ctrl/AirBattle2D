using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gösterişli Taktik Askeri Kokpit Can Barları ve Sefer HUD'ı:
/// - Oyuncu 1 Can Barı: Sol Alt Köşe (Joystick'in üstünde, Cyan neon)
/// - Oyuncu 2 / AI Can Barı: Sol Üst Köşe (Solo ise Boss / Düşman ilerlemesi)
/// - Ekran Üstü Sefer İlerleme Rozeti: 🎯 DÜŞMAN: 1 / 20
/// - Boss & Düşman İlerleme Uyarı Banner'ları.
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("Can Çubukları (Sliders)")]
    public Slider plane1HealthBar;
    public Slider plane2HealthBar;

    [Header("İsim & Yüzde Etiketleri")]
    public Text plane1Label;
    public Text plane2Label;

    [Header("Uçak Referansları")]
    public PlaneHealth plane1Health;
    public PlaneHealth plane2Health;

    private float _targetP1Health = 1f;
    private float _targetP2Health = 1f;
    private Image _p1FillImage;
    private Image _p2FillImage;
    private GameObject _p1FillCapObj;
    private TextMeshProUGUI _p1TmpLabel;
    private TextMeshProUGUI _p1LivesTmpLabel;
    private TextMeshProUGUI _p2TmpLabel;

    private TextMeshProUGUI _waveBadgeTMP;
    private GameObject _waveBadgeObj;
    private GameObject _waveAlertObj;
    private TextMeshProUGUI _waveAlertTMP;
    private Coroutine _alertCoroutine;

    private void Awake()
    {
        MainMenuManager.OptimizeCanvasForTablet();
    }

    private void Start()
    {
        GameSettings.LoadSettings();
        GameSettings.OnCockpitThemeChanged += HandleCockpitThemeChanged;

        MainMenuManager.OptimizeCanvasForTablet();
        FindPlanesIfNull();

        SetupHealthBar(plane1HealthBar, isPlayer: true);
        SetupHealthBar(plane2HealthBar, isPlayer: false);

        SetupWaveBadge();
        SetupWaveAlertObject();
        SetupRedZoneOverlay();
        SetupModeIntroBanner();
        SetupMissileButton();
        SetupGoldHUD();
        SetupComboHUD();
        SetupAirspaceBanner();
        SetupUltiBar();
        SetupCombatManeuverButtons();
        TouchArrowControls.EnsureInstance()?.UpdateVisibility();

        ApplyCockpitThemeVisuals();
        UpdateHealthBars();
        RefreshLayoutForCurrentOrientation();

        MainMenuManager menu = FindObjectOfType<MainMenuManager>();
        bool isMenuOpen = (menu != null && menu.gameObject.activeInHierarchy);
        SetHUDVisibility(!isMenuOpen);
    }

    private void OnDestroy()
    {
        GameSettings.OnCockpitThemeChanged -= HandleCockpitThemeChanged;
    }

    private void HandleCockpitThemeChanged(GameSettings.CockpitTheme _)
    {
        ApplyCockpitThemeVisuals();
        UpdateHealthBars();
    }

    public void ApplyCockpitThemeVisuals()
    {
        if (_p1FillImage != null)
            _p1FillImage.color = GameSettings.GetCockpitHpBarColor();

        if (_ultiBarFillImg != null)
            _ultiBarFillImg.color = GameSettings.GetCockpitUltiBarColor();

        if (_waveBadgeObj != null)
        {
            Outline waveOut = _waveBadgeObj.GetComponent<Outline>();
            if (waveOut != null) waveOut.effectColor = GameSettings.GetCockpitAccentBorderColor(0.60f);
        }

        if (_modeIntroOutline != null)
            _modeIntroOutline.effectColor = GameSettings.GetCockpitAccentBorderColor(0.90f);

        if (_comboOutline != null)
            _comboOutline.effectColor = GameSettings.GetCockpitAccentBorderColor(0.70f);

        if (_airspaceBannerOutline != null)
            _airspaceBannerOutline.effectColor = GameSettings.GetCockpitAccentBorderColor(0.80f);
    }

    private bool _lastPortraitDuelLayout = false;

    public void RefreshLayoutForCurrentOrientation()
    {
        bool portraitDuel = MainMenuManager.IsPortraitDuelModeActive();
        _lastPortraitDuelLayout = portraitDuel;

        // 1. Can Barları Yerleşimi
        if (plane1HealthBar != null)
        {
            RectTransform rt1 = plane1HealthBar.GetComponent<RectTransform>();
            if (rt1 != null)
            {
                if (portraitDuel)
                {
                    // Dikey 2P: P1 alt kontrollerin hemen üstünde ortalı can barı
                    rt1.anchorMin = new Vector2(0.5f, 0f);
                    rt1.anchorMax = new Vector2(0.5f, 0f);
                    rt1.pivot = new Vector2(0.5f, 0f);
                    rt1.anchoredPosition = new Vector2(0f, 295f);
                    rt1.sizeDelta = new Vector2(360f, 22f);
                    rt1.localEulerAngles = Vector3.zero;
                }
                else
                {
                    rt1.anchorMin = new Vector2(0f, 1f);
                    rt1.anchorMax = new Vector2(0f, 1f);
                    rt1.pivot = new Vector2(0f, 1f);
                    rt1.anchoredPosition = new Vector2(50f, -44f);
                    rt1.sizeDelta = new Vector2(388f, 28f);
                    rt1.localEulerAngles = Vector3.zero;
                }
            }
        }

        if (plane2HealthBar != null)
        {
            RectTransform rt2 = plane2HealthBar.GetComponent<RectTransform>();
            if (rt2 != null)
            {
                if (portraitDuel)
                {
                    // Dikey 2P: P2 üst kontrollerin hemen altında 180° ters çevrilmiş simetrik can barı
                    rt2.anchorMin = new Vector2(0.5f, 1f);
                    rt2.anchorMax = new Vector2(0.5f, 1f);
                    rt2.pivot = new Vector2(0.5f, 1f);
                    rt2.anchoredPosition = new Vector2(0f, -295f);
                    rt2.sizeDelta = new Vector2(360f, 22f);
                    rt2.localEulerAngles = new Vector3(0f, 0f, 180f);
                }
                else
                {
                    rt2.anchorMin = new Vector2(0.5f, 1f);
                    rt2.anchorMax = new Vector2(0.5f, 1f);
                    rt2.pivot = new Vector2(0.5f, 1f);
                    rt2.anchoredPosition = new Vector2(0f, -32f);
                    rt2.sizeDelta = new Vector2(520f, 30f);
                    rt2.localEulerAngles = Vector3.zero;
                }
            }
        }

        // 2. Ulti Barı Yerleşimi
        if (_ultiBarObj != null)
        {
            RectTransform uBarRt = _ultiBarObj.GetComponent<RectTransform>();
            if (uBarRt != null)
            {
                if (portraitDuel)
                {
                    uBarRt.anchorMin = new Vector2(0.5f, 0f);
                    uBarRt.anchorMax = new Vector2(0.5f, 0f);
                    uBarRt.pivot = new Vector2(0.5f, 0f);
                    uBarRt.anchoredPosition = new Vector2(0f, 268f);
                    uBarRt.sizeDelta = new Vector2(360f, 16f);
                }
                else
                {
                    uBarRt.anchorMin = new Vector2(0f, 1f);
                    uBarRt.anchorMax = new Vector2(0f, 1f);
                    uBarRt.pivot = new Vector2(0f, 1f);
                    uBarRt.anchoredPosition = new Vector2(50f, -83f);
                    uBarRt.sizeDelta = new Vector2(388f, 20f);
                }
            }
        }

        // 3. P1 Kaçış ve Ulti Butonları (1080p dikey genişlikte çakışmasız kompakt yerleşim)
        if (_dodgeBtnObj != null)
        {
            RectTransform dRt = _dodgeBtnObj.GetComponent<RectTransform>();
            if (dRt != null)
            {
                dRt.anchoredPosition = portraitDuel ? new Vector2(-320f, 72f) : new Vector2(-395f, 82f);
                dRt.sizeDelta = portraitDuel ? new Vector2(134f, 92f) : new Vector2(154f, 106f);
            }
        }

        if (_ultiBtnObj != null)
        {
            RectTransform uRt = _ultiBtnObj.GetComponent<RectTransform>();
            if (uRt != null)
            {
                uRt.anchoredPosition = portraitDuel ? new Vector2(-132f, 286f) : new Vector2(-180f, 365f);
                uRt.sizeDelta = portraitDuel ? new Vector2(96f, 96f) : new Vector2(126f, 126f);
            }
        }

        // Diğer dokunmatik kontrolleri de yeni ekran yönüne senkronize et
        FireButton.EnsureP1FireButton()?.ApplyMilitaryFireStyling();
        if (_missileBtnObj != null)
            _missileBtnObj.GetComponent<MissileLauncherButton>()?.RefreshLayout();
        TouchArrowControls.Instance?.EnsureArrowUI();
        var joysticks = FindObjectsOfType<VirtualJoystick>(true);
        foreach (var j in joysticks)
        {
            if (j != null) j.ApplyProfessionalStyling();
        }
    }

    private bool _isHUDHiddenByCinematic = false;

    public void SetHUDVisibility(bool visible)
    {
        _isHUDHiddenByCinematic = !visible;
        if (_waveBadgeObj != null) _waveBadgeObj.SetActive(visible);
        if (plane1HealthBar != null) plane1HealthBar.gameObject.SetActive(visible);
        if (plane2HealthBar != null) plane2HealthBar.gameObject.SetActive(visible);
        if (_missileBtnObj != null) _missileBtnObj.SetActive(visible);
        if (_goldHUDObj != null) _goldHUDObj.SetActive(visible);
        if (_comboHUDObj != null) _comboHUDObj.SetActive(false);
        if (!visible && _airspaceBannerObj != null) _airspaceBannerObj.SetActive(false);
        if (_ultiBarObj != null) _ultiBarObj.SetActive(visible);
        if (_dodgeBtnObj != null) _dodgeBtnObj.SetActive(visible);
        if (_ultiBtnObj != null) _ultiBtnObj.SetActive(visible);
        if (!visible && _redZoneOverlayObj != null) _redZoneOverlayObj.SetActive(false);
        if (!visible && _modeIntroObj != null) _modeIntroObj.SetActive(false);
        if (!visible && _waveAlertObj != null) _waveAlertObj.SetActive(false);
        if (!visible && RadioChatterManager.Instance != null)
        {
            try { RadioChatterManager.Instance.SetHUDVisible(false); } catch { }
        }
        if (TouchArrowControls.Instance != null)
        {
            try { TouchArrowControls.Instance.UpdateVisibility(); } catch { }
        }
    }

    private void FindPlanesIfNull()
    {
        if (plane1Health == null || plane2Health == null)
        {
            var planes = FindObjectsOfType<PlaneHealth>();
            foreach (var p in planes)
            {
                var pc = p.GetComponent<PlaneController>();
                if (pc != null)
                {
                    if (pc.isPlayer1 && plane1Health == null) plane1Health = p;
                    else if (!pc.isPlayer1 && plane2Health == null) plane2Health = p;
                }
            }
        }
    }

    private void SetupHealthBar(Slider slider, bool isPlayer)
    {
        if (slider == null) return;

        RectTransform rt = slider.GetComponent<RectTransform>();
        if (rt != null)
        {
            if (isPlayer)
            {
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(50f, -44f);
                rt.sizeDelta = new Vector2(388f, 28f);
            }
            else
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -32f);
                rt.sizeDelta = new Vector2(520f, 30f);
            }
        }

        slider.interactable = false;
        slider.transition = Selectable.Transition.None;

        Transform handleArea = slider.transform.Find("Handle Slide Area");
        if (handleArea != null) handleArea.gameObject.SetActive(false);

        Transform bg = slider.transform.Find("Background");
        if (bg != null)
        {
            RectTransform bgRt = bg.GetComponent<RectTransform>();
            if (bgRt != null)
            {
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = Vector2.zero;
                bgRt.offsetMax = Vector2.zero;
            }

            Image bgImg = bg.GetComponent<Image>();
            if (bgImg != null)
            {
                if (isPlayer)
                {
                    Sprite hpTrackSpr = LoadHudBtnSprite("hud_hp_track_1to1.png", "hud_hp_track_1to1", ref _cachedHpTrackSprite);
                    if (hpTrackSpr != null)
                    {
                        bgImg.sprite = hpTrackSpr;
                        bgImg.type = Image.Type.Simple;
                        bgImg.color = Color.white;
                    }
                    else
                    {
                        bgImg.color = new Color(0.06f, 0.11f, 0.18f, 0.94f);
                    }
                }
                else
                {
                    bgImg.color = new Color(0.08f, 0.11f, 0.16f, 0.85f);
                }
            }
        }

        Transform fillArea = slider.transform.Find("Fill Area");
        if (fillArea != null)
        {
            RectTransform fillAreaRt = fillArea.GetComponent<RectTransform>();
            if (fillAreaRt != null)
            {
                fillAreaRt.anchorMin = Vector2.zero;
                fillAreaRt.anchorMax = Vector2.one;
                if (isPlayer)
                {
                    fillAreaRt.offsetMin = new Vector2(5f, 5f);
                    fillAreaRt.offsetMax = new Vector2(-5f, -5f);
                }
                else
                {
                    fillAreaRt.offsetMin = Vector2.zero;
                    fillAreaRt.offsetMax = Vector2.zero;
                }
            }

            Transform fill = fillArea.Find("Fill");
            if (fill != null)
            {
                RectTransform fillRt = fill.GetComponent<RectTransform>();
                if (fillRt != null)
                {
                    fillRt.offsetMin = Vector2.zero;
                    fillRt.offsetMax = Vector2.zero;
                }

                Image fillImg = fill.GetComponent<Image>();
                if (fillImg != null)
                {
                    if (isPlayer)
                    {
                        Sprite barFillSpr = LoadHudBtnSprite("hud_bar_fill_1to1.png", "hud_bar_fill_1to1", ref _cachedBarFillSprite);
                        if (barFillSpr != null)
                        {
                            fillImg.sprite = barFillSpr;
                            fillImg.type = Image.Type.Simple;
                        }
                        fillImg.color = GameSettings.GetCockpitHpBarColor();
                        _p1FillImage = fillImg;

                        // Sağ uçtaki 1:1 parlak beyaz dikey gösterge ucu (White Tip Cap)
                        _p1FillCapObj = EnsureUIGameObject(fill, "FillCap");
                        RectTransform capRt = EnsureComponent<RectTransform>(_p1FillCapObj);
                        capRt.anchorMin = new Vector2(1f, 0f);
                        capRt.anchorMax = new Vector2(1f, 1f);
                        capRt.pivot = new Vector2(1f, 0.5f);
                        capRt.anchoredPosition = Vector2.zero;
                        capRt.sizeDelta = new Vector2(5f, 0f);

                        Image capImg = EnsureComponent<Image>(_p1FillCapObj);
                        if (barFillSpr != null)
                        {
                            capImg.sprite = barFillSpr;
                            capImg.type = Image.Type.Simple;
                        }
                        capImg.color = new Color(0.92f, 0.98f, 1f, 1f);
                        capImg.raycastTarget = false;
                    }
                    else
                    {
                        fillImg.color = new Color(1f, 0.2f, 0.25f);
                        _p2FillImage = fillImg;
                    }
                }
            }
        }

        CreateHUDLabel(slider, isPlayer);
    }

    private void CreateHUDLabel(Slider slider, bool isPlayer)
    {
        GameObject labelObj = EnsureUIGameObject(slider.transform, "HUD_Label");
        RectTransform rt = EnsureComponent<RectTransform>(labelObj);

        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 5f);
        rt.sizeDelta = new Vector2(0f, 28f);

        TextMeshProUGUI tmp = EnsureComponent<TextMeshProUGUI>(labelObj);
        tmp.font = MainMenuManager.GetTacticalFont();
        tmp.fontSize = isPlayer ? 21.5f : 20f;
        tmp.fontStyle = FontStyles.Normal;
        tmp.alignment = TextAlignmentOptions.BottomLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;

        if (isPlayer)
        {
            tmp.color = Color.white;
            tmp.text = "<b><color=#FFFFFF>CAN %100</color></b> <color=#82AABF>(100 HP)</color>";
            _p1TmpLabel = tmp;

            // Sağ üstteki 1:1 ♦ ♦ ♦ [3 CAN] etiketi
            GameObject livesObj = EnsureUIGameObject(slider.transform, "HUD_LivesLabel");
            RectTransform lRt = EnsureComponent<RectTransform>(livesObj);
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(1f, 1f);
            lRt.pivot = new Vector2(0.5f, 0f);
            lRt.anchoredPosition = new Vector2(0f, 5f);
            lRt.sizeDelta = new Vector2(0f, 28f);

            TextMeshProUGUI lTmp = EnsureComponent<TextMeshProUGUI>(livesObj);
            lTmp.font = MainMenuManager.GetTacticalFont();
            lTmp.fontSize = 20.5f;
            lTmp.fontStyle = FontStyles.Normal;
            lTmp.alignment = TextAlignmentOptions.BottomRight;
            lTmp.textWrappingMode = TextWrappingModes.NoWrap;
            lTmp.color = new Color(0.94f, 0.41f, 0.41f, 1f); // #EF6868 mercan kırmızısı
            lTmp.text = "<color=#EF6868>♦ ♦ ♦ <b>[3 CAN]</b></color>";
            lTmp.raycastTarget = false;
            _p1LivesTmpLabel = lTmp;
        }
        else
        {
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(1f, 0.4f, 0.4f);
            tmp.text = "[DÜŞMAN] %100";
            _p2TmpLabel = tmp;
        }
    }

    private void SetupWaveBadge()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        GameObject badgeObj = EnsureUIGameObject(canvas.transform, "HUD_WaveBadge");
        _waveBadgeObj = badgeObj;

        RectTransform rt = EnsureComponent<RectTransform>(badgeObj);
        rt.anchorMin = new Vector2(0.5f, 1f); // Üst Orta
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -70f);
        rt.sizeDelta = new Vector2(380f, 32f);

        Image bg = EnsureComponent<Image>(badgeObj);
        bg.color = new Color(0.06f, 0.09f, 0.14f, 0.85f);

        Outline outline = EnsureComponent<Outline>(badgeObj);
        outline.effectColor = GameSettings.GetCockpitAccentBorderColor(0.6f);
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject textObj = EnsureUIGameObject(badgeObj.transform, "Text");
        RectTransform textRt = EnsureComponent<RectTransform>(textObj);
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        _waveBadgeTMP = EnsureComponent<TextMeshProUGUI>(textObj);

        _waveBadgeTMP.fontSize = 22f;
        _waveBadgeTMP.fontStyle = FontStyles.Bold;
        _waveBadgeTMP.alignment = TextAlignmentOptions.Center;
        _waveBadgeTMP.color = new Color(0.95f, 0.95f, 1f);
        
        string initialDiffTag = GameSettings.SelectedDifficulty switch
        {
            GameSettings.Difficulty.Kolay => "<size=80%><color=#2ECC71>[KOLAY]</color></size>",
            GameSettings.Difficulty.Zor   => "<size=80%><color=#E74C3C><b>[ZOR]</b></color></size>",
            _                             => "<size=80%><color=#F39C12>[NORMAL]</color></size>"
        };
        _waveBadgeTMP.text = $"HAREKAT: 1 / 20 {initialDiffTag}";
    }

    private void SetupWaveAlertObject()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        _waveAlertObj = EnsureUIGameObject(canvas.transform, "HUD_WaveAlert");

        RectTransform rt = EnsureComponent<RectTransform>(_waveAlertObj);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 130f);
        rt.sizeDelta = new Vector2(580f, 54f);

        _waveAlertTMP = EnsureComponent<TextMeshProUGUI>(_waveAlertObj);
        _waveAlertTMP.fontSize = 24f;
        _waveAlertTMP.fontStyle = FontStyles.Bold;
        _waveAlertTMP.alignment = TextAlignmentOptions.Center;
        _waveAlertTMP.raycastTarget = false;

        _waveAlertObj.SetActive(false);
    }

    private GameObject _redZoneOverlayObj;
    private Image _redZoneBgImage;
    private TextMeshProUGUI _redZoneAlertTMP;
    private Coroutine _redZoneCoroutine;

    private void SetupRedZoneOverlay()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        _redZoneOverlayObj = EnsureUIGameObject(canvas.transform, "HUD_RedZoneOverlay");

        RectTransform rt = EnsureComponent<RectTransform>(_redZoneOverlayObj);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        _redZoneBgImage = EnsureComponent<Image>(_redZoneOverlayObj);
        _redZoneBgImage.color = new Color(0.9f, 0.05f, 0.05f, 0f);
        _redZoneBgImage.raycastTarget = false;

        // Uyarı Başlık Metni
        GameObject bannerObj = EnsureUIGameObject(_redZoneOverlayObj.transform, "BannerText");
        RectTransform bannerRt = EnsureComponent<RectTransform>(bannerObj);
        bannerRt.anchorMin = new Vector2(0f, 0.5f);
        bannerRt.anchorMax = new Vector2(1f, 0.5f);
        bannerRt.pivot = new Vector2(0.5f, 0.5f);
        bannerRt.anchoredPosition = new Vector2(0f, 85f);
        bannerRt.sizeDelta = new Vector2(0f, 180f);

        _redZoneAlertTMP = EnsureComponent<TextMeshProUGUI>(bannerObj);
        _redZoneAlertTMP.fontSize = 38f;
        _redZoneAlertTMP.fontStyle = FontStyles.Bold;
        _redZoneAlertTMP.alignment = TextAlignmentOptions.Center;
        _redZoneAlertTMP.raycastTarget = false;

        var outline = EnsureComponent<Outline>(bannerObj);
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2f, -2f);

        _redZoneOverlayObj.SetActive(false);
    }

    private GameObject _modeIntroObj;
    private TextMeshProUGUI _modeIntroTitleTMP;
    private TextMeshProUGUI _modeIntroSubtitleTMP;
    private TextMeshProUGUI _modeIntroDescTMP;
    private CanvasGroup _modeIntroCanvasGroup;
    private Outline _modeIntroOutline;
    private Coroutine _modeIntroCoroutine;

    private static GameObject EnsureUIGameObject(Transform parent, string name)
    {
        Transform child = parent != null ? parent.Find(name) : null;
        if (child != null) return child.gameObject;
        GameObject go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        if (comp == null) comp = go.AddComponent<T>();
        return comp;
    }

    private void SetupModeIntroBanner()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        _modeIntroObj = EnsureUIGameObject(canvas.transform, "HUD_ModeIntroBanner");

        RectTransform rt = EnsureComponent<RectTransform>(_modeIntroObj);
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -80f);
        rt.sizeDelta = new Vector2(520f, 58f);

        Image bg = EnsureComponent<Image>(_modeIntroObj);
        bg.color = new Color(0.02f, 0.05f, 0.10f, 0.90f);
        bg.raycastTarget = false;

        _modeIntroOutline = EnsureComponent<Outline>(_modeIntroObj);
        _modeIntroOutline.effectColor = new Color(0f, 0.85f, 1f, 0.9f);
        _modeIntroOutline.effectDistance = new Vector2(2f, -2f);

        _modeIntroCanvasGroup = EnsureComponent<CanvasGroup>(_modeIntroObj);

        // 1. Başlık
        GameObject titleObj = EnsureUIGameObject(_modeIntroObj.transform, "TitleText");
        RectTransform titleRt = EnsureComponent<RectTransform>(titleObj);
        titleRt.anchorMin = new Vector2(0f, 0.45f);
        titleRt.anchorMax = new Vector2(1f, 0.98f);
        titleRt.offsetMin = Vector2.zero;
        titleRt.offsetMax = Vector2.zero;
        _modeIntroTitleTMP = EnsureComponent<TextMeshProUGUI>(titleObj);
        _modeIntroTitleTMP.fontSize = 24f;
        _modeIntroTitleTMP.fontStyle = FontStyles.Bold;
        _modeIntroTitleTMP.alignment = TextAlignmentOptions.Center;
        _modeIntroTitleTMP.raycastTarget = false;

        // 2. Alt Başlık
        GameObject subObj = EnsureUIGameObject(_modeIntroObj.transform, "SubtitleText");
        RectTransform subRt = EnsureComponent<RectTransform>(subObj);
        subRt.anchorMin = new Vector2(0f, 0.04f);
        subRt.anchorMax = new Vector2(1f, 0.48f);
        subRt.offsetMin = Vector2.zero;
        subRt.offsetMax = Vector2.zero;
        _modeIntroSubtitleTMP = EnsureComponent<TextMeshProUGUI>(subObj);
        _modeIntroSubtitleTMP.fontSize = 18f;
        _modeIntroSubtitleTMP.fontStyle = FontStyles.Bold;
        _modeIntroSubtitleTMP.alignment = TextAlignmentOptions.Center;
        _modeIntroSubtitleTMP.raycastTarget = false;

        // 3. Açıklama (Kompakt modda gizlenir)
        GameObject descObj = EnsureUIGameObject(_modeIntroObj.transform, "DescText");
        descObj.SetActive(false);

        _modeIntroObj.SetActive(false);
    }

    private GameObject _goldHUDObj;
    private TextMeshProUGUI _goldHUDTMP;
    private Outline _goldHUDOutline;
    private Coroutine _goldPulseCoroutine;

    private void SetupGoldHUD()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        _goldHUDObj = EnsureUIGameObject(canvas.transform, "HUD_GoldBadge");

        RectTransform rt = EnsureComponent<RectTransform>(_goldHUDObj);
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-108f, -18f);
        rt.sizeDelta = new Vector2(227f, 42f);

        Image bg = EnsureComponent<Image>(_goldHUDObj);
        bg.color = new Color(0.06f, 0.09f, 0.15f, 0.90f);

        _goldHUDOutline = EnsureComponent<Outline>(_goldHUDObj);
        _goldHUDOutline.effectColor = new Color(1f, 0.85f, 0.2f, 0.85f);
        _goldHUDOutline.effectDistance = new Vector2(2f, -2f);

        GameObject textObj = EnsureUIGameObject(_goldHUDObj.transform, "Text");
        RectTransform textRt = EnsureComponent<RectTransform>(textObj);
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        _goldHUDTMP = EnsureComponent<TextMeshProUGUI>(textObj);

        _goldHUDTMP.fontSize = 24f;
        _goldHUDTMP.fontStyle = FontStyles.Bold;
        _goldHUDTMP.alignment = TextAlignmentOptions.Center;
        _goldHUDTMP.color = new Color(1f, 0.88f, 0.25f);

        int currentGold = HangarManager.EnsureInstance().gold;
        _goldHUDTMP.text = $"ALTIN: {currentGold:N0} G";
    }

    public void UpdateGoldHUD(int totalGold, int addedAmount = 0)
    {
        if (_goldHUDObj == null || _goldHUDTMP == null)
            SetupGoldHUD();

        if (_goldHUDObj != null)
        {
            RectTransform rt = _goldHUDObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-108f, -18f);
                rt.sizeDelta = new Vector2(227f, 42f);
            }
        }

        if (_goldHUDTMP != null)
        {
            _goldHUDTMP.text = $"ALTIN: {totalGold:N0} G";

            if (addedAmount > 0)
            {
                if (_goldPulseCoroutine != null)
                    StopCoroutine(_goldPulseCoroutine);
                _goldPulseCoroutine = StartCoroutine(GoldPulseRoutine());
            }
        }
    }

    private IEnumerator GoldPulseRoutine()
    {
        if (_goldHUDTMP == null) yield break;

        _goldHUDTMP.color = Color.white;
        _goldHUDTMP.transform.localScale = Vector3.one * 1.15f;

        yield return new WaitForSecondsRealtime(0.18f);

        if (_goldHUDTMP != null)
        {
            _goldHUDTMP.color = new Color(1f, 0.88f, 0.25f);
            _goldHUDTMP.transform.localScale = Vector3.one;
        }
        _goldPulseCoroutine = null;
    }

    private GameObject _comboHUDObj;
    private TextMeshProUGUI _comboMainTMP;
    private TextMeshProUGUI _comboSubTMP;
    private Image _comboFillImg;
    private Outline _comboOutline;
    private Coroutine _comboPulseCoroutine;

    private void SetupComboHUD()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        _comboHUDObj = EnsureUIGameObject(canvas.transform, "HUD_ComboBadge");

        RectTransform rt = EnsureComponent<RectTransform>(_comboHUDObj);
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-50f, -76f);
        rt.sizeDelta = new Vector2(200f, 44f);

        Image bg = EnsureComponent<Image>(_comboHUDObj);
        bg.color = new Color(0.05f, 0.08f, 0.14f, 0.88f);

        _comboOutline = EnsureComponent<Outline>(_comboHUDObj);
        _comboOutline.effectColor = new Color(0.18f, 0.85f, 1f, 0.70f);
        _comboOutline.effectDistance = new Vector2(1.8f, -1.8f);

        GameObject mainObj = EnsureUIGameObject(_comboHUDObj.transform, "MainText");
        RectTransform mainRt = EnsureComponent<RectTransform>(mainObj);
        mainRt.anchorMin = new Vector2(0f, 0.48f);
        mainRt.anchorMax = new Vector2(1f, 0.96f);
        mainRt.offsetMin = new Vector2(8f, 0f);
        mainRt.offsetMax = new Vector2(-8f, -2f);

        _comboMainTMP = EnsureComponent<TextMeshProUGUI>(mainObj);
        _comboMainTMP.fontSize = 24f;
        _comboMainTMP.fontStyle = FontStyles.Bold;
        _comboMainTMP.alignment = TextAlignmentOptions.Center;
        _comboMainTMP.color = new Color(0.75f, 0.88f, 1f);
        _comboMainTMP.raycastTarget = false;
        _comboMainTMP.text = "COMBO x1.0";

        GameObject subObj = EnsureUIGameObject(_comboHUDObj.transform, "SubText");
        RectTransform subRt = EnsureComponent<RectTransform>(subObj);
        subRt.anchorMin = new Vector2(0f, 0.14f);
        subRt.anchorMax = new Vector2(1f, 0.48f);
        subRt.offsetMin = new Vector2(6f, 0f);
        subRt.offsetMax = new Vector2(-6f, 0f);

        _comboSubTMP = EnsureComponent<TextMeshProUGUI>(subObj);
        _comboSubTMP.fontSize = 17f;
        _comboSubTMP.fontStyle = FontStyles.Bold;
        _comboSubTMP.alignment = TextAlignmentOptions.Center;
        _comboSubTMP.color = new Color(0.85f, 0.92f, 0.98f);
        _comboSubTMP.raycastTarget = false;
        _comboSubTMP.text = "SIYIRMA: 0  |  <color=#00FFAA>HASARSIZ</color>";

        GameObject barBgObj = EnsureUIGameObject(_comboHUDObj.transform, "DecayBarBg");
        RectTransform barBgRt = EnsureComponent<RectTransform>(barBgObj);
        barBgRt.anchorMin = new Vector2(0f, 0f);
        barBgRt.anchorMax = new Vector2(1f, 0f);
        barBgRt.pivot = new Vector2(0.5f, 0f);
        barBgRt.anchoredPosition = new Vector2(0f, 2f);
        barBgRt.sizeDelta = new Vector2(-10f, 4f);

        Image barBgImg = EnsureComponent<Image>(barBgObj);
        barBgImg.color = new Color(0.12f, 0.16f, 0.24f, 0.9f);
        barBgImg.raycastTarget = false;

        GameObject barFillObj = EnsureUIGameObject(barBgObj.transform, "DecayBarFill");
        RectTransform barFillRt = EnsureComponent<RectTransform>(barFillObj);
        barFillRt.anchorMin = Vector2.zero;
        barFillRt.anchorMax = Vector2.one;
        barFillRt.offsetMin = Vector2.zero;
        barFillRt.offsetMax = Vector2.zero;

        _comboFillImg = EnsureComponent<Image>(barFillObj);
        _comboFillImg.type = Image.Type.Filled;
        _comboFillImg.fillMethod = Image.FillMethod.Horizontal;
        _comboFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        _comboFillImg.color = new Color(0.18f, 0.90f, 1f, 0.95f);
        _comboFillImg.fillAmount = 0f;
        _comboFillImg.raycastTarget = false;

        _comboHUDObj.SetActive(false);
    }

    public void PulseComboHUD()
    {
    }

    private void UpdateComboHUD()
    {
        if (_comboHUDObj != null && _comboHUDObj.activeSelf)
        {
            _comboHUDObj.SetActive(false);
        }
    }

    private GameObject _airspaceBannerObj;
    private TextMeshProUGUI _airspaceBannerTMP;
    private Outline _airspaceBannerOutline;

    private void SetupAirspaceBanner()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        _airspaceBannerObj = EnsureUIGameObject(canvas.transform, "HUD_AirspaceBanner");

        RectTransform rt = EnsureComponent<RectTransform>(_airspaceBannerObj);
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -100f);
        rt.sizeDelta = new Vector2(480f, 34f);

        Image bg = EnsureComponent<Image>(_airspaceBannerObj);
        bg.color = new Color(0.05f, 0.08f, 0.14f, 0.88f);
        bg.raycastTarget = false;

        _airspaceBannerOutline = EnsureComponent<Outline>(_airspaceBannerObj);
        _airspaceBannerOutline.effectColor = new Color(0.3f, 0.9f, 1f, 0.8f);
        _airspaceBannerOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject txtObj = EnsureUIGameObject(_airspaceBannerObj.transform, "Text");
        RectTransform txtRt = EnsureComponent<RectTransform>(txtObj);
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(8f, 0f);
        txtRt.offsetMax = new Vector2(-8f, 0f);

        _airspaceBannerTMP = EnsureComponent<TextMeshProUGUI>(txtObj);
        _airspaceBannerTMP.fontSize = 22f;
        _airspaceBannerTMP.fontStyle = FontStyles.Bold;
        _airspaceBannerTMP.alignment = TextAlignmentOptions.Center;
        _airspaceBannerTMP.raycastTarget = false;

        _airspaceBannerObj.SetActive(false);
    }

    private void UpdateAirspaceBanner()
    {
        if (_airspaceBannerObj != null && _airspaceBannerObj.activeSelf)
        {
            _airspaceBannerObj.SetActive(false);
        }
    }

    private GameObject _missileBtnObj;

    private void SetupMissileButton()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        Transform existing = canvas.transform.Find("MissileLauncherButton");
        if (existing != null)
        {
            _missileBtnObj = existing.gameObject;
        }
        else
        {
            _missileBtnObj = new GameObject("MissileLauncherButton", typeof(RectTransform));
            _missileBtnObj.transform.SetParent(canvas.transform, false);
            _missileBtnObj.AddComponent<MissileLauncherButton>();
        }
    }

    [Header("Ulti Barı ve Savaş Manevraları UI")]
    private GameObject _ultiBarObj;
    private Image _ultiBarFillImg;
    private TextMeshProUGUI _ultiBarTMP;
    private TextMeshProUGUI _ultiBarPctTMP;
    private Outline _ultiBarOutline;

    private GameObject _dodgeBtnObj;
    private Image _dodgeFillImg;
    private TextMeshProUGUI _dodgeBtnTMP;
    private Outline _dodgeBtnOutline;

    private GameObject _ultiBtnObj;
    private Image _ultiFillImg;
    private TextMeshProUGUI _ultiBtnTMP;
    private Outline _ultiBtnOutline;
    private Vector3 _ultiBtnBaseScale = Vector3.one;

    private void SetupUltiBar()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        _ultiBarObj = EnsureUIGameObject(canvas.transform, "HUD_UltiBar");

        RectTransform rt = EnsureComponent<RectTransform>(_ultiBarObj);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(50f, -83f);
        rt.sizeDelta = new Vector2(388f, 20f);

        Image bg = EnsureComponent<Image>(_ultiBarObj);
        Outline oldOutline = _ultiBarObj.GetComponent<Outline>();
        if (oldOutline != null) Destroy(oldOutline);
        _ultiBarOutline = null;

        Sprite ultiTrackSpr = LoadHudBtnSprite("hud_ulti_track_1to1.png", "hud_ulti_track_1to1", ref _cachedUltiTrackSprite);
        if (ultiTrackSpr != null)
        {
            bg.sprite = ultiTrackSpr;
            bg.type = Image.Type.Simple;
            bg.color = Color.white;
        }
        else
        {
            bg.color = new Color(0.06f, 0.11f, 0.18f, 0.94f);
        }

        GameObject fillObj = EnsureUIGameObject(_ultiBarObj.transform, "Fill");
        RectTransform fillRt = EnsureComponent<RectTransform>(fillObj);
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(4f, 4f);
        fillRt.offsetMax = new Vector2(-4f, -4f);

        _ultiBarFillImg = EnsureComponent<Image>(fillObj);
        Sprite barFillSpr = LoadHudBtnSprite("hud_bar_fill_1to1.png", "hud_bar_fill_1to1", ref _cachedBarFillSprite);
        if (barFillSpr != null)
        {
            _ultiBarFillImg.sprite = barFillSpr;
        }
        _ultiBarFillImg.type = Image.Type.Filled;
        _ultiBarFillImg.fillMethod = Image.FillMethod.Horizontal;
        _ultiBarFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        _ultiBarFillImg.color = GameSettings.GetCockpitUltiBarColor();
        _ultiBarFillImg.fillAmount = 0f;

        // Barın sağ altındaki 1:1 "ULTİ • SÜPER GÜÇ" başlığı
        GameObject txtObj = EnsureUIGameObject(_ultiBarObj.transform, "Text");
        RectTransform txtRt = EnsureComponent<RectTransform>(txtObj);
        txtRt.anchorMin = new Vector2(0.47f, 0f);
        txtRt.anchorMax = new Vector2(0.84f, 0f);
        txtRt.pivot = new Vector2(0f, 1f);
        txtRt.anchoredPosition = new Vector2(0f, -5f);
        txtRt.sizeDelta = new Vector2(0f, 22f);

        _ultiBarTMP = EnsureComponent<TextMeshProUGUI>(txtObj);
        _ultiBarTMP.font = MainMenuManager.GetTacticalFont();
        _ultiBarTMP.fontSize = 15.5f;
        _ultiBarTMP.fontStyle = FontStyles.Normal;
        _ultiBarTMP.alignment = TextAlignmentOptions.TopLeft;
        _ultiBarTMP.textWrappingMode = TextWrappingModes.NoWrap;
        _ultiBarTMP.color = new Color(0.90f, 0.95f, 0.98f, 1f);
        _ultiBarTMP.text = "ULTİ • SÜPER GÜÇ";
        _ultiBarTMP.raycastTarget = false;

        // Barın en sağ altındaki 1:1 "%44" yüzde değeri
        GameObject pctObj = EnsureUIGameObject(_ultiBarObj.transform, "ValueText");
        RectTransform pctRt = EnsureComponent<RectTransform>(pctObj);
        pctRt.anchorMin = new Vector2(0.76f, 0f);
        pctRt.anchorMax = new Vector2(1f, 0f);
        pctRt.pivot = new Vector2(1f, 1f);
        pctRt.anchoredPosition = new Vector2(0f, -5f);
        pctRt.sizeDelta = new Vector2(0f, 22f);

        _ultiBarPctTMP = EnsureComponent<TextMeshProUGUI>(pctObj);
        _ultiBarPctTMP.font = MainMenuManager.GetTacticalFont();
        _ultiBarPctTMP.fontSize = 16.5f;
        _ultiBarPctTMP.fontStyle = FontStyles.Normal;
        _ultiBarPctTMP.alignment = TextAlignmentOptions.TopRight;
        _ultiBarPctTMP.textWrappingMode = TextWrappingModes.NoWrap;
        _ultiBarPctTMP.color = Color.white;
        _ultiBarPctTMP.text = "%0";
        _ultiBarPctTMP.raycastTarget = false;
    }

    private static Sprite _cachedDodgeBtnSprite;
    private static Sprite _cachedUltiBaseSprite;
    private static Sprite _cachedUltiRingSprite;
    private static Sprite _cachedHpTrackSprite;
    private static Sprite _cachedUltiTrackSprite;
    private static Sprite _cachedBarFillSprite;

    private static Sprite LoadHudBtnSprite(string fileName, string resName, ref Sprite cache)
    {
        if (cache != null) return cache;

        string path = System.IO.Path.Combine(Application.dataPath, "Sprites/" + fileName);
        if (System.IO.File.Exists(path))
        {
            byte[] bytes = System.IO.File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(bytes))
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                cache = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                return cache;
            }
        }

        Sprite res = Resources.Load<Sprite>(resName);
        if (res != null)
        {
            cache = res;
            return res;
        }

        Texture2D resTex = Resources.Load<Texture2D>(resName);
        if (resTex != null)
        {
            cache = Sprite.Create(resTex, new Rect(0, 0, resTex.width, resTex.height), new Vector2(0.5f, 0.5f), 100f);
            return cache;
        }
        return null;
    }

    private void SetupCombatManeuverButtons()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        // 1. KAÇIŞ (DODGE ROLL) BUTONU (1:1 referans: FÜZE'nin hemen altında (-395, 82), boyut (154, 106))
        _dodgeBtnObj = EnsureUIGameObject(canvas.transform, "HUD_DodgeButton");

        RectTransform dRt = EnsureComponent<RectTransform>(_dodgeBtnObj);
        dRt.anchorMin = new Vector2(1f, 0f);
        dRt.anchorMax = new Vector2(1f, 0f);
        dRt.pivot = new Vector2(0.5f, 0.5f);
        dRt.anchoredPosition = new Vector2(-395f, 82f);
        dRt.sizeDelta = new Vector2(154f, 106f);

        Image dImg = EnsureComponent<Image>(_dodgeBtnObj);
        Outline oldDodgeOutline = _dodgeBtnObj.GetComponent<Outline>();
        if (oldDodgeOutline != null) Destroy(oldDodgeOutline);
        _dodgeBtnOutline = null;

        Sprite dodgeSpr = LoadHudBtnSprite("hud_btn_dodge_1to1.png", "hud_btn_dodge_1to1", ref _cachedDodgeBtnSprite);
        if (dodgeSpr != null)
        {
            dImg.sprite = dodgeSpr;
            dImg.type = Image.Type.Simple;
            dImg.preserveAspect = true;
            dImg.color = Color.white;
        }
        else
        {
            dImg.color = new Color(0.08f, 0.16f, 0.25f, 0.94f);
        }

        Button dBtn = EnsureComponent<Button>(_dodgeBtnObj);
        dBtn.targetGraphic = dImg;
        dBtn.onClick.RemoveAllListeners();
        dBtn.onClick.AddListener(() =>
        {
            PlayerCombatManeuvers.Instance?.TryDodge();
        });

        GameObject dFillObj = EnsureUIGameObject(_dodgeBtnObj.transform, "CooldownFill");
        RectTransform dFillRt = EnsureComponent<RectTransform>(dFillObj);
        dFillRt.anchorMin = new Vector2(0.31f, 0.03f);
        dFillRt.anchorMax = new Vector2(0.99f, 0.97f);
        dFillRt.offsetMin = Vector2.zero;
        dFillRt.offsetMax = Vector2.zero;

        _dodgeFillImg = EnsureComponent<Image>(dFillObj);
        _dodgeFillImg.color = new Color(0f, 0f, 0f, 0.68f);
        _dodgeFillImg.type = Image.Type.Filled;
        _dodgeFillImg.fillMethod = Image.FillMethod.Radial360;
        _dodgeFillImg.fillOrigin = (int)Image.Origin360.Top;
        _dodgeFillImg.fillClockwise = false;
        _dodgeFillImg.raycastTarget = false;
        _dodgeFillImg.fillAmount = 0f;

        GameObject dTxtObj = EnsureUIGameObject(_dodgeBtnObj.transform, "Text");
        RectTransform dTxtRt = EnsureComponent<RectTransform>(dTxtObj);
        dTxtRt.anchorMin = new Vector2(0.31f, 0f);
        dTxtRt.anchorMax = new Vector2(0.99f, 1f);
        dTxtRt.offsetMin = Vector2.zero;
        dTxtRt.offsetMax = Vector2.zero;

        _dodgeBtnTMP = EnsureComponent<TextMeshProUGUI>(dTxtObj);
        _dodgeBtnTMP.font = MainMenuManager.GetTacticalFont();
        _dodgeBtnTMP.text = "KAÇIŞ\n<size=60%><color=#60A5FA>[ SHIFT ]</color></size>";
        _dodgeBtnTMP.fontSize = 21f;
        _dodgeBtnTMP.fontStyle = FontStyles.Normal;
        _dodgeBtnTMP.alignment = TextAlignmentOptions.Center;
        _dodgeBtnTMP.color = Color.white;
        _dodgeBtnTMP.raycastTarget = false;

        // 2. ULTİ (SÜPER YETENEK) BUTONU (1:1 referans: ATEŞ butonunun tam üstünde (-180, 365), dairesel altın halkalı (126, 126))
        _ultiBtnObj = EnsureUIGameObject(canvas.transform, "HUD_UltiButton");

        RectTransform uRt = EnsureComponent<RectTransform>(_ultiBtnObj);
        uRt.anchorMin = new Vector2(1f, 0f);
        uRt.anchorMax = new Vector2(1f, 0f);
        uRt.pivot = new Vector2(0.5f, 0.5f);
        uRt.anchoredPosition = new Vector2(-180f, 365f);
        uRt.sizeDelta = new Vector2(126f, 126f);
        _ultiBtnBaseScale = Vector3.one;

        Image uImg = EnsureComponent<Image>(_ultiBtnObj);
        Outline oldUltiOutline = _ultiBtnObj.GetComponent<Outline>();
        if (oldUltiOutline != null) Destroy(oldUltiOutline);
        _ultiBtnOutline = null;

        Sprite ultiBaseSpr = LoadHudBtnSprite("hud_btn_ulti_base.png", "hud_btn_ulti_base", ref _cachedUltiBaseSprite);
        if (ultiBaseSpr != null)
        {
            uImg.sprite = ultiBaseSpr;
            uImg.type = Image.Type.Simple;
            uImg.preserveAspect = true;
            uImg.color = Color.white;
        }
        else
        {
            uImg.color = new Color(0.18f, 0.12f, 0.04f, 0.94f);
        }

        Button uBtn = EnsureComponent<Button>(_ultiBtnObj);
        uBtn.targetGraphic = uImg;
        uBtn.onClick.RemoveAllListeners();
        uBtn.onClick.AddListener(() =>
        {
            PlayerCombatManeuvers.Instance?.TryActivateUltimate();
        });

        GameObject uFillObj = EnsureUIGameObject(_ultiBtnObj.transform, "ChargeFill");
        RectTransform uFillRt = EnsureComponent<RectTransform>(uFillObj);
        uFillRt.anchorMin = Vector2.zero;
        uFillRt.anchorMax = Vector2.one;
        uFillRt.offsetMin = Vector2.zero;
        uFillRt.offsetMax = Vector2.zero;

        _ultiFillImg = EnsureComponent<Image>(uFillObj);
        Sprite ultiRingSpr = LoadHudBtnSprite("hud_btn_ulti_ring.png", "hud_btn_ulti_ring", ref _cachedUltiRingSprite);
        if (ultiRingSpr != null)
        {
            _ultiFillImg.sprite = ultiRingSpr;
            _ultiFillImg.color = Color.white;
        }
        else
        {
            _ultiFillImg.color = new Color(0.96f, 0.72f, 0.30f, 0.95f);
        }
        _ultiFillImg.type = Image.Type.Filled;
        _ultiFillImg.fillMethod = Image.FillMethod.Radial360;
        _ultiFillImg.fillOrigin = (int)Image.Origin360.Top;
        _ultiFillImg.fillClockwise = true;
        _ultiFillImg.raycastTarget = false;
        _ultiFillImg.fillAmount = 0f;

        GameObject uTxtObj = EnsureUIGameObject(_ultiBtnObj.transform, "Text");
        RectTransform uTxtRt = EnsureComponent<RectTransform>(uTxtObj);
        uTxtRt.anchorMin = Vector2.zero;
        uTxtRt.anchorMax = Vector2.one;
        uTxtRt.offsetMin = new Vector2(6f, 6f);
        uTxtRt.offsetMax = new Vector2(-6f, -6f);

        _ultiBtnTMP = EnsureComponent<TextMeshProUGUI>(uTxtObj);
        _ultiBtnTMP.font = MainMenuManager.GetTacticalFont();
        _ultiBtnTMP.text = "<size=72%><color=#E2E8F0>ULTİ</color></size>\n<size=110%><color=#F6B94D><b>%0</b></color></size>\n<size=56%><color=#94A3B8>[ E ]</color></size>";
        _ultiBtnTMP.fontSize = 20f;
        _ultiBtnTMP.fontStyle = FontStyles.Normal;
        _ultiBtnTMP.alignment = TextAlignmentOptions.Center;
        _ultiBtnTMP.color = Color.white;
        _ultiBtnTMP.raycastTarget = false;
    }

    private void UpdateUltiAndManeuverVisuals()
    {
        var pcm = PlayerCombatManeuvers.Instance;
        if (pcm == null) return;

        // 1. ULTİ BARI (1:1 referans: buz mavisi dolgu barı + sağ altında "ULTİ • SÜPER GÜÇ" ve "%44")
        if (_ultiBarFillImg != null && _ultiBarTMP != null)
        {
            if (pcm.isOverdriveActive)
            {
                float fill = Mathf.Clamp01(pcm.overdriveRemaining / pcm.overdriveDuration);
                _ultiBarFillImg.fillAmount = fill;
                _ultiBarFillImg.color = new Color(1f, 0.65f, 0.15f, 1f);
                _ultiBarTMP.text = "ULTİ • AŞIRI YÜK";
                if (_ultiBarPctTMP != null)
                {
                    int key = 100000 + Mathf.RoundToInt(pcm.overdriveRemaining * 10f);
                    if (key != _lastUltiPctKey)
                    {
                        _lastUltiPctKey = key;
                        _ultiBarPctTMP.text = $"{pcm.overdriveRemaining:F1}s";
                    }
                    _ultiBarPctTMP.color = new Color(1f, 0.85f, 0.35f, 1f);
                }
            }
            else
            {
                float fill = Mathf.Clamp01(pcm.currentUlti / pcm.maxUlti);
                _ultiBarFillImg.fillAmount = fill;
                _ultiBarTMP.text = "ULTİ • SÜPER GÜÇ";

                if (pcm.IsUltiReady)
                {
                    float pulse = Mathf.PingPong(Time.time * 4f, 1f);
                    _ultiBarFillImg.color = Color.Lerp(GameSettings.GetCockpitUltiBarColor(), new Color(1f, 0.88f, 0.35f, 1f), pulse);
                    if (_ultiBarPctTMP != null)
                    {
                        _lastUltiPctKey = int.MinValue;
                        _ultiBarPctTMP.text = "%100";
                        _ultiBarPctTMP.color = new Color(1f, 0.88f, 0.35f, 1f);
                    }
                }
                else
                {
                    _ultiBarFillImg.color = GameSettings.GetCockpitUltiBarColor();
                    if (_ultiBarPctTMP != null)
                    {
                        int key = (int)pcm.currentUlti;
                        if (key != _lastUltiPctKey)
                        {
                            _lastUltiPctKey = key;
                            _ultiBarPctTMP.text = $"%{key}";
                        }
                        _ultiBarPctTMP.color = Color.white;
                    }
                }
            }
        }

        // 2. KAÇIŞ BUTONU
        if (_dodgeFillImg != null && _dodgeBtnTMP != null)
        {
            float rem = pcm.DodgeCooldownRemaining;
            if (rem > 0.05f)
            {
                _dodgeFillImg.fillAmount = (rem / pcm.dodgeCooldown);
                int dKey = Mathf.RoundToInt(rem * 10f) + 1;
                if (dKey != _lastDodgeKey)
                {
                    _lastDodgeKey = dKey;
                    _dodgeBtnTMP.text = $"{rem:F1}s";
                }
                _dodgeBtnTMP.color = new Color(0.75f, 0.82f, 0.90f);
            }
            else
            {
                _dodgeFillImg.fillAmount = 0f;
                _lastDodgeKey = 0;
                _dodgeBtnTMP.text = "KAÇIŞ\n<size=60%><color=#60A5FA>[ SHIFT ]</color></size>";
                _dodgeBtnTMP.color = Color.white;
            }
        }

        // 3. ULTİ BUTONU (Altın halkalı dairesel gösterge: %0..%100 saat yönünde dolar)
        if (_ultiFillImg != null && _ultiBtnTMP != null && _ultiBtnObj != null)
        {
            if (pcm.isOverdriveActive)
            {
                _ultiFillImg.fillAmount = Mathf.Clamp01(pcm.overdriveRemaining / pcm.overdriveDuration);
                int uKey = 100000 + Mathf.RoundToInt(pcm.overdriveRemaining * 10f);
                if (uKey != _lastUltiBtnKey)
                {
                    _lastUltiBtnKey = uKey;
                    _ultiBtnTMP.text = $"<size=68%><color=#F6B94D>AKTİF</color></size>\n<size=105%><color=#FFFFFF><b>{pcm.overdriveRemaining:F1}s</b></color></size>\n<size=56%><color=#94A3B8>[ E ]</color></size>";
                }
                _ultiBtnTMP.color = Color.white;
                _ultiBtnObj.transform.localScale = _ultiBtnBaseScale;
            }
            else if (pcm.IsUltiReady)
            {
                _ultiFillImg.fillAmount = 1f;
                _lastUltiBtnKey = int.MinValue;
                _ultiBtnTMP.text = "<size=72%><color=#FFFFFF>ULTİ</color></size>\n<size=95%><color=#F6B94D><b>HAZIR!</b></color></size>\n<size=56%><color=#FDE047>[ E ]</color></size>";
                _ultiBtnTMP.color = Color.white;

                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.06f;
                _ultiBtnObj.transform.localScale = _ultiBtnBaseScale * pulse;
            }
            else
            {
                float chargeRatio = Mathf.Clamp01(pcm.currentUlti / pcm.maxUlti);
                _ultiFillImg.fillAmount = chargeRatio;
                int cKey = (int)pcm.currentUlti;
                if (cKey != _lastUltiBtnKey)
                {
                    _lastUltiBtnKey = cKey;
                    _ultiBtnTMP.text = $"<size=72%><color=#E2E8F0>ULTİ</color></size>\n<size=110%><color=#F6B94D><b>%{cKey}</b></color></size>\n<size=56%><color=#94A3B8>[ E ]</color></size>";
                }
                _ultiBtnTMP.color = Color.white;
                _ultiBtnObj.transform.localScale = _ultiBtnBaseScale;
            }
        }
    }

    public void ShowWaveAlert(string message, Color color, float duration = 2.0f)
    {
        // Savaş esnasında ekranda dikkat dağıtan veya görüşü kapatan banner ve uyarı metinleri gösterilmez.
        // Sadece Kombo rozeti ve sahaya düşen eşyalar (loot) görünür.
        if (_waveAlertObj != null && _waveAlertObj.activeSelf)
        {
            _waveAlertObj.SetActive(false);
        }
        if (_modeIntroObj != null && _modeIntroObj.activeSelf)
        {
            _modeIntroObj.SetActive(false);
        }
    }

    private IEnumerator WaveAlertRoutine(string message, Color color, float duration)
    {
        if (_waveAlertObj != null) _waveAlertObj.SetActive(false);
        _alertCoroutine = null;
        yield break;
    }

    /// <summary>
    /// Boss Rush modunda veya Final Boss yaklaşırken sesli uyarı ve hafif sarsıntı verir.
    /// Ekranda görüşü kapatan kırmızı yazı açılmaz.
    /// </summary>
    public void TriggerRedZoneWarning(float duration = 2.8f, System.Action onComplete = null)
    {
        AudioManager.Instance?.PlayWarningAlarm();
        CameraShake.Shake(0.20f, 0.40f);
        if (_redZoneOverlayObj != null && _redZoneOverlayObj.activeSelf)
            _redZoneOverlayObj.SetActive(false);
        onComplete?.Invoke();
    }

    private IEnumerator RedZoneRoutine(float duration, System.Action onComplete)
    {
        if (_redZoneOverlayObj != null) _redZoneOverlayObj.SetActive(false);
        _redZoneCoroutine = null;
        onComplete?.Invoke();
        yield break;
    }

    /// <summary>
    /// Savaşa başlarken ekranın ortasını kapatan büyük mod tanıtım kartı açılmaz; görüş daima açık ve berraktır.
    /// </summary>
    public void ShowModeIntroBanner(string title, string subtitle, string description, Color themeColor, float duration = 1.6f)
    {
        if (_modeIntroObj != null && _modeIntroObj.activeSelf)
        {
            _modeIntroObj.SetActive(false);
        }
    }

    private IEnumerator ModeIntroBannerRoutine(string title, string subtitle, string description, Color themeColor, float duration)
    {
        if (_modeIntroObj != null) _modeIntroObj.SetActive(false);
        _modeIntroCoroutine = null;
        yield break;
    }



    private int _lastHudScreenW = -1;
    private int _lastHudScreenH = -1;

    private int _lastWaveBadgeKey = int.MinValue;
    private int _lastUltiPctKey = int.MinValue;
    private int _lastDodgeKey = int.MinValue;
    private int _lastUltiBtnKey = int.MinValue;

    private void Update()
    {
        MainMenuManager menu = MainMenuManager.GetCached();
        bool isMenuOpen = (menu != null && menu.IsAnyMenuPanelOpen());
        bool isCinematicActive = (StoryCampaignManager.Instance != null && StoryCampaignManager.Instance.IsCinematicActive);
        bool isPausedOrModal = AudioSettingsUI.IsGamePaused || (GameOverUI.Instance != null && GameOverUI.Instance.IsShowing);
        bool shouldHideAll = isMenuOpen || isCinematicActive || isPausedOrModal;

        if (shouldHideAll)
        {
            if (plane1HealthBar != null && plane1HealthBar.gameObject.activeSelf) plane1HealthBar.gameObject.SetActive(false);
            if (plane2HealthBar != null && plane2HealthBar.gameObject.activeSelf) plane2HealthBar.gameObject.SetActive(false);
            if (_ultiBarObj != null && _ultiBarObj.activeSelf) _ultiBarObj.SetActive(false);
            if (_dodgeBtnObj != null && _dodgeBtnObj.activeSelf) _dodgeBtnObj.SetActive(false);
            if (_ultiBtnObj != null && _ultiBtnObj.activeSelf) _ultiBtnObj.SetActive(false);
            if (_missileBtnObj != null && _missileBtnObj.activeSelf) _missileBtnObj.SetActive(false);
            if (_comboHUDObj != null && _comboHUDObj.activeSelf) _comboHUDObj.SetActive(false);
            if (_goldHUDObj != null && _goldHUDObj.activeSelf) _goldHUDObj.SetActive(false);
            if (_waveBadgeObj != null && _waveBadgeObj.activeSelf) _waveBadgeObj.SetActive(false);
            if (_airspaceBannerObj != null && _airspaceBannerObj.activeSelf) _airspaceBannerObj.SetActive(false);
            if (_waveAlertObj != null && _waveAlertObj.activeSelf) _waveAlertObj.SetActive(false);
            return;
        }

        if (_missileBtnObj != null && !_missileBtnObj.activeSelf)
        {
            _missileBtnObj.SetActive(true);
        }

        if (_waveBadgeObj != null)
        {
            bool isTwoPlayer = (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.TwoPlayer);
            bool shouldShow = !isTwoPlayer;
            if (_waveBadgeObj.activeSelf != shouldShow)
            {
                _waveBadgeObj.SetActive(shouldShow);
            }
        }

        if (plane1HealthBar != null && !plane1HealthBar.gameObject.activeSelf)
        {
            plane1HealthBar.gameObject.SetActive(true);
        }

        if (plane2HealthBar != null && !plane2HealthBar.gameObject.activeSelf)
        {
            plane2HealthBar.gameObject.SetActive(true);
        }

        if (_ultiBarObj != null && !_ultiBarObj.activeSelf)
        {
            _ultiBarObj.SetActive(true);
        }

        if (_dodgeBtnObj != null && !_dodgeBtnObj.activeSelf)
        {
            _dodgeBtnObj.SetActive(true);
        }

        if (_ultiBtnObj != null && !_ultiBtnObj.activeSelf)
        {
            _ultiBtnObj.SetActive(true);
        }

        if (_comboHUDObj != null && _comboHUDObj.activeSelf)
        {
            _comboHUDObj.SetActive(false);
        }

        bool isTwoPlayerMode = (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.TwoPlayer);
        bool portraitDuelNow = MainMenuManager.IsPortraitDuelModeActive();
        if (portraitDuelNow != _lastPortraitDuelLayout || Screen.width != _lastHudScreenW || Screen.height != _lastHudScreenH)
        {
            _lastHudScreenW = Screen.width;
            _lastHudScreenH = Screen.height;
            MainMenuManager.ApplyScreenOrientationAndCanvas(portraitDuelNow);
            RefreshLayoutForCurrentOrientation();
        }

        if (_goldHUDObj != null)
        {
            bool showGold = !isTwoPlayerMode;
            if (_goldHUDObj.activeSelf != showGold)
                _goldHUDObj.SetActive(showGold);
        }

        if (_waveAlertObj != null && _waveAlertObj.activeSelf) _waveAlertObj.SetActive(false);
        if (_modeIntroObj != null && _modeIntroObj.activeSelf) _modeIntroObj.SetActive(false);

        UpdateUltiAndManeuverVisuals();
        UpdateComboHUD();
        UpdateAirspaceBanner();
        if (plane1HealthBar != null)
        {
            plane1HealthBar.value = Mathf.MoveTowards(plane1HealthBar.value, _targetP1Health, Time.deltaTime * 2.5f);

            if (_p1FillCapObj != null)
            {
                bool showCap = plane1HealthBar.value > 0.01f;
                if (_p1FillCapObj.activeSelf != showCap) _p1FillCapObj.SetActive(showCap);
            }

            if (_p1FillImage != null)
            {
                Color baseHpCol = GameSettings.GetCockpitHpBarColor();
                if (_targetP1Health < 0.3f)
                {
                    float pulse = Mathf.PingPong(Time.time * 4f, 1f);
                    _p1FillImage.color = Color.Lerp(new Color(0.95f, 0.25f, 0.25f, 1f), baseHpCol, pulse);
                }
                else
                {
                    _p1FillImage.color = baseHpCol;
                }
            }
        }

        if (plane2HealthBar != null)
        {
            plane2HealthBar.value = Mathf.MoveTowards(plane2HealthBar.value, _targetP2Health, Time.deltaTime * 2.5f);
        }

        if (GameManager.Instance != null && _waveBadgeTMP != null)
        {
            if (GameManager.Instance.CurrentMode == GameManager.GameMode.BulletHell)
            {
                float t = GameManager.Instance.bulletHellTime;
                int m = (int)(t / 60f);
                int s = (int)(t % 60f);
                int ms = (int)((t * 10f) % 10f);
                // Performans: metin yalnızca gösterilen değer değiştiğinde yeniden oluşturulur (her karede TMP mesh + GC yerine 10 Hz)
                int badgeKey = 1000000000 + (int)(t * 10f) * 10 + Mathf.Clamp(GameManager.Instance.bulletHellTier, 0, 9);
                if (badgeKey == _lastWaveBadgeKey) return;
                _lastWaveBadgeKey = badgeKey;
                _waveBadgeTMP.text = $"YOĞUN ATEŞ HATTI: <color=#FF4081><b>{m:00}:{s:00}.{ms}</b></color> (KADEME {GameManager.Instance.bulletHellTier})";
            }
            else if (GameManager.Instance.CurrentMode == GameManager.GameMode.TimeAttack)
            {
                float rem = GameManager.Instance.timeAttackRemaining;
                int kills = GameManager.Instance.timeAttackKills;
                int badgeKey = -(Mathf.RoundToInt(rem * 10f) * 1000 + Mathf.Clamp(kills, 0, 999)) - 1;
                if (badgeKey == _lastWaveBadgeKey) return;
                _lastWaveBadgeKey = badgeKey;
                string timerColor = (rem <= 10f) ? "#FF1744" : (rem <= 20f ? "#FFA000" : "#00E5FF");
                _waveBadgeTMP.text = $"YILDIRIM ÖNLEME: <color={timerColor}><b>{rem:0.0}s</b></color> • İMHA: <b>{kills}</b>";
            }
        }
    }

    public void UpdateHealthBars()
    {
        FindPlanesIfNull();

        // 1. OYUNCU 1 CAN BARI
        if (plane1Health != null)
        {
            _targetP1Health = plane1Health.HealthPercent;
            int hpInt = Mathf.CeilToInt(plane1Health.HealthPercent * 100f);
            int rawHp = Mathf.CeilToInt(plane1Health.currentHealth);

            bool isTwoPlayer = (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.TwoPlayer);

            if (_p1TmpLabel != null)
            {
                if (isTwoPlayer)
                {
                    float p1DuelShield = plane1Health.currentEnemyShield + (PlayerUpgradeManager.Instance != null ? PlayerUpgradeManager.Instance.currentShield : 0f);
                    string p1ShieldTxt = p1DuelShield > 0f ? $" <color=#00E5FF>[+{Mathf.CeilToInt(p1DuelShield)}]</color>" : "";
                    _p1TmpLabel.text = $"<b><color=#FFFFFF>OYUNCU 1 %{hpInt}</color></b> <color=#82AABF>({rawHp} HP)</color>{p1ShieldTxt}";
                    if (_p1LivesTmpLabel != null) _p1LivesTmpLabel.text = "";
                }
                else
                {
                    int lives = GameManager.Instance != null ? GameManager.Instance.player1Lives : 3;
                    string hearts = GetHeartsDisplay(lives);
                    string livesDisplay = (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.Hardcore)
                        ? "<color=#EF6868>♦ <b>[TEK CAN!]</b></color>"
                        : hearts;
                    string shieldTxt = (PlayerUpgradeManager.Instance != null && PlayerUpgradeManager.Instance.currentShield > 0f)
                        ? $" <size=82%><color=#00E5FF>[+{Mathf.CeilToInt(PlayerUpgradeManager.Instance.currentShield)}]</color></size>"
                        : "";
                    _p1TmpLabel.text = $"<b><color=#FFFFFF>CAN %{hpInt}</color></b> <color=#82AABF>({rawHp} HP)</color>{shieldTxt}";
                    if (_p1LivesTmpLabel != null)
                    {
                        _p1LivesTmpLabel.text = livesDisplay;
                    }
                }
            }
        }

        // 2. DÜŞMAN / OYUNCU 2 CAN BARI & DALGA BİLGİSİ
        if (plane2Health != null)
        {
            _targetP2Health = plane2Health.HealthPercent;
            int hpInt = Mathf.CeilToInt(plane2Health.HealthPercent * 100f);
            int rawHp = Mathf.CeilToInt(plane2Health.currentHealth);

            bool isTwoPlayer = (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.TwoPlayer);

            if (isTwoPlayer)
            {
                if (_p2TmpLabel != null)
                {
                    string p2ShieldTxt = plane2Health.HasEnemyShield
                        ? $" <color=#00E5FF>[+{Mathf.CeilToInt(plane2Health.currentEnemyShield)}]</color>"
                        : "";
                    _p2TmpLabel.text = $"OYUNCU 2: %{hpInt} ({rawHp} HP){p2ShieldTxt}";
                    _p2TmpLabel.color = new Color(1f, 0.6f, 0.2f);
                }
                if (_waveBadgeTMP != null)
                {
                    _waveBadgeTMP.text = "İKİLİ TAKTİK DÜELLO";
                }
            }
            else
            {
                // Solo / Sonsuz / Boss Rush İlerleme Modu
                int wave = GameManager.Instance != null ? GameManager.Instance.currentPlaneIndex : 1;
                int totalPlanes = GameManager.Instance != null ? GameManager.Instance.GetTotalPlanesForMode() : 20;
                bool isBoss = GameManager.Instance != null && GameManager.Instance.IsBossPlane(wave);
                string title = GameManager.GetPlaneTitle(wave);

                string enemyShieldTxt = plane2Health.HasEnemyShield
                    ? $" <color=#00E5FF>[KALKAN: {Mathf.CeilToInt(plane2Health.currentEnemyShield)}]</color>"
                    : "";
                BossPatternController bpc = plane2Health != null ? plane2Health.GetComponent<BossPatternController>() : null;
                string phasePrefix = "";
                if (bpc != null && isBoss)
                {
                    if (bpc.IsPhase3)
                        phasePrefix = "<color=#FF0055><b>[FAZ 3: APEX] </b></color>";
                    else if (bpc.IsPhase2)
                        phasePrefix = "<color=#FF7700><b>[FAZ 2: AŞIRI YÜK] </b></color>";
                }

                string archTag = isBoss
                    ? (bpc != null ? BossPatternController.GetArchetypeLabel(bpc.CurrentArchetype) : BossPatternController.GetArchetypeLabel(BossPatternController.GetBossArchetype(wave)))
                    : AIController.GetArchetypeTag(AIController.GetStandardArchetype(wave));

                if (_p2TmpLabel != null)
                {
                    if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.BulletHell)
                    {
                        _p2TmpLabel.text = $"CEHENNEM KALESİ: %{hpInt} ({rawHp} HP){enemyShieldTxt}";
                        _p2TmpLabel.color = new Color(1f, 0.25f, 0.55f);
                    }
                    else if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.Hardcore)
                    {
                        _p2TmpLabel.text = $"{phasePrefix}DEMİR KANAT BOSS #{wave} [{archTag}]: %{hpInt} ({rawHp} HP){enemyShieldTxt}";
                        _p2TmpLabel.color = bpc != null && bpc.IsPhase3 ? new Color(1f, 0.1f, 0.5f) : new Color(1f, 0.25f, 0.25f);
                    }
                    else if (isBoss)
                    {
                        _p2TmpLabel.text = $"{phasePrefix}{title} [{archTag}]: %{hpInt} ({rawHp} HP){enemyShieldTxt}";
                        _p2TmpLabel.color = bpc != null && bpc.IsPhase3 ? new Color(1f, 0.15f, 0.55f) : (bpc != null && bpc.IsPhase2 ? new Color(1f, 0.45f, 0.15f) : new Color(1f, 0.85f, 0.2f));
                    }
                    else
                    {
                        string waveLabel = (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.Endless)
                            ? $"DALGA {wave}"
                            : $"[{wave}/{totalPlanes}]";
                        _p2TmpLabel.text = $"{waveLabel} {title} [{archTag}]: %{hpInt}{enemyShieldTxt}";
                        _p2TmpLabel.color = new Color(1f, 0.45f, 0.45f);
                    }
                }

                if (_p2FillImage != null)
                {
                    if (isBoss)
                    {
                        if (bpc != null && bpc.IsPhase3)
                            _p2FillImage.color = new Color(1f, 0.05f, 0.45f); // Apex Kor
                        else if (bpc != null && bpc.IsPhase2)
                            _p2FillImage.color = new Color(1f, 0.35f, 0.08f); // Aşırı Yük Turuncu
                        else
                            _p2FillImage.color = new Color(1f, 0.70f, 0.12f); // Altın Boss
                    }
                    else
                    {
                        _p2FillImage.color = new Color(1f, 0.2f, 0.25f);
                    }
                }

                string diffTag = "";
                switch (GameSettings.SelectedDifficulty)
                {
                    case GameSettings.Difficulty.Kolay: diffTag = "<size=80%><color=#2ECC71>[KOLAY]</color></size>"; break;
                    case GameSettings.Difficulty.Zor:   diffTag = "<size=80%><color=#E74C3C><b>[ZOR]</b></color></size>"; break;
                    default:                            diffTag = "<size=80%><color=#F39C12>[NORMAL]</color></size>"; break;
                }

                if (_waveBadgeTMP != null)
                {
                    if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.Endless)
                    {
                        int best = ProfileManager.GetInt("AirBattle_EndlessHighScore", 1);
                        _waveBadgeTMP.text = isBoss
                            ? $"<color=#F1C40F>SONSUZ HAREKÂT BOSS: DALGA {wave}</color> {diffTag}"
                            : $"SONSUZ HAVA HAREKÂTI: {wave} (REKOR: {best}) {diffTag}";
                    }
                    else if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.BossRush)
                    {
                        _waveBadgeTMP.text = $"<color=#E74C3C>AS FİLOSU TAARRUZU: {wave} / 4</color> {diffTag}";
                    }
                    else if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.BulletHell)
                    {
                        _waveBadgeTMP.text = $"YOĞUN ATEŞ HATTI: 00:00.0 (KADEME 1) {diffTag}";
                    }
                    else if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.TimeAttack)
                    {
                        _waveBadgeTMP.text = $"YILDIRIM ÖNLEME: 60.0s • İMHA: 0 {diffTag}";
                    }
                    else if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.Hardcore)
                    {
                        int best = ProfileManager.GetInt("AirBattle_HardcoreHighScore", 0);
                        _waveBadgeTMP.text = $"<color=#FF2222>DEMİR KANAT BOSS #{wave}</color> (REKOR: {best}) {diffTag}";
                    }
                    else
                    {
                        if (isBoss)
                        {
                            _waveBadgeTMP.text = $"<color=#F1C40F>BOSS: {wave} / {totalPlanes}</color> {diffTag}";
                        }
                        else
                        {
                            _waveBadgeTMP.text = $"HAREKAT: {wave} / {totalPlanes} {diffTag}";
                        }
                    }
                }
            }
        }
    }

    private string GetHeartsDisplay(int lives)
    {
        if (lives <= 0) return "<color=#94A3B8><b>[CAN YOK]</b></color>";
        int clamped = Mathf.Clamp(lives, 1, 5);
        System.Text.StringBuilder diamonds = new System.Text.StringBuilder();
        for (int i = 0; i < clamped; i++)
        {
            diamonds.Append("♦ ");
        }
        return $"<color=#EF6868>{diamonds}<b>[{lives} CAN]</b></color>";
    }
}
