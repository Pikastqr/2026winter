using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace DoubleMouse
{
    public class DoubleMouseGame : MonoBehaviour
    {
        private enum ScreenState
        {
            Title,
            SongSelect,
            Playing,
            Result
        }

        private enum ModalType
        {
            None,
            MouseAssign,
            Sensitivity,
            NoteSpeed
        }

        private enum CaptureTarget
        {
            None,
            Left,
            Right
        }

        private const float RefWidth = 1920f;
        private const float RefHeight = 1080f;

        private const string LeftSensKey = "DM_LeftSens";
        private const string RightSensKey = "DM_RightSens";
        private const string RhythmSpeedKey = "DM_RhythmSpeed";
        private const string LastDiffKey = "DM_LastDifficulty";
        private const string LastSongIdKey = "DM_LastSongId";

        // Shared UI colors
        private static readonly Color TitleBgColor = new Color32(42, 42, 42, 255);
        private static readonly Color TitleBlueText = new Color32(72, 188, 240, 255);
        private static readonly Color TitleYellowText = new Color32(255, 236, 38, 255);
        private static readonly Color CyanArrowColor = new Color32(0, 240, 255, 255);
        private static readonly Color YellowArrowColor = new Color32(255, 240, 0, 255);
        private static readonly Color YellowButtonColor = new Color32(255, 214, 0, 255);
        private static readonly Color DarkTextColor = new Color32(24, 12, 40, 255);
        private static readonly Color BlueMouseColor = new Color32(41, 182, 246, 255);
        private static readonly Color OrangeMouseColor = new Color32(255, 145, 36, 255);
        private static readonly Color SecondaryBtnColor = new Color32(55, 22, 92, 255);
        private static readonly Color ModalCardColor = new Color32(28, 18, 48, 248);

        private ScreenState _screen = ScreenState.Title;
        private ModalType _modal = ModalType.None;
        private CaptureTarget _captureTarget = CaptureTarget.None;
        private float _captureIgnoreTimer = 0f;

        private Font _uiFont;
        private Sprite _crosshairSprite;
        private Sprite _roundedRectSprite;
        private Sprite _circleSprite;
        private Sprite _solidTriSprite;
        private Sprite _hollowTriSprite;
        private Sprite _starburstFrameSprite;
        private Sprite _diamondSprite;
        private Sprite _hexButtonSprite;
        private Sprite _titleBorderSprite;
        private Sprite _softResultBgSprite;
        private readonly Sprite[] _diffEmblemSprites = new Sprite[RhythmDifficultyInfo.Count];
        private readonly Dictionary<string, Sprite> _jacketCache = new Dictionary<string, Sprite>();

        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private AudioClip _popClip;
        private AudioClip _finishClip;

        private RectTransform _canvasRect;
        private Image _masterBgImage;

        // Panels
        private GameObject _titlePanel;
        private GameObject _songSelectPanel;
        private GameObject _playPanel;
        private GameObject _resultPanel;
        private GameObject _modalOverlayPanel;

        // Title UI
        private Text _titleHintStatusText;
        private GameObject _titlePermWarningBox;
        private float _lastTitleLeftClickTime = -10f;
        private float _lastTitleRightClickTime = -10f;
        private float _titleSimCooldown = 0f;

        // Song Select UI & state
        private List<SongMetadata> _songs = new List<SongMetadata>();
        private int _selectedSongIndex = 0;
        private RhythmDifficulty _selectedDifficulty = RhythmDifficulty.Nova;
        private Color _currentSelectBgColor;
        private Color _targetSelectBgColor;
        private float _carouselPopAnim = 1f;

        private Image _selectBgImage;
        private Image _diffEmblemImage;
        private Text _diffNameText;
        private Image _diffBoxBg;

        private RectTransform _centerJacketRoot;
        private Image _centerStarFrame;
        private Image _centerJacketArt;
        private Image _leftStarFrame;
        private Image _leftJacketArt;
        private Image _rightStarFrame;
        private Image _rightJacketArt;
        private Text _selectedSongTitleText;
        private Text _selectedSongMetaText;
        private GameObject _selectPermWarningBox;

        // Modals
        private GameObject _mouseAssignCard;
        private GameObject _sensitivityCard;
        private GameObject _noteSpeedCard;

        // Mouse Assign Modal UI
        private Image _leftActivityDot;
        private Image _rightActivityDot;
        private float _leftActivityGlow;
        private float _rightActivityGlow;
        private Text _assignLeftDeviceText;
        private Text _assignRightDeviceText;
        private Text _assignCaptureHintText;
        private GameObject _modalPermBtnObj;

        // Sensitivity Modal UI
        private Text _leftSensLabel;
        private Slider _leftSensSlider;
        private Text _rightSensLabel;
        private Slider _rightSensSlider;

        // Note Speed Modal UI
        private Text _noteSpeedLabel;
        private Slider _noteSpeedSlider;

        // Gameplay Controller
        private RhythmGameController _rhythmController;

        // Result UI
        private Image _resultBgImage;
        private Image _resultDiffEmblem;
        private Text _resultSongTitleText;
        private Text _resultDiffLabelText;
        private Text _resultRankText;
        private Image _resultRankCircle;
        private Text _resultRateText;
        private Text _resultScoreComboText;
        private Text _resultPerfectValueText;
        private Text _resultGreatValueText;
        private Text _resultGoodValueText;
        private Text _resultMissValueText;
        private Button _resultBackToSelectBtn;
        private float _resultUnlockTimer;

        // Persistent settings
        private float _leftSensitivity = 1.25f;
        private float _rightSensitivity = 1.25f;
        private float _rhythmApproachSpeed = 1.0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindAnyObjectByType<DoubleMouseGame>() != null)
            {
                return;
            }
            var go = new GameObject("DoubleMouseGame");
            DontDestroyOnLoad(go);
            go.AddComponent<DoubleMouseGame>();
        }

        private void Awake()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = TitleBgColor;
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            _uiFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Yu Gothic UI", "Yu Gothic", "Meiryo", "MS Gothic", "Segoe UI", "Arial" },
                48
            );

            _crosshairSprite = ProceduralSprites.CreateCrosshairSprite(128);
            _roundedRectSprite = ProceduralSprites.CreateRoundedRectSprite(96, 18);
            _circleSprite = ProceduralSprites.CreateCircleSprite(128);
            _solidTriSprite = ProceduralSprites.CreateTriangleSprite(96);
            _hollowTriSprite = ProceduralSprites.CreateHollowTriangleSprite(128, 0.048f);
            _starburstFrameSprite = ProceduralSprites.CreateStarburstFrameSprite(384);
            _diamondSprite = ProceduralSprites.CreateDiamondSprite(256);
            _hexButtonSprite = ProceduralSprites.CreateHexagonButtonSprite(380, 190, 0.045f);
            _titleBorderSprite = ProceduralSprites.CreateTitleBorderSprite(640, 360, 3);
            _softResultBgSprite = ProceduralSprites.CreateSoftResultBgSprite(320, 180);

            for (int i = 0; i < RhythmDifficultyInfo.Count; i++)
            {
                _diffEmblemSprites[i] = ProceduralSprites.CreateDifficultyEmblemSprite((RhythmDifficulty)i, 256);
            }

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;

            _popClip = ProceduralSprites.CreatePopSound();
            _finishClip = ProceduralSprites.CreateFinishSound();

            _leftSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(LeftSensKey, 1.25f), 0.2f, 4.0f);
            _rightSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(RightSensKey, 1.25f), 0.2f, 4.0f);
            _rhythmApproachSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(RhythmSpeedKey, 1.0f), 0.5f, 2.5f);
            _selectedDifficulty = (RhythmDifficulty)Mathf.Clamp(PlayerPrefs.GetInt(LastDiffKey, (int)RhythmDifficulty.Stardust), 0, RhythmDifficultyInfo.Count - 1);

            ReloadSongList();

            _currentSelectBgColor = RhythmDifficultyInfo.GetSelectBgColor(_selectedDifficulty);
            _targetSelectBgColor = _currentSelectBgColor;

            EnsureEventSystem();
            BuildCanvasUI();

            MultiMouseInput.Initialize();
            SetScreen(ScreenState.Title);
            // Open mouse recognition settings modal immediately on game startup
            OpenModal(ModalType.MouseAssign, false);
        }

        private void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            MultiMouseInput.Shutdown();
        }

        private void OnApplicationQuit()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            MultiMouseInput.Shutdown();
        }

        private void ReloadSongList()
        {
            string prevId = (_songs != null && _selectedSongIndex >= 0 && _selectedSongIndex < _songs.Count)
                ? _songs[_selectedSongIndex].id
                : PlayerPrefs.GetString(LastSongIdKey, string.Empty);

            _songs = ChartDatabase.LoadSongs();
            if (_songs == null || _songs.Count == 0)
            {
                _songs = new List<SongMetadata>
                {
                    new SongMetadata { id = "RhythmSong", title = "RhythmSong", audioFile = "RhythmSong.ogg" }
                };
            }

            _selectedSongIndex = 0;
            if (!string.IsNullOrEmpty(prevId))
            {
                for (int i = 0; i < _songs.Count; i++)
                {
                    if (_songs[i].id == prevId)
                    {
                        _selectedSongIndex = i;
                        break;
                    }
                }
            }
        }

        private SongMetadata CurrentSong => (_songs != null && _songs.Count > 0)
            ? _songs[Mathf.Clamp(_selectedSongIndex, 0, _songs.Count - 1)]
            : null;

        private void Update()
        {
            MultiMouseInput.PollAll();

            if (WasEscapePressedThisFrame())
            {
                HandleEscape();
            }

            if (_modal != ModalType.None)
            {
                UpdateModal();
            }

            switch (_screen)
            {
                case ScreenState.Title:
                    UpdateTitleScreen();
                    break;

                case ScreenState.SongSelect:
                    UpdateSongSelectScreen();
                    break;

                case ScreenState.Playing:
                    _rhythmController?.Tick(_leftSensitivity, _rightSensitivity);
                    break;

                case ScreenState.Result:
                    if (_resultUnlockTimer > 0f)
                    {
                        _resultUnlockTimer -= Time.deltaTime;
                        if (_resultUnlockTimer <= 0f)
                        {
                            _resultUnlockTimer = 0f;
                            if (_resultBackToSelectBtn != null) _resultBackToSelectBtn.interactable = true;
                        }
                    }
                    break;
            }
        }

        private void HandleEscape()
        {
            if (_captureTarget != CaptureTarget.None)
            {
                _captureTarget = CaptureTarget.None;
                RefreshMouseAssignModalUI();
                return;
            }

            if (_modal != ModalType.None)
            {
                CloseModal();
                return;
            }

            if (_screen == ScreenState.Playing)
            {
                SetScreen(ScreenState.SongSelect);
            }
            else if (_screen == ScreenState.Result)
            {
                SetScreen(ScreenState.SongSelect);
            }
            else if (_screen == ScreenState.SongSelect)
            {
                SetScreen(ScreenState.Title);
            }
        }

        private static bool WasEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private static bool WasConfirmKeyPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#endif
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }
            var esGo = new GameObject("EventSystem");
            DontDestroyOnLoad(esGo);
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildCanvasUI()
        {
            var canvasGo = new GameObject("GameCanvas");
            DontDestroyOnLoad(canvasGo);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            _canvasRect = canvasGo.GetComponent<RectTransform>();

            _masterBgImage = CreateImage("MasterBackground", _canvasRect, null, TitleBgColor);
            StretchFull(_masterBgImage.rectTransform);
            _masterBgImage.raycastTarget = false;

            BuildTitlePanel();
            BuildSongSelectPanel();
            BuildPlayPanel();
            BuildResultPanel();
            BuildModals();
        }

        // =========================================================
        // 1. TITLE SCREEN
        // =========================================================
        private void BuildTitlePanel()
        {
            _titlePanel = CreatePanel("TitlePanel", _canvasRect);

            var bg = CreateImage("TitleBg", _titlePanel.transform, null, TitleBgColor);
            StretchFull(bg.rectTransform);
            bg.raycastTarget = false;

            var border = CreateImage("TitleNeonBorder", _titlePanel.transform, _titleBorderSprite, Color.white);
            border.rectTransform.anchorMin = Vector2.zero;
            border.rectTransform.anchorMax = Vector2.one;
            border.rectTransform.offsetMin = new Vector2(14f, 14f);
            border.rectTransform.offsetMax = new Vector2(-14f, -14f);
            border.raycastTarget = false;

            CreateText(
                "TitleLogo",
                _titlePanel.transform,
                "Title",
                new Vector2(0f, 120f),
                new Vector2(1000f, 180f),
                122,
                TitleBlueText,
                FontStyle.BoldAndItalic,
                TextAnchor.MiddleCenter
            );

            var startText = CreateText(
                "StartLabel",
                _titlePanel.transform,
                "Start",
                new Vector2(0f, -125f),
                new Vector2(500f, 100f),
                66,
                TitleYellowText,
                FontStyle.BoldAndItalic,
                TextAnchor.MiddleCenter
            );
            // Allow clicking "Start" directly as a convenient fallback when testing with 1 mouse
            var startFallbackBtn = startText.gameObject.AddComponent<Button>();
            startText.raycastTarget = true;
            startFallbackBtn.transition = Selectable.Transition.ColorTint;
            startFallbackBtn.onClick.AddListener(() =>
            {
                if (MultiMouseInput.ConnectedCount < 2)
                {
                    ProceedFromTitle();
                }
            });

            CreateText(
                "SimClickSubLabel",
                _titlePanel.transform,
                "同時クリックでスタート",
                new Vector2(0f, -198f),
                new Vector2(560f, 44f),
                25,
                TitleYellowText,
                FontStyle.Bold,
                TextAnchor.MiddleCenter
            );

            var underline = CreateImage("SimClickUnderline", _titlePanel.transform, null, TitleYellowText);
            underline.rectTransform.anchoredPosition = new Vector2(0f, -220f);
            underline.rectTransform.sizeDelta = new Vector2(286f, 3f);
            underline.raycastTarget = false;

            var titleMouseBtn = CreateStyledButton(
                "TitleMouseSettingsBtn",
                _titlePanel.transform,
                "マウス設定",
                new Vector2(790f, -465f),
                new Vector2(210f, 56f),
                new Color32(54, 58, 78, 235),
                Color.white,
                22
            );
            titleMouseBtn.onClick.AddListener(() => OpenModal(ModalType.MouseAssign));

            _titleHintStatusText = CreateText(
                "TitleMouseStatus",
                _titlePanel.transform,
                "",
                new Vector2(0f, -475f),
                new Vector2(1240f, 40f),
                20,
                new Color(1f, 1f, 1f, 0.55f),
                FontStyle.Normal,
                TextAnchor.MiddleCenter
            );

            _titlePermWarningBox = CreatePermissionWarningBox(_titlePanel.transform, new Vector2(0f, -385f));
        }

        private void UpdateTitleScreen()
        {
            if (_titlePermWarningBox != null)
            {
                _titlePermWarningBox.SetActive(!MultiMouseInput.HasPermission && _modal == ModalType.None);
            }

            int conn = MultiMouseInput.ConnectedCount;
            if (_titleHintStatusText != null)
            {
                string leftLabel = MultiMouseInput.GetDeviceLabel(MultiMouseInput.LeftDeviceId);
                string rightLabel = MultiMouseInput.GetDeviceLabel(MultiMouseInput.RightDeviceId);
                if (conn >= 2)
                {
                    _titleHintStatusText.text = $"左: {leftLabel}  /  右: {rightLabel}  — 左右マウスのいずれかのボタン同時押しでスタート";
                }
                else
                {
                    _titleHintStatusText.text = $"マウス {conn}台 認識中 — 左右ボタン同時押し（または Start クリック / Space）でも開始できます";
                }
            }

            // Do not trigger simultaneous start while a settings modal is open
            if (_modal != ModalType.None)
            {
                return;
            }

            if (_titleSimCooldown > 0f)
            {
                _titleSimCooldown -= Time.unscaledDeltaTime;
                return;
            }

            float now = Time.unscaledTime;
            bool hasLeft = MultiMouseInput.TryGetLeftState(out var left);
            bool hasRight = MultiMouseInput.TryGetRightState(out var right);

            if (hasLeft && hasRight && MultiMouseInput.LeftDeviceId != MultiMouseInput.RightDeviceId)
            {
                if (left.AnyButtonDown) _lastTitleLeftClickTime = now;
                if (right.AnyButtonDown) _lastTitleRightClickTime = now;

                bool leftPressed = left.AnyButtonDown || (now - _lastTitleLeftClickTime) <= 0.28f;
                bool rightPressed = right.AnyButtonDown || (now - _lastTitleRightClickTime) <= 0.28f;

                if (leftPressed && rightPressed)
                {
                    ProceedFromTitle();
                    return;
                }
            }

            // Also check if any two distinct connected mouse devices currently have any button pressed simultaneously
            var allDevices = MultiMouseInput.Devices;
            int activePressedDevices = 0;
            for (int i = 0; i < allDevices.Count; i++)
            {
                if (allDevices[i].Connected && allDevices[i].AnyButtonDown)
                {
                    activePressedDevices++;
                }
            }
            if (activePressedDevices >= 2)
            {
                ProceedFromTitle();
                return;
            }

            if (conn < 2 && hasLeft)
            {
                // Single-mouse fallback: simultaneous left + right button press on the single mouse
                if (left.LeftDown || left.LeftClickedThisFrame) _lastTitleLeftClickTime = now;
                if (left.RightDown || left.RightClickedThisFrame) _lastTitleRightClickTime = now;

                bool bothButtons = (left.LeftDown && left.RightDown)
                    || ((now - _lastTitleLeftClickTime) <= 0.28f && (now - _lastTitleRightClickTime) <= 0.28f);
                if (bothButtons)
                {
                    ProceedFromTitle();
                    return;
                }
            }

            if (WasConfirmKeyPressedThisFrame())
            {
                ProceedFromTitle();
            }
        }

        private void ProceedFromTitle()
        {
            _lastTitleLeftClickTime = -10f;
            _lastTitleRightClickTime = -10f;
            PlayClickSfx();
            SetScreen(ScreenState.SongSelect);
        }

        // =========================================================
        // 2. SONG SELECT SCREEN
        // =========================================================
        private void BuildSongSelectPanel()
        {
            _songSelectPanel = CreatePanel("SongSelectPanel", _canvasRect);

            _selectBgImage = CreateImage("SelectBg", _songSelectPanel.transform, null, _currentSelectBgColor);
            StretchFull(_selectBgImage.rectTransform);
            _selectBgImage.raycastTarget = false;

            // Top-left green slanted banner "曲選択画面"
            var greenBannerSprite = ProceduralSprites.CreateTrapezoidSprite(
                410, 88,
                0.0f, 1.0f,
                0.0f, 0.84f,
                new Color32(28, 192, 16, 255),
                new Color32(52, 230, 32, 255),
                new Color32(140, 255, 120, 255),
                0.05f
            );
            var bannerImg = CreateImage("TopLeftBanner", _songSelectPanel.transform, greenBannerSprite, Color.white);
            bannerImg.rectTransform.anchorMin = new Vector2(0f, 1f);
            bannerImg.rectTransform.anchorMax = new Vector2(0f, 1f);
            bannerImg.rectTransform.pivot = new Vector2(0f, 1f);
            bannerImg.rectTransform.anchoredPosition = Vector2.zero;
            bannerImg.rectTransform.sizeDelta = new Vector2(410f, 88f);
            bannerImg.raycastTarget = false;

            CreateText(
                "BannerLabel",
                bannerImg.transform,
                "曲選択画面",
                new Vector2(-24f, 2f),
                new Vector2(340f, 70f),
                34,
                Color.white,
                FontStyle.Bold,
                TextAnchor.MiddleCenter
            );

            // Top-center Difficulty Selector: ◀ [ Emblem + Name ] ▶
            var diffPrevBtn = CreateIconButton(
                "DiffPrevBtn",
                _songSelectPanel.transform,
                _solidTriSprite,
                new Vector2(-235f, 434f),
                new Vector2(78f, 78f),
                CyanArrowColor,
                180f
            );
            diffPrevBtn.onClick.AddListener(() => CycleDifficulty(-1));

            var diffBoxGo = new GameObject("DifficultyBox");
            diffBoxGo.transform.SetParent(_songSelectPanel.transform, false);
            var diffBoxRect = diffBoxGo.AddComponent<RectTransform>();
            diffBoxRect.anchoredPosition = new Vector2(0f, 434f);
            diffBoxRect.sizeDelta = new Vector2(340f, 92f);
            _diffBoxBg = diffBoxGo.AddComponent<Image>();
            _diffBoxBg.sprite = _roundedRectSprite;
            _diffBoxBg.type = Image.Type.Sliced;
            _diffBoxBg.color = new Color(0f, 0f, 0f, 0.36f);

            _diffEmblemImage = CreateImage("DiffEmblem", diffBoxGo.transform, _diffEmblemSprites[0], Color.white);
            _diffEmblemImage.rectTransform.anchoredPosition = new Vector2(-108f, 0f);
            _diffEmblemImage.rectTransform.sizeDelta = new Vector2(68f, 68f);
            _diffEmblemImage.raycastTarget = false;

            _diffNameText = CreateText(
                "DiffName",
                diffBoxGo.transform,
                "Nova",
                new Vector2(32f, 0f),
                new Vector2(236f, 82f),
                48,
                Color.white,
                FontStyle.Bold,
                TextAnchor.MiddleCenter
            );

            var diffNextBtn = CreateIconButton(
                "DiffNextBtn",
                _songSelectPanel.transform,
                _solidTriSprite,
                new Vector2(235f, 434f),
                new Vector2(78f, 78f),
                YellowArrowColor,
                0f
            );
            diffNextBtn.onClick.AddListener(() => CycleDifficulty(1));

            // Center Song Carousel: ◁ [PrevJacket] [CenterJacket] [NextJacket] ▷
            var songPrevArrow = CreateIconButton(
                "SongPrevArrow",
                _songSelectPanel.transform,
                _hollowTriSprite,
                new Vector2(-575f, 52f),
                new Vector2(114f, 114f),
                CyanArrowColor,
                180f
            );
            songPrevArrow.onClick.AddListener(() => CycleSong(-1));

            var songNextArrow = CreateIconButton(
                "SongNextArrow",
                _songSelectPanel.transform,
                _hollowTriSprite,
                new Vector2(575f, 52f),
                new Vector2(114f, 114f),
                YellowArrowColor,
                0f
            );
            songNextArrow.onClick.AddListener(() => CycleSong(1));

            // Side jackets (prev / next)
            var leftCard = BuildJacketDisplay("PrevSongJacket", _songSelectPanel.transform, new Vector2(-340f, 52f), 228f, 152f, out _leftStarFrame, out _leftJacketArt);
            var leftCardBtn = leftCard.gameObject.AddComponent<Button>();
            leftCardBtn.targetGraphic = _leftStarFrame;
            leftCardBtn.onClick.AddListener(() => CycleSong(-1));

            var rightCard = BuildJacketDisplay("NextSongJacket", _songSelectPanel.transform, new Vector2(340f, 52f), 228f, 152f, out _rightStarFrame, out _rightJacketArt);
            var rightCardBtn = rightCard.gameObject.AddComponent<Button>();
            rightCardBtn.targetGraphic = _rightStarFrame;
            rightCardBtn.onClick.AddListener(() => CycleSong(1));

            // Center main jacket
            _centerJacketRoot = BuildJacketDisplay("CenterSongJacket", _songSelectPanel.transform, new Vector2(0f, 52f), 404f, 272f, out _centerStarFrame, out _centerJacketArt);

            // Song title & chart info beneath center jacket
            _selectedSongTitleText = CreateText(
                "SelectedSongTitle",
                _songSelectPanel.transform,
                "RhythmSong",
                new Vector2(0f, -172f),
                new Vector2(860f, 54f),
                38,
                Color.white,
                FontStyle.Bold,
                TextAnchor.MiddleCenter
            );

            _selectedSongMetaText = CreateText(
                "SelectedSongMeta",
                _songSelectPanel.transform,
                "BPM 152  |  NOTES 0",
                new Vector2(0f, -218f),
                new Vector2(860f, 38f),
                22,
                new Color(1f, 1f, 1f, 0.82f),
                FontStyle.Normal,
                TextAnchor.MiddleCenter
            );

            // Bottom trapezoid setting tabs (4 tabs matching mockup: 2 left, 2 right)
            Color tabBottom = new Color32(6, 74, 158, 255);
            Color tabTop = new Color32(18, 138, 224, 255);
            Color tabEdge = new Color32(85, 232, 255, 255);

            var leftOuterTabSprite = ProceduralSprites.CreateTrapezoidSprite(345, 112, 0.0f, 0.92f, 0.08f, 1.0f, tabBottom, tabTop, tabEdge, 0.06f);
            var leftInnerTabSprite = ProceduralSprites.CreateTrapezoidSprite(345, 112, 0.0f, 0.90f, 0.08f, 0.98f, tabBottom, tabTop, tabEdge, 0.06f);
            var rightInnerTabSprite = ProceduralSprites.CreateTrapezoidSprite(345, 112, 0.10f, 1.0f, 0.02f, 0.92f, tabBottom, tabTop, tabEdge, 0.06f);
            var rightOuterTabSprite = ProceduralSprites.CreateTrapezoidSprite(345, 112, 0.08f, 1.0f, 0.0f, 0.92f, tabBottom, tabTop, tabEdge, 0.06f);

            var mouseRecogBtn = CreateSpriteButton("MouseRecogTabBtn", _songSelectPanel.transform, leftOuterTabSprite, "マウス認識", new Vector2(-782f, -484f), new Vector2(345f, 112f), 28);
            mouseRecogBtn.onClick.AddListener(() => OpenModal(ModalType.MouseAssign));

            var sensTabBtn = CreateSpriteButton("SensitivityTabBtn", _songSelectPanel.transform, leftInnerTabSprite, "感度設定", new Vector2(-438f, -484f), new Vector2(345f, 112f), 28);
            sensTabBtn.onClick.AddListener(() => OpenModal(ModalType.Sensitivity));

            var speedTabBtn = CreateSpriteButton("NoteSpeedTabBtn", _songSelectPanel.transform, rightInnerTabSprite, "ノーツ速度", new Vector2(438f, -484f), new Vector2(345f, 112f), 28);
            speedTabBtn.onClick.AddListener(() => OpenModal(ModalType.NoteSpeed));

            var volTabBtn = CreateSpriteButton("VolumeTabBtn", _songSelectPanel.transform, rightOuterTabSprite, "音量設定", new Vector2(782f, -484f), new Vector2(345f, 112f), 28);
            // Per user request: pressing Volume Settings does nothing ("音量設定は押しても何も起きなくてOK")
            volTabBtn.onClick.AddListener(() => { });

            // Center hexagon Start button overlapping the bottom bar
            var startHexBtn = CreateSpriteButton("HexStartBtn", _songSelectPanel.transform, _hexButtonSprite, "スタート", new Vector2(0f, -380f), new Vector2(356f, 184f), 46);
            startHexBtn.onClick.AddListener(() =>
            {
                PlayClickSfx();
                SetScreen(ScreenState.Playing);
            });

            _selectPermWarningBox = CreatePermissionWarningBox(_songSelectPanel.transform, new Vector2(0f, 315f));
        }

        private RectTransform BuildJacketDisplay(
            string name,
            Transform parent,
            Vector2 pos,
            float starSize,
            float diamondSize,
            out Image starFrameImg,
            out Image artImg)
        {
            var rootGo = new GameObject(name);
            rootGo.transform.SetParent(parent, false);
            var rootRect = rootGo.AddComponent<RectTransform>();
            rootRect.anchoredPosition = pos;
            rootRect.sizeDelta = new Vector2(starSize, starSize);

            starFrameImg = CreateImage("StarburstFrame", rootGo.transform, _starburstFrameSprite, Color.white);
            starFrameImg.rectTransform.sizeDelta = new Vector2(starSize, starSize);

            var maskGo = new GameObject("DiamondMask");
            maskGo.transform.SetParent(rootGo.transform, false);
            var maskRect = maskGo.AddComponent<RectTransform>();
            maskRect.sizeDelta = new Vector2(diamondSize, diamondSize);
            var maskImg = maskGo.AddComponent<Image>();
            maskImg.sprite = _diamondSprite;
            maskImg.raycastTarget = false;
            var mask = maskGo.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            artImg = CreateImage("JacketArt", maskGo.transform, null, Color.white);
            artImg.rectTransform.sizeDelta = new Vector2(diamondSize, diamondSize);
            artImg.raycastTarget = false;

            return rootRect;
        }

        private void CycleDifficulty(int delta)
        {
            _selectedDifficulty = RhythmDifficultyInfo.Cycle(_selectedDifficulty, delta);
            PlayerPrefs.SetInt(LastDiffKey, (int)_selectedDifficulty);
            PlayClickSfx();
            _carouselPopAnim = 0.92f;
            RefreshSongSelectVisuals(false);
        }

        private void CycleSong(int delta)
        {
            if (_songs == null || _songs.Count == 0) return;
            _selectedSongIndex = (_selectedSongIndex + delta) % _songs.Count;
            if (_selectedSongIndex < 0) _selectedSongIndex += _songs.Count;

            if (CurrentSong != null)
            {
                PlayerPrefs.SetString(LastSongIdKey, CurrentSong.id);
            }
            PlayClickSfx();
            _carouselPopAnim = 0.88f;
            RefreshSongSelectVisuals(false);
        }

        private void RefreshSongSelectVisuals(bool instantBg)
        {
            Color accent = RhythmDifficultyInfo.GetAccentColor(_selectedDifficulty);
            _targetSelectBgColor = RhythmDifficultyInfo.GetSelectBgColor(_selectedDifficulty);
            if (instantBg)
            {
                _currentSelectBgColor = _targetSelectBgColor;
                if (_selectBgImage != null) _selectBgImage.color = _currentSelectBgColor;
                if (_masterBgImage != null) _masterBgImage.color = _currentSelectBgColor;
            }

            if (_diffEmblemImage != null) _diffEmblemImage.sprite = _diffEmblemSprites[(int)_selectedDifficulty];
            if (_diffNameText != null) _diffNameText.text = RhythmDifficultyInfo.GetDisplayName(_selectedDifficulty);

            if (_centerStarFrame != null) _centerStarFrame.color = accent;
            Color sideStarCol = new Color(accent.r * 0.85f, accent.g * 0.85f, accent.b * 0.85f, 0.88f);
            if (_leftStarFrame != null) _leftStarFrame.color = sideStarCol;
            if (_rightStarFrame != null) _rightStarFrame.color = sideStarCol;

            if (_songs != null && _songs.Count > 0)
            {
                int count = _songs.Count;
                int curIdx = Mathf.Clamp(_selectedSongIndex, 0, count - 1);
                int prevIdx = (curIdx - 1 + count) % count;
                int nextIdx = (curIdx + 1) % count;

                var curSong = _songs[curIdx];
                var prevSong = _songs[prevIdx];
                var nextSong = _songs[nextIdx];

                if (_centerJacketArt != null) _centerJacketArt.sprite = GetOrBuildJacketSprite(curSong);
                if (_leftJacketArt != null)
                {
                    _leftJacketArt.sprite = GetOrBuildJacketSprite(prevSong);
                    _leftJacketArt.color = new Color(0.88f, 0.88f, 0.88f, 0.92f);
                }
                if (_rightJacketArt != null)
                {
                    _rightJacketArt.sprite = GetOrBuildJacketSprite(nextSong);
                    _rightJacketArt.color = new Color(0.88f, 0.88f, 0.88f, 0.92f);
                }

                var chart = ChartDatabase.LoadChart(curSong, _selectedDifficulty);
                int noteCount = chart != null && chart.notes != null ? chart.notes.Count : 0;
                float bpm = chart != null && chart.bpm > 1f ? chart.bpm : curSong.bpm;

                if (_selectedSongTitleText != null)
                {
                    _selectedSongTitleText.text = !string.IsNullOrEmpty(curSong.title) ? curSong.title : curSong.id;
                }
                if (_selectedSongMetaText != null)
                {
                    _selectedSongMetaText.text = $"BPM {bpm:0.#}   |   {RhythmDifficultyInfo.GetDisplayName(_selectedDifficulty)} ({noteCount} Notes)";
                }
            }

            UpdateNoteSpeedLabel();
        }

        private Sprite GetOrBuildJacketSprite(SongMetadata song)
        {
            if (song == null) return _circleSprite;
            Sprite custom = ChartDatabase.TryLoadCustomJacket(song);
            if (custom != null) return custom;

            string key = $"{song.id}_{song.jacketColorA}_{song.jacketColorB}";
            if (_jacketCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            if (!ColorUtility.TryParseHtmlString(song.jacketColorA, out Color colA))
            {
                colA = new Color32(20, 40, 120, 255);
            }
            if (!ColorUtility.TryParseHtmlString(song.jacketColorB, out Color colB))
            {
                colB = new Color32(224, 0, 200, 255);
            }

            var generated = ProceduralSprites.CreateDefaultJacketSprite(colA, colB, 256);
            _jacketCache[key] = generated;
            return generated;
        }

        private void UpdateSongSelectScreen()
        {
            _currentSelectBgColor = Color.Lerp(_currentSelectBgColor, _targetSelectBgColor, Mathf.Clamp01(Time.deltaTime * 11f));
            if (_selectBgImage != null) _selectBgImage.color = _currentSelectBgColor;
            if (_masterBgImage != null) _masterBgImage.color = _currentSelectBgColor;

            if (_carouselPopAnim < 1f)
            {
                _carouselPopAnim = Mathf.MoveTowards(_carouselPopAnim, 1f, Time.deltaTime * 1.4f);
                if (_centerJacketRoot != null)
                {
                    _centerJacketRoot.localScale = Vector3.one * Mathf.SmoothStep(0.88f, 1.0f, Mathf.InverseLerp(0.88f, 1.0f, _carouselPopAnim));
                }
            }
            else if (_centerJacketRoot != null)
            {
                _centerJacketRoot.localScale = Vector3.one;
            }

            if (_selectPermWarningBox != null)
            {
                _selectPermWarningBox.SetActive(!MultiMouseInput.HasPermission && _modal == ModalType.None);
            }
        }

        // =========================================================
        // 3. FOCUSED SETTINGS MODALS
        // =========================================================
        private void BuildModals()
        {
            _modalOverlayPanel = CreatePanel("ModalOverlayPanel", _canvasRect);

            var dimBg = CreateImage("ModalBackdrop", _modalOverlayPanel.transform, null, new Color(0f, 0f, 0f, 0.72f));
            StretchFull(dimBg.rectTransform);
            var backdropBtn = dimBg.gameObject.AddComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(() =>
            {
                if (_captureTarget == CaptureTarget.None)
                {
                    CloseModal();
                }
            });

            BuildMouseAssignModal();
            BuildSensitivityModal();
            BuildNoteSpeedModal();
        }

        private void BuildMouseAssignModal()
        {
            _mouseAssignCard = CreateModalCard("MouseAssignCard", new Vector2(880f, 520f), "マウス認識");
            var t = _mouseAssignCard.transform;

            // Left mouse row
            _leftActivityDot = CreateImage("LeftDot", t, _circleSprite, BlueMouseColor);
            _leftActivityDot.rectTransform.anchoredPosition = new Vector2(-390f, 110f);
            _leftActivityDot.rectTransform.sizeDelta = new Vector2(24f, 24f);

            CreateText("LeftTitle", t, "左マウス（水色）", new Vector2(-240f, 110f), new Vector2(260f, 48f), 25, BlueMouseColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            _assignLeftDeviceText = CreateText("LeftDevName", t, "未割り当て", new Vector2(45f, 110f), new Vector2(320f, 48f), 21, Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);

            var assignLeftBtn = CreateStyledButton("AssignLeftBtn", t, "変更する", new Vector2(305f, 110f), new Vector2(166f, 52f), BlueMouseColor, DarkTextColor, 22);
            assignLeftBtn.onClick.AddListener(() =>
            {
                _captureTarget = CaptureTarget.Left;
                _captureIgnoreTimer = 0.18f;
                RefreshMouseAssignModalUI();
            });

            // Right mouse row
            _rightActivityDot = CreateImage("RightDot", t, _circleSprite, OrangeMouseColor);
            _rightActivityDot.rectTransform.anchoredPosition = new Vector2(-390f, 34f);
            _rightActivityDot.rectTransform.sizeDelta = new Vector2(24f, 24f);

            CreateText("RightTitle", t, "右マウス（黄色）", new Vector2(-240f, 34f), new Vector2(260f, 48f), 25, OrangeMouseColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            _assignRightDeviceText = CreateText("RightDevName", t, "未割り当て", new Vector2(45f, 34f), new Vector2(320f, 48f), 21, Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);

            var assignRightBtn = CreateStyledButton("AssignRightBtn", t, "変更する", new Vector2(305f, 34f), new Vector2(166f, 52f), OrangeMouseColor, DarkTextColor, 22);
            assignRightBtn.onClick.AddListener(() =>
            {
                _captureTarget = CaptureTarget.Right;
                _captureIgnoreTimer = 0.18f;
                RefreshMouseAssignModalUI();
            });

            _assignCaptureHintText = CreateText("CaptureHint", t, "", new Vector2(0f, -34f), new Vector2(800f, 44f), 22, YellowButtonColor, FontStyle.Bold, TextAnchor.MiddleCenter);

            var swapBtn = CreateStyledButton("SwapBtn", t, "左右を入れ替え", new Vector2(-150f, -104f), new Vector2(250f, 56f), SecondaryBtnColor, Color.white, 23);
            swapBtn.onClick.AddListener(() =>
            {
                MultiMouseInput.SwapLeftRight();
                RefreshMouseAssignModalUI();
            });

            var reinitBtn = CreateStyledButton("ReinitBtn", t, "マウス再検出", new Vector2(150f, -104f), new Vector2(250f, 56f), SecondaryBtnColor, Color.white, 23);
            reinitBtn.onClick.AddListener(() =>
            {
                MultiMouseInput.Initialize();
                RefreshMouseAssignModalUI();
            });

            var permBtn = CreateStyledButton("ModalPermBtn", t, "入力監視の権限をリクエスト (Mac)", new Vector2(-180f, -192f), new Vector2(360f, 54f), new Color32(140, 48, 48, 255), Color.white, 20);
            permBtn.onClick.AddListener(() =>
            {
                MultiMouseInput.RequestPermission();
                MultiMouseInput.Initialize();
                RefreshMouseAssignModalUI();
            });
            _modalPermBtnObj = permBtn.gameObject;

            var closeBtn = CreateStyledButton("CloseMouseModalBtn", t, "とじる", new Vector2(0f, -192f), new Vector2(240f, 62f), YellowButtonColor, DarkTextColor, 28);
            closeBtn.onClick.AddListener(CloseModal);
        }

        private void BuildSensitivityModal()
        {
            _sensitivityCard = CreateModalCard("SensitivityCard", new Vector2(780f, 410f), "感度設定");
            var t = _sensitivityCard.transform;

            _leftSensLabel = CreateText("LeftSensLabel", t, $"左（水色）の感度: {_leftSensitivity:0.00}", new Vector2(-190f, 65f), new Vector2(320f, 44f), 24, BlueMouseColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            _leftSensSlider = CreateSlider(t, new Vector2(150f, 65f), new Vector2(340f, 34f), 0.2f, 4.0f, _leftSensitivity, BlueMouseColor);
            _leftSensSlider.onValueChanged.AddListener(val =>
            {
                _leftSensitivity = val;
                PlayerPrefs.SetFloat(LeftSensKey, _leftSensitivity);
                _leftSensLabel.text = $"左（水色）の感度: {_leftSensitivity:0.00}";
            });

            _rightSensLabel = CreateText("RightSensLabel", t, $"右（黄色）の感度: {_rightSensitivity:0.00}", new Vector2(-190f, -15f), new Vector2(320f, 44f), 24, OrangeMouseColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            _rightSensSlider = CreateSlider(t, new Vector2(150f, -15f), new Vector2(340f, 34f), 0.2f, 4.0f, _rightSensitivity, OrangeMouseColor);
            _rightSensSlider.onValueChanged.AddListener(val =>
            {
                _rightSensitivity = val;
                PlayerPrefs.SetFloat(RightSensKey, _rightSensitivity);
                _rightSensLabel.text = $"右（黄色）の感度: {_rightSensitivity:0.00}";
            });

            var resetBtn = CreateStyledButton("ResetSensBtn", t, "初期値 (1.25)", new Vector2(-145f, -125f), new Vector2(220f, 56f), SecondaryBtnColor, Color.white, 22);
            resetBtn.onClick.AddListener(() =>
            {
                _leftSensitivity = 1.25f;
                _rightSensitivity = 1.25f;
                PlayerPrefs.SetFloat(LeftSensKey, _leftSensitivity);
                PlayerPrefs.SetFloat(RightSensKey, _rightSensitivity);
                _leftSensSlider.SetValueWithoutNotify(_leftSensitivity);
                _rightSensSlider.SetValueWithoutNotify(_rightSensitivity);
                _leftSensLabel.text = $"左（水色）の感度: {_leftSensitivity:0.00}";
                _rightSensLabel.text = $"右（黄色）の感度: {_rightSensitivity:0.00}";
            });

            var closeBtn = CreateStyledButton("CloseSensModalBtn", t, "とじる", new Vector2(135f, -125f), new Vector2(240f, 62f), YellowButtonColor, DarkTextColor, 28);
            closeBtn.onClick.AddListener(CloseModal);
        }

        private void BuildNoteSpeedModal()
        {
            _noteSpeedCard = CreateModalCard("NoteSpeedCard", new Vector2(780f, 360f), "ノーツ速度");
            var t = _noteSpeedCard.transform;

            _noteSpeedLabel = CreateText("NoteSpeedLabel", t, "", new Vector2(0f, 52f), new Vector2(680f, 48f), 26, CyanArrowColor, FontStyle.Bold, TextAnchor.MiddleCenter);

            _noteSpeedSlider = CreateSlider(t, new Vector2(0f, -12f), new Vector2(540f, 36f), 0.5f, 2.5f, _rhythmApproachSpeed, CyanArrowColor);
            _noteSpeedSlider.onValueChanged.AddListener(val =>
            {
                _rhythmApproachSpeed = val;
                PlayerPrefs.SetFloat(RhythmSpeedKey, _rhythmApproachSpeed);
                UpdateNoteSpeedLabel();
            });

            var resetBtn = CreateStyledButton("ResetSpeedBtn", t, "初期値 (1.00x)", new Vector2(-145f, -108f), new Vector2(220f, 56f), SecondaryBtnColor, Color.white, 22);
            resetBtn.onClick.AddListener(() =>
            {
                _rhythmApproachSpeed = 1.0f;
                PlayerPrefs.SetFloat(RhythmSpeedKey, _rhythmApproachSpeed);
                _noteSpeedSlider.SetValueWithoutNotify(_rhythmApproachSpeed);
                UpdateNoteSpeedLabel();
            });

            var closeBtn = CreateStyledButton("CloseSpeedModalBtn", t, "とじる", new Vector2(135f, -108f), new Vector2(240f, 62f), YellowButtonColor, DarkTextColor, 28);
            closeBtn.onClick.AddListener(CloseModal);
        }

        private GameObject CreateModalCard(string name, Vector2 size, string headerTitle)
        {
            var cardImg = CreateImage(name, _modalOverlayPanel.transform, _roundedRectSprite, ModalCardColor);
            cardImg.type = Image.Type.Sliced;
            cardImg.rectTransform.anchoredPosition = Vector2.zero;
            cardImg.rectTransform.sizeDelta = size;
            // Absorb clicks inside card so backdrop button doesn't close modal accidentally
            cardImg.raycastTarget = true;

            CreateText(
                "Header",
                cardImg.transform,
                headerTitle,
                new Vector2(0f, size.y * 0.5f - 54f),
                new Vector2(size.x - 80f, 64f),
                36,
                Color.white,
                FontStyle.Bold,
                TextAnchor.MiddleCenter
            );

            return cardImg.gameObject;
        }

        private void OpenModal(ModalType type, bool playSfx = true)
        {
            _modal = type;
            _captureTarget = CaptureTarget.None;
            if (playSfx) PlayClickSfx();

            _modalOverlayPanel.SetActive(type != ModalType.None);
            _mouseAssignCard.SetActive(type == ModalType.MouseAssign);
            _sensitivityCard.SetActive(type == ModalType.Sensitivity);
            _noteSpeedCard.SetActive(type == ModalType.NoteSpeed);

            if (type == ModalType.MouseAssign)
            {
                RefreshMouseAssignModalUI();
            }
            else if (type == ModalType.Sensitivity)
            {
                _leftSensSlider.SetValueWithoutNotify(_leftSensitivity);
                _rightSensSlider.SetValueWithoutNotify(_rightSensitivity);
                _leftSensLabel.text = $"左（水色）の感度: {_leftSensitivity:0.00}";
                _rightSensLabel.text = $"右（黄色）の感度: {_rightSensitivity:0.00}";
            }
            else if (type == ModalType.NoteSpeed)
            {
                _noteSpeedSlider.SetValueWithoutNotify(_rhythmApproachSpeed);
                UpdateNoteSpeedLabel();
            }
        }

        private void CloseModal()
        {
            _captureTarget = CaptureTarget.None;
            _modal = ModalType.None;
            _lastTitleLeftClickTime = -10f;
            _lastTitleRightClickTime = -10f;
            _titleSimCooldown = 0.25f;
            if (_modalOverlayPanel != null) _modalOverlayPanel.SetActive(false);
        }

        private void UpdateModal()
        {
            if (_modal != ModalType.MouseAssign) return;

            if (_captureTarget != CaptureTarget.None)
            {
                if (_captureIgnoreTimer > 0f)
                {
                    _captureIgnoreTimer -= Time.unscaledDeltaTime;
                }
                else
                {
                    var devices = MultiMouseInput.Devices;
                    int capturedId = 0;
                    float bestMove = 18f;

                    for (int i = 0; i < devices.Count; i++)
                    {
                        if (!devices[i].Connected) continue;
                        if (devices[i].AnyClickedThisFrame)
                        {
                            capturedId = devices[i].DeviceId;
                            break;
                        }
                        if (devices[i].MovedMagnitude > bestMove)
                        {
                            bestMove = devices[i].MovedMagnitude;
                            capturedId = devices[i].DeviceId;
                        }
                    }

                    if (capturedId > 0)
                    {
                        if (_captureTarget == CaptureTarget.Left)
                        {
                            MultiMouseInput.AssignLeft(capturedId);
                        }
                        else
                        {
                            MultiMouseInput.AssignRight(capturedId);
                        }
                        _captureTarget = CaptureTarget.None;
                        PlayClickSfx();
                        RefreshMouseAssignModalUI();
                    }
                }
            }

            if (MultiMouseInput.TryGetLeftState(out var leftState) && (leftState.MovedMagnitude > 1f || leftState.AnyButtonDown))
            {
                _leftActivityGlow = 1f;
            }
            if (MultiMouseInput.TryGetRightState(out var rightState) && (rightState.MovedMagnitude > 1f || rightState.AnyButtonDown))
            {
                _rightActivityGlow = 1f;
            }

            _leftActivityGlow = Mathf.Max(0f, _leftActivityGlow - Time.deltaTime * 4f);
            _rightActivityGlow = Mathf.Max(0f, _rightActivityGlow - Time.deltaTime * 4f);

            _leftActivityDot.color = Color.Lerp(new Color(BlueMouseColor.r, BlueMouseColor.g, BlueMouseColor.b, 0.25f), Color.white, _leftActivityGlow);
            _rightActivityDot.color = Color.Lerp(new Color(OrangeMouseColor.r, OrangeMouseColor.g, OrangeMouseColor.b, 0.25f), Color.white, _rightActivityGlow);

            _assignLeftDeviceText.text = MultiMouseInput.GetDeviceLabel(MultiMouseInput.LeftDeviceId);
            _assignRightDeviceText.text = MultiMouseInput.GetDeviceLabel(MultiMouseInput.RightDeviceId);
        }

        private void RefreshMouseAssignModalUI()
        {
            _assignLeftDeviceText.text = MultiMouseInput.GetDeviceLabel(MultiMouseInput.LeftDeviceId);
            _assignRightDeviceText.text = MultiMouseInput.GetDeviceLabel(MultiMouseInput.RightDeviceId);

            if (_modalPermBtnObj != null)
            {
                _modalPermBtnObj.SetActive(!MultiMouseInput.HasPermission);
            }

            if (_captureTarget == CaptureTarget.Left)
            {
                _assignCaptureHintText.text = "左手で使うマウスをクリック（または大きく動か）してください… (Escで取消)";
            }
            else if (_captureTarget == CaptureTarget.Right)
            {
                _assignCaptureHintText.text = "右手で使うマウスをクリック（または大きく動か）してください… (Escで取消)";
            }
            else
            {
                _assignCaptureHintText.text = $"検出マウス数: {MultiMouseInput.ConnectedCount}台  (動かすと横の丸が光ります)";
            }
        }

        private void UpdateNoteSpeedLabel()
        {
            if (_noteSpeedLabel == null) return;
            float baseTime = _rhythmController != null
                ? _rhythmController.GetBaseApproachTime(CurrentSong, _selectedDifficulty)
                : RhythmDifficultyInfo.GetDefaultApproachTime(_selectedDifficulty);
            float effTime = Mathf.Clamp(baseTime / Mathf.Clamp(_rhythmApproachSpeed, 0.5f, 2.5f), 0.25f, 2.6f);
            _noteSpeedLabel.text = $"輪が縮まる速さ: {_rhythmApproachSpeed:0.00}x  ({effTime:0.00}秒)";
        }

        // =========================================================
        // 4. PLAY SCREEN
        // =========================================================
        private void BuildPlayPanel()
        {
            _playPanel = CreatePanel("RhythmPlayPanel", _canvasRect);
            _rhythmController = new RhythmGameController(
                _canvasRect,
                _playPanel,
                _uiFont,
                _sfxSource,
                _musicSource,
                _crosshairSprite,
                _circleSprite,
                _popClip,
                _finishClip
            );
            _rhythmController.OnFinished += OnRhythmFinished;
        }

        // =========================================================
        // 5. RESULT SCREEN
        // =========================================================
        private void BuildResultPanel()
        {
            _resultPanel = CreatePanel("RhythmResultPanel", _canvasRect);

            var customResultBg = Resources.Load<Sprite>("Images/ResultBackground");
            _resultBgImage = CreateImage(
                "ResultBackground",
                _resultPanel.transform,
                customResultBg != null ? customResultBg : _softResultBgSprite,
                Color.white
            );
            StretchFull(_resultBgImage.rectTransform);
            _resultBgImage.raycastTarget = false;

            // Top-left compact song & difficulty badge
            var songBadge = CreateImage("ResultSongCard", _resultPanel.transform, _roundedRectSprite, new Color(0.16f, 0.08f, 0.28f, 0.72f));
            songBadge.type = Image.Type.Sliced;
            songBadge.rectTransform.anchoredPosition = new Vector2(-560f, 440f);
            songBadge.rectTransform.sizeDelta = new Vector2(680f, 98f);
            songBadge.raycastTarget = false;

            _resultDiffEmblem = CreateImage("ResultDiffEmblem", songBadge.transform, _diffEmblemSprites[0], Color.white);
            _resultDiffEmblem.rectTransform.anchoredPosition = new Vector2(-276f, 0f);
            _resultDiffEmblem.rectTransform.sizeDelta = new Vector2(66f, 66f);
            _resultDiffEmblem.raycastTarget = false;

            _resultSongTitleText = CreateText("ResultSongTitle", songBadge.transform, "RhythmSong", new Vector2(36f, 14f), new Vector2(530f, 46f), 32, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            _resultDiffLabelText = CreateText("ResultDiffLabel", songBadge.transform, "StarDust", new Vector2(36f, -24f), new Vector2(530f, 32f), 22, CyanArrowColor, FontStyle.Bold, TextAnchor.MiddleLeft);

            // Center-left circular Rank medallion (matching mockup "SS" badge)
            _resultRankCircle = CreateImage("RankCircle", _resultPanel.transform, _circleSprite, new Color(0.28f, 0.16f, 0.36f, 0.42f));
            _resultRankCircle.rectTransform.anchoredPosition = new Vector2(-135f, -35f);
            _resultRankCircle.rectTransform.sizeDelta = new Vector2(276f, 276f);
            _resultRankCircle.raycastTarget = false;

            var rankRing = CreateImage("RankRing", _resultRankCircle.transform, ProceduralSprites.CreateThinRingSprite(192), new Color(1f, 0.92f, 0.55f, 0.85f));
            rankRing.rectTransform.sizeDelta = new Vector2(264f, 264f);
            rankRing.raycastTarget = false;

            _resultRankText = CreateText(
                "RankText",
                _resultRankCircle.transform,
                "SS",
                Vector2.zero,
                new Vector2(260f, 200f),
                118,
                new Color32(255, 224, 92, 255),
                FontStyle.BoldAndItalic,
                TextAnchor.MiddleCenter
            );

            // Right-side judge breakdown board (matching mockup right side)
            var rightBoardSprite = ProceduralSprites.CreateTrapezoidSprite(
                740, 680,
                0.10f, 1.0f,
                0.0f, 1.0f,
                new Color(0.14f, 0.10f, 0.28f, 0.78f),
                new Color(0.22f, 0.16f, 0.42f, 0.82f),
                new Color(0.55f, 0.75f, 1.0f, 0.75f),
                0.015f
            );
            var rightBoard = CreateImage("ResultJudgeBoard", _resultPanel.transform, rightBoardSprite, Color.white);
            rightBoard.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            rightBoard.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            rightBoard.rectTransform.pivot = new Vector2(1f, 0.5f);
            rightBoard.rectTransform.anchoredPosition = new Vector2(0f, 36f);
            rightBoard.rectTransform.sizeDelta = new Vector2(740f, 650f);
            rightBoard.raycastTarget = false;

            _resultRateText = CreateText(
                "ResultRate",
                rightBoard.transform,
                "100.00%",
                new Vector2(-335f, 232f),
                new Vector2(560f, 92f),
                74,
                new Color32(140, 236, 255, 255),
                FontStyle.BoldAndItalic,
                TextAnchor.MiddleRight
            );

            _resultScoreComboText = CreateText(
                "ResultScoreCombo",
                rightBoard.transform,
                "SCORE  000,000    /    COMBO  0 / 0",
                new Vector2(-335f, 154f),
                new Vector2(580f, 40f),
                23,
                new Color(0.92f, 0.94f, 1f, 0.92f),
                FontStyle.Bold,
                TextAnchor.MiddleRight
            );

            var topDivider = CreateImage("TopDivider", rightBoard.transform, null, new Color(0.65f, 0.80f, 1f, 0.55f));
            topDivider.rectTransform.anchoredPosition = new Vector2(-335f, 122f);
            topDivider.rectTransform.sizeDelta = new Vector2(560f, 3f);
            topDivider.raycastTarget = false;

            _resultPerfectValueText = BuildJudgeRow(rightBoard.transform, "Perfect", new Color32(255, 236, 110, 255), 56f);
            _resultGreatValueText = BuildJudgeRow(rightBoard.transform, "Great", new Color32(130, 255, 155, 255), -36f);
            _resultGoodValueText = BuildJudgeRow(rightBoard.transform, "Good", new Color32(150, 210, 255, 255), -128f);
            _resultMissValueText = BuildJudgeRow(rightBoard.transform, "Miss", new Color32(255, 115, 140, 255), -220f);

            // Bottom-right terracotta trapezoid button "曲選択へ"
            var backTrapSprite = ProceduralSprites.CreateTrapezoidSprite(
                440, 112,
                0.14f, 1.0f,
                0.0f, 1.0f,
                new Color32(188, 72, 42, 255),
                new Color32(224, 96, 60, 255),
                new Color32(255, 164, 128, 255),
                0.05f
            );
            var backGo = new GameObject("BackToSongSelectBtn");
            backGo.transform.SetParent(_resultPanel.transform, false);
            var backRect = backGo.AddComponent<RectTransform>();
            backRect.anchorMin = new Vector2(1f, 0f);
            backRect.anchorMax = new Vector2(1f, 0f);
            backRect.pivot = new Vector2(1f, 0f);
            backRect.anchoredPosition = Vector2.zero;
            backRect.sizeDelta = new Vector2(440f, 112f);

            var backImg = backGo.AddComponent<Image>();
            backImg.sprite = backTrapSprite;
            _resultBackToSelectBtn = backGo.AddComponent<Button>();
            ApplyButtonColors(_resultBackToSelectBtn);

            var backTxt = CreateText("Label", backGo.transform, "曲選択へ", new Vector2(18f, 0f), new Vector2(380f, 90f), 38, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            backTxt.rectTransform.anchoredPosition = new Vector2(18f, 0f);

            _resultBackToSelectBtn.onClick.AddListener(() =>
            {
                PlayClickSfx();
                SetScreen(ScreenState.SongSelect);
            });
        }

        private Text BuildJudgeRow(Transform boardParent, string label, Color accent, float yPos)
        {
            CreateText(
                $"Label_{label}",
                boardParent,
                label,
                new Vector2(-470f, yPos),
                new Vector2(260f, 64f),
                40,
                accent,
                FontStyle.BoldAndItalic,
                TextAnchor.MiddleLeft
            );

            var valTxt = CreateText(
                $"Value_{label}",
                boardParent,
                "0",
                new Vector2(-190f, yPos),
                new Vector2(260f, 64f),
                44,
                Color.white,
                FontStyle.Bold,
                TextAnchor.MiddleRight
            );

            var line = CreateImage($"Line_{label}", boardParent, null, new Color(1f, 1f, 1f, 0.22f));
            line.rectTransform.anchoredPosition = new Vector2(-335f, yPos - 38f);
            line.rectTransform.sizeDelta = new Vector2(540f, 2f);
            line.raycastTarget = false;

            return valTxt;
        }

        private void OnRhythmFinished(RhythmResultData res)
        {
            var customBg = Resources.Load<Sprite>("Images/ResultBackground");
            if (customBg != null && _resultBgImage != null)
            {
                _resultBgImage.sprite = customBg;
            }

            if (_resultDiffEmblem != null) _resultDiffEmblem.sprite = _diffEmblemSprites[(int)res.Difficulty];
            if (_resultSongTitleText != null) _resultSongTitleText.text = res.SongTitle;
            if (_resultDiffLabelText != null)
            {
                _resultDiffLabelText.text = RhythmDifficultyInfo.GetDisplayName(res.Difficulty);
                _resultDiffLabelText.color = RhythmDifficultyInfo.GetAccentColor(res.Difficulty);
            }

            string rank = res.GetRank();
            if (_resultRankText != null)
            {
                _resultRankText.text = rank;
                _resultRankText.color = rank == "SS"
                    ? new Color32(255, 226, 88, 255)
                    : (rank == "S" ? new Color32(255, 168, 240, 255) : new Color32(145, 230, 255, 255));
            }

            if (_resultRateText != null) _resultRateText.text = $"{res.AchievementPercent:0.00}%";
            if (_resultScoreComboText != null) _resultScoreComboText.text = $"SCORE  {res.Score:N0}    /    MAX COMBO  {res.MaxCombo} / {res.TotalNotes}";

            if (_resultPerfectValueText != null) _resultPerfectValueText.text = res.PerfectCount.ToString();
            if (_resultGreatValueText != null) _resultGreatValueText.text = res.GreatCount.ToString();
            if (_resultGoodValueText != null) _resultGoodValueText.text = res.GoodCount.ToString();
            if (_resultMissValueText != null) _resultMissValueText.text = res.MissCount.ToString();

            SetScreen(ScreenState.Result);
        }

        // =========================================================
        // SCREEN STATE TRANSITION
        // =========================================================
        private void SetScreen(ScreenState next)
        {
            _screen = next;
            CloseModal();

            _titlePanel.SetActive(next == ScreenState.Title);
            _songSelectPanel.SetActive(next == ScreenState.SongSelect);
            _playPanel.SetActive(next == ScreenState.Playing);
            _resultPanel.SetActive(next == ScreenState.Result);

            if (next != ScreenState.Playing)
            {
                _rhythmController?.StopGame();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (next == ScreenState.Title)
            {
                _masterBgImage.color = TitleBgColor;
            }
            else if (next == ScreenState.SongSelect)
            {
                ReloadSongList();
                RefreshSongSelectVisuals(true);
            }
            else if (next == ScreenState.Playing)
            {
                _rhythmController?.StartGame(CurrentSong, _selectedDifficulty, _rhythmApproachSpeed);
            }
            else if (next == ScreenState.Result)
            {
                _resultUnlockTimer = 0.8f;
                if (_resultBackToSelectBtn != null) _resultBackToSelectBtn.interactable = false;
            }
        }

        private void PlayClickSfx()
        {
            if (_popClip != null && _sfxSource != null)
            {
                _sfxSource.pitch = 1.08f;
                _sfxSource.PlayOneShot(_popClip, 0.7f);
            }
        }

        // =========================================================
        // UI HELPERS
        // =========================================================
        private GameObject CreatePermissionWarningBox(Transform parent, Vector2 pos)
        {
            var box = new GameObject("PermissionWarning");
            box.transform.SetParent(parent, false);
            var warnRect = box.AddComponent<RectTransform>();
            warnRect.anchoredPosition = pos;
            warnRect.sizeDelta = new Vector2(1060f, 102f);

            var warnBg = box.AddComponent<Image>();
            warnBg.sprite = _roundedRectSprite;
            warnBg.type = Image.Type.Sliced;
            warnBg.color = new Color32(95, 24, 28, 235);

            CreateText(
                "WarnLabel",
                box.transform,
                "Macの「入力監視」権限が未許可です。システム設定 → プライバシーとセキュリティ → 入力監視 で許可して再起動してください。",
                new Vector2(-115f, 0f),
                new Vector2(760f, 84f),
                20,
                new Color32(255, 224, 178, 255),
                FontStyle.Bold,
                TextAnchor.MiddleLeft
            );

            var reqBtn = CreateStyledButton(
                "RequestPermBtn",
                box.transform,
                "権限をリクエスト",
                new Vector2(395f, 0f),
                new Vector2(220f, 58f),
                YellowButtonColor,
                DarkTextColor,
                21
            );
            reqBtn.onClick.AddListener(() =>
            {
                MultiMouseInput.RequestPermission();
                MultiMouseInput.Initialize();
            });

            return box;
        }

        private static GameObject CreatePanel(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            StretchFull(rect);
            return go;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private Text CreateText(
            string name,
            Transform parent,
            string content,
            Vector2 pos,
            Vector2 size,
            int fontSize,
            Color color,
            FontStyle style,
            TextAnchor alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static void ApplyButtonColors(Button btn)
        {
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.78f);
            btn.colors = colors;
        }

        private static Button CreateIconButton(
            string name,
            Transform parent,
            Sprite sprite,
            Vector2 pos,
            Vector2 size,
            Color tint,
            float rotationZ)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.Euler(0f, 0f, rotationZ);

            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint;

            var btn = go.AddComponent<Button>();
            ApplyButtonColors(btn);
            return btn;
        }

        private Button CreateSpriteButton(
            string name,
            Transform parent,
            Sprite sprite,
            string label,
            Vector2 pos,
            Vector2 size,
            int fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;

            var btn = go.AddComponent<Button>();
            ApplyButtonColors(btn);

            var txt = CreateText("Label", go.transform, label, Vector2.zero, size, fontSize, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchFull(txt.rectTransform);
            return btn;
        }

        private Button CreateStyledButton(
            string name,
            Transform parent,
            string label,
            Vector2 pos,
            Vector2 size,
            Color bgColor,
            Color textColor,
            int fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = _roundedRectSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.AddComponent<Button>();
            ApplyButtonColors(btn);

            var txt = CreateText("Label", go.transform, label, Vector2.zero, size, fontSize, textColor, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchFull(txt.rectTransform);
            return btn;
        }

        private Slider CreateSlider(Transform parent, Vector2 pos, Vector2 size, float minVal, float maxVal, float initialVal, Color fillColor)
        {
            var root = new GameObject("Slider");
            root.transform.SetParent(parent, false);
            var rootRect = root.AddComponent<RectTransform>();
            rootRect.anchoredPosition = pos;
            rootRect.sizeDelta = size;

            var slider = root.AddComponent<Slider>();
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.value = initialVal;

            var bg = CreateImage("Background", root.transform, _roundedRectSprite, new Color32(64, 42, 102, 255));
            bg.type = Image.Type.Sliced;
            bg.rectTransform.anchorMin = new Vector2(0f, 0.30f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.70f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(root.transform, false);
            var fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.30f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.70f);
            fillAreaRect.offsetMin = Vector2.zero;
            fillAreaRect.offsetMax = Vector2.zero;

            var fill = CreateImage("Fill", fillArea.transform, _roundedRectSprite, fillColor);
            fill.type = Image.Type.Sliced;
            StretchFull(fill.rectTransform);
            slider.fillRect = fill.rectTransform;

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(root.transform, false);
            var handleAreaRect = handleArea.AddComponent<RectTransform>();
            StretchFull(handleAreaRect);

            var handle = CreateImage("Handle", handleArea.transform, _circleSprite, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(32f, 32f);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            return slider;
        }
    }
}
