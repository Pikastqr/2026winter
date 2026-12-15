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

        private enum TransitionPhase
        {
            None,
            Closing,
            Holding,
            Opening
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
        private const float TransitionSlideDuration = 0.30f;
        private const float TransitionHoldDuration = 1.0f;

        private const string LeftSensKey = "DM_LeftSens";
        private const string RightSensKey = "DM_RightSens";
        private const string RhythmSpeedKey = "DM_RhythmSpeed";
        private const string LastDiffKey = "DM_LastDifficulty";
        private const string LastSongIdKey = "DM_LastSongId";

        // Shared UI colors
        private static readonly Color TitleBgColor = new Color32(0, 0, 0, 255);
        private static readonly Color CyanArrowColor = new Color32(0, 240, 255, 255);
        private static readonly Color YellowArrowColor = new Color32(255, 255, 0, 255);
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
        private Font _resultFont;
        private Font _quanticoBoldFont;
        private Sprite _crosshairSprite;
        private Sprite _roundedRectSprite;
        private Sprite _circleSprite;
        private Sprite _solidTriSprite;
        private Sprite _roundedTriSprite;
        private Sprite _bottomRoundedRectSprite;
        private Sprite _octagramFrameSprite;
        private Sprite _diamondSprite;
        private Sprite _hexButtonSprite;
        private Sprite _softResultBgSprite;
        private Sprite _resultBgSprite;
        private Sprite _judgePerfectSprite;
        private Sprite _judgeGreatSprite;
        private Sprite _judgeGoodSprite;
        private Sprite _judgeMissSprite;
        private readonly Dictionary<string, Sprite> _rankSprites = new Dictionary<string, Sprite>();
        private Sprite _titleLogoSprite;
        private Sprite _titleDoubleClickSprite;
        private Sprite _leftTriSprite;
        private Sprite _rightTriSprite;
        private readonly Sprite[] _diffEmblemSprites = new Sprite[RhythmDifficultyInfo.Count];
        private readonly Dictionary<string, Sprite> _jacketCache = new Dictionary<string, Sprite>();

        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private AudioClip _popClip;
        private AudioClip _finishClip;

        private RectTransform _canvasRect;
        private RectTransform _viewportRect;
        private Image _masterBgImage;

        // Panels
        private GameObject _titlePanel;
        private GameObject _songSelectPanel;
        private GameObject _playPanel;
        private GameObject _resultPanel;
        private GameObject _transitionPanel;
        private GameObject _modalOverlayPanel;

        // Title UI
        private Image _titleDoubleClickImage;
        private bool _titleBlinkActive;
        private float _titleBlinkTimer;
        private const float TitleBlinkCycleDur = 0.18f;
        private const int TitleBlinkCount = 2;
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
        private Image _selectBannerImg;
        private Text _diffNameText;
        private Outline _diffNameOutlineOuter;
        private Outline _diffNameOutlineInner;
        private Image _diffBoxBg;

        // Transition Overlay UI
        private RectTransform _transitionLeftRect;
        private RectTransform _transitionRightRect;
        private Image _transitionLeftImg;
        private Image _transitionRightImg;
        private Image _loadingDiffBadge;
        private Image _loadingStarFrame;
        private Image _loadingJacketArt;
        private TransitionPhase _transitionPhase = TransitionPhase.None;
        private ScreenState _transitionTargetScreen = ScreenState.Playing;
        private float _transitionTimer;

        private RectTransform _centerJacketRoot;
        private Image _centerStarFrame;
        private Image _centerJacketArt;
        private Image _leftStarFrame;
        private Image _leftJacketArt;
        private Image _rightStarFrame;
        private Image _rightJacketArt;
        private Text _selectedSongTitleText;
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

        // Shared animated border UI
        private GameObject _sharedBorderRoot;
        private RectTransform _sharedBorderGradRect;
        private float _borderGradAngle;

        // Result UI
        private Image _resultBgImage;
        private Image _resultJacketStarFrame;
        private Image _resultJacketArt;
        private Image _resultDiffEmblem;
        private Image _resultRankImage;
        private Text _resultRateText;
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
                cam.backgroundColor = Color.black;
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            _uiFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Yu Gothic UI", "Yu Gothic", "Meiryo", "MS Gothic", "Segoe UI", "Arial" },
                64
            );
            _resultFont = Resources.Load<Font>("Fonts/Quantico-BoldItalic")
                ?? Resources.Load<Font>("Fonts/Quantico-Bold")
                ?? _uiFont;
            _quanticoBoldFont = Resources.Load<Font>("Fonts/Quantico-Bold")
                ?? _resultFont
                ?? _uiFont;

            _crosshairSprite = ProceduralSprites.CreateCrosshairSprite(256);
            _roundedRectSprite = ProceduralSprites.CreateRoundedRectSprite(192, 36);
            _circleSprite = ProceduralSprites.CreateCircleSprite(256);
            _solidTriSprite = ProceduralSprites.CreateTriangleSprite(192);
            _roundedTriSprite = ProceduralSprites.CreateRoundedTriangleSprite(320, 0.06f);
            _bottomRoundedRectSprite = ProceduralSprites.CreateBottomRoundedRectSprite(880, 380, 52f);
            _octagramFrameSprite = ProceduralSprites.CreateOctagramFrameSprite(1024);
            _diamondSprite = ProceduralSprites.CreateDiamondSprite(512);
            _hexButtonSprite = ProceduralSprites.CreateBorderedHexagonSprite(1000, 640, 28f);
            _softResultBgSprite = ProceduralSprites.CreateSoftResultBgSprite(960, 540);
            _resultBgSprite = LoadSpriteFromResources("UI/ResultBackground");
            _judgePerfectSprite = LoadSpriteFromResources("UI/Judge_Perfect");
            _judgeGreatSprite = LoadSpriteFromResources("UI/Judge_Great");
            _judgeGoodSprite = LoadSpriteFromResources("UI/Judge_Good");
            _judgeMissSprite = LoadSpriteFromResources("UI/Judge_Miss");
            LoadRankSprites();
            _titleLogoSprite = LoadSpriteFromResources("UI/Title_Logo");
            _titleDoubleClickSprite = LoadSpriteFromResources("UI/Title_DoubleClick");
            _leftTriSprite = ProceduralSprites.CreateDiagonalTriangleSprite(1280, 720, true);
            _rightTriSprite = ProceduralSprites.CreateDiagonalTriangleSprite(1280, 720, false);

            for (int i = 0; i < RhythmDifficultyInfo.Count; i++)
            {
                var diff = (RhythmDifficulty)i;
                _diffEmblemSprites[i] = LoadSpriteFromResources($"UI/Diff_{RhythmDifficultyInfo.GetFileKey(diff)}")
                    ?? ProceduralSprites.CreateDifficultyEmblemSprite(diff, 256);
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
            _selectedDifficulty = RhythmDifficulty.Stardust;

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
                    new SongMetadata { id = "pikaMusic", title = "pikaMusic", audioFile = "pikaMusic.wav", bpm = 136.0f, beatOffset = 0.0f, duration = 105.509f, jacketColorA = "#5AB2FF", jacketColorB = "#1CF200" }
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

            if (_transitionPhase != TransitionPhase.None)
            {
                UpdatePlayTransition();
            }

            if (_sharedBorderRoot != null && _sharedBorderRoot.activeSelf && _sharedBorderGradRect != null)
            {
                _borderGradAngle = (_borderGradAngle + Time.unscaledDeltaTime * 36f) % 360f;
                _sharedBorderGradRect.localRotation = Quaternion.Euler(0f, 0f, -_borderGradAngle);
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

            if (_transitionPhase == TransitionPhase.Closing || _transitionPhase == TransitionPhase.Holding)
            {
                _transitionPhase = TransitionPhase.None;
                if (_transitionPanel != null) _transitionPanel.SetActive(false);
                if (_transitionTargetScreen == ScreenState.Result || _transitionTargetScreen == ScreenState.SongSelect)
                {
                    SetScreen(_transitionTargetScreen);
                }
                return;
            }

            if (_screen == ScreenState.Playing)
            {
                SetScreen(ScreenState.SongSelect);
            }
            else if (_screen == ScreenState.Result)
            {
                if (_transitionPhase == TransitionPhase.None)
                {
                    StartScreenTransition(ScreenState.SongSelect, CurrentSong, _selectedDifficulty);
                }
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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            canvasGo.AddComponent<GraphicRaycaster>();
            _canvasRect = canvasGo.GetComponent<RectTransform>();

            var letterboxBg = CreateImage("LetterboxBg", _canvasRect, null, Color.black);
            StretchFull(letterboxBg.rectTransform);
            letterboxBg.raycastTarget = false;

            var viewportGo = new GameObject("Viewport16x9");
            viewportGo.transform.SetParent(_canvasRect, false);
            _viewportRect = viewportGo.AddComponent<RectTransform>();
            StretchFull(_viewportRect);
            var fitter = viewportGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;
            viewportGo.AddComponent<RectMask2D>();

            _masterBgImage = CreateImage("MasterBackground", _viewportRect, null, TitleBgColor);
            StretchFull(_masterBgImage.rectTransform);
            _masterBgImage.raycastTarget = false;

            BuildTitlePanel();
            BuildSongSelectPanel();
            BuildPlayPanel();
            BuildResultPanel();
            BuildSharedAnimatedBorder();
            BuildTransitionPanel();
            BuildModals();
        }

        // =========================================================
        // 1. TITLE SCREEN
        // =========================================================
        private void BuildTitlePanel()
        {
            _titlePanel = CreatePanel("TitlePanel", _viewportRect);

            var bg = CreateImage("TitleBg", _titlePanel.transform, null, TitleBgColor);
            StretchFull(bg.rectTransform);
            bg.raycastTarget = false;

            var titleLogoImg = CreateImage("TitleLogo", _titlePanel.transform, _titleLogoSprite, Color.white);
            titleLogoImg.rectTransform.anchoredPosition = new Vector2(0f, 158f);
            float logoW = 555f;
            float logoH = _titleLogoSprite != null
                ? logoW * (_titleLogoSprite.rect.height / Mathf.Max(1f, _titleLogoSprite.rect.width))
                : 199f;
            titleLogoImg.rectTransform.sizeDelta = new Vector2(logoW, logoH);
            titleLogoImg.preserveAspect = true;
            titleLogoImg.raycastTarget = false;

            _titleDoubleClickImage = CreateImage("DoubleClickToStart", _titlePanel.transform, _titleDoubleClickSprite, Color.white);
            _titleDoubleClickImage.rectTransform.anchoredPosition = new Vector2(0f, -313f);
            float dcW = 500f;
            float dcH = _titleDoubleClickSprite != null
                ? dcW * (_titleDoubleClickSprite.rect.height / Mathf.Max(1f, _titleDoubleClickSprite.rect.width))
                : 39f;
            _titleDoubleClickImage.rectTransform.sizeDelta = new Vector2(dcW, dcH);
            _titleDoubleClickImage.preserveAspect = true;
            _titleDoubleClickImage.raycastTarget = true;
            var startFallbackBtn = _titleDoubleClickImage.gameObject.AddComponent<Button>();
            startFallbackBtn.transition = Selectable.Transition.None;
            startFallbackBtn.onClick.AddListener(() =>
            {
                if (MultiMouseInput.ConnectedCount < 2)
                {
                    ProceedFromTitle();
                }
            });

            var titleMouseBtn = CreateStyledButton(
                "TitleMouseSettingsBtn",
                _titlePanel.transform,
                "マウス設定",
                new Vector2(815f, -475f),
                new Vector2(170f, 44f),
                new Color32(48, 48, 56, 180),
                new Color(1f, 1f, 1f, 0.85f),
                20
            );
            titleMouseBtn.onClick.AddListener(() => OpenModal(ModalType.MouseAssign));

            _titleHintStatusText = CreateText(
                "TitleMouseStatus",
                _titlePanel.transform,
                "",
                new Vector2(0f, -482f),
                new Vector2(1240f, 36f),
                18,
                new Color(1f, 1f, 1f, 0.42f),
                FontStyle.Normal,
                TextAnchor.MiddleCenter
            );

            _titlePermWarningBox = CreatePermissionWarningBox(_titlePanel.transform, new Vector2(0f, -405f));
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

            // Do not trigger simultaneous start while a settings modal or transition is active
            if (_modal != ModalType.None || _transitionPhase != TransitionPhase.None)
            {
                return;
            }

            if (_titleBlinkActive)
            {
                _titleBlinkTimer += Time.unscaledDeltaTime;
                float totalDur = TitleBlinkCycleDur * TitleBlinkCount;
                if (_titleBlinkTimer < totalDur)
                {
                    float phase = (_titleBlinkTimer % TitleBlinkCycleDur) / TitleBlinkCycleDur;
                    if (_titleDoubleClickImage != null)
                    {
                        _titleDoubleClickImage.color = new Color(1f, 1f, 1f, phase < 0.5f ? 0.05f : 1f);
                    }
                }
                else
                {
                    _titleBlinkActive = false;
                    if (_titleDoubleClickImage != null) _titleDoubleClickImage.color = Color.white;
                    StartScreenTransition(ScreenState.SongSelect, CurrentSong, _selectedDifficulty);
                }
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
            if (_titleBlinkActive || _transitionPhase != TransitionPhase.None) return;
            _lastTitleLeftClickTime = -10f;
            _lastTitleRightClickTime = -10f;
            PlayClickSfx();
            _titleBlinkActive = true;
            _titleBlinkTimer = 0f;
        }

        // =========================================================
        // 2. SONG SELECT SCREEN
        // =========================================================
        private void BuildSongSelectPanel()
        {
            _songSelectPanel = CreatePanel("SongSelectPanel", _viewportRect);

            _selectBgImage = CreateImage("SelectBg", _songSelectPanel.transform, null, _currentSelectBgColor);
            StretchFull(_selectBgImage.rectTransform);
            _selectBgImage.raycastTarget = false;

            // Top-left inverted trapezoid banner "曲選択画面"
            var bannerSprite = ProceduralSprites.CreateBorderedParallelogramSprite(
                1060, 232,
                0.0f, 1.0f,
                0.06f, 0.86f,
                0f,
                Color.white,
                Color.clear
            );
            _selectBannerImg = CreateImage("TopLeftBanner", _songSelectPanel.transform, bannerSprite, RhythmDifficultyInfo.GetSelectDarkPanelColor(_selectedDifficulty));
            _selectBannerImg.rectTransform.anchorMin = new Vector2(0f, 1f);
            _selectBannerImg.rectTransform.anchorMax = new Vector2(0f, 1f);
            _selectBannerImg.rectTransform.pivot = new Vector2(0f, 1f);
            _selectBannerImg.rectTransform.anchoredPosition = Vector2.zero;
            _selectBannerImg.rectTransform.sizeDelta = new Vector2(530f, 116f);
            _selectBannerImg.raycastTarget = false;

            CreateText(
                "BannerLabel",
                _selectBannerImg.transform,
                "曲選択画面",
                new Vector2(-18f, 0f),
                new Vector2(460f, 100f),
                54,
                Color.white,
                FontStyle.Bold,
                TextAnchor.MiddleCenter
            );

            // Top-center Difficulty Selector: ◀ [ Difficulty Box ] ▶
            var diffPrevBtn = CreateIconButton(
                "DiffPrevBtn",
                _songSelectPanel.transform,
                _roundedTriSprite,
                new Vector2(-305f, 446f),
                new Vector2(108f, 108f),
                CyanArrowColor,
                180f
            );
            diffPrevBtn.onClick.AddListener(() => CycleDifficulty(-1));

            var diffBoxGo = new GameObject("DifficultyBox");
            diffBoxGo.transform.SetParent(_songSelectPanel.transform, false);
            var diffBoxRect = diffBoxGo.AddComponent<RectTransform>();
            diffBoxRect.anchorMin = new Vector2(0.5f, 1f);
            diffBoxRect.anchorMax = new Vector2(0.5f, 1f);
            diffBoxRect.pivot = new Vector2(0.5f, 1f);
            diffBoxRect.anchoredPosition = Vector2.zero;
            diffBoxRect.sizeDelta = new Vector2(430f, 186f);
            _diffBoxBg = diffBoxGo.AddComponent<Image>();
            _diffBoxBg.sprite = _bottomRoundedRectSprite;
            _diffBoxBg.color = RhythmDifficultyInfo.GetSelectDarkPanelColor(_selectedDifficulty);
            _diffBoxBg.raycastTarget = false;

            _diffNameText = CreateText(
                "DiffName",
                diffBoxGo.transform,
                "Nova",
                new Vector2(0f, 4f),
                new Vector2(410f, 160f),
                110,
                Color.white,
                FontStyle.Normal,
                TextAnchor.MiddleCenter
            );
            _diffNameText.font = _quanticoBoldFont;
            _diffNameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Color diffOutlineCol = RhythmDifficultyInfo.GetInnerBadgeColor(_selectedDifficulty);
            _diffNameOutlineOuter = _diffNameText.gameObject.AddComponent<Outline>();
            _diffNameOutlineOuter.effectColor = diffOutlineCol;
            _diffNameOutlineOuter.effectDistance = new Vector2(12f, -12f);
            _diffNameOutlineOuter.useGraphicAlpha = true;

            _diffNameOutlineInner = _diffNameText.gameObject.AddComponent<Outline>();
            _diffNameOutlineInner.effectColor = diffOutlineCol;
            _diffNameOutlineInner.effectDistance = new Vector2(6f, -6f);
            _diffNameOutlineInner.useGraphicAlpha = true;

            var diffNextBtn = CreateIconButton(
                "DiffNextBtn",
                _songSelectPanel.transform,
                _roundedTriSprite,
                new Vector2(305f, 446f),
                new Vector2(108f, 108f),
                YellowArrowColor,
                0f
            );
            diffNextBtn.onClick.AddListener(() => CycleDifficulty(1));

            // Song title & BPM info between top difficulty box and center octagram jacket
            _selectedSongTitleText = CreateText(
                "SelectedSongTitle",
                _songSelectPanel.transform,
                "pikaMusic   —   BPM 136  (0 Notes)",
                new Vector2(0f, 322f),
                new Vector2(960f, 44f),
                26,
                Color.white,
                FontStyle.Bold,
                TextAnchor.MiddleCenter
            );
            var titleShadow = _selectedSongTitleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            titleShadow.effectDistance = new Vector2(8f, -8f);

            // Center Song Carousel: ◀ [PrevJacket] [CenterJacket] [NextJacket] ▶
            var songPrevArrow = CreateIconButton(
                "SongPrevArrow",
                _songSelectPanel.transform,
                _roundedTriSprite,
                new Vector2(-715f, 42f),
                new Vector2(148f, 148f),
                CyanArrowColor,
                180f
            );
            songPrevArrow.onClick.AddListener(() => CycleSong(-1));

            var songNextArrow = CreateIconButton(
                "SongNextArrow",
                _songSelectPanel.transform,
                _roundedTriSprite,
                new Vector2(715f, 42f),
                new Vector2(148f, 148f),
                YellowArrowColor,
                0f
            );
            songNextArrow.onClick.AddListener(() => CycleSong(1));

            // Side jackets (prev / next)
            var leftCard = BuildJacketDisplay("PrevSongJacket", _songSelectPanel.transform, new Vector2(-415f, 42f), 296f, 242f, out _leftStarFrame, out _leftJacketArt);
            EnableAlphaHitTest(_leftStarFrame);
            var leftCardBtn = leftCard.gameObject.AddComponent<Button>();
            leftCardBtn.targetGraphic = _leftStarFrame;
            leftCardBtn.onClick.AddListener(() => CycleSong(-1));

            var rightCard = BuildJacketDisplay("NextSongJacket", _songSelectPanel.transform, new Vector2(415f, 42f), 296f, 242f, out _rightStarFrame, out _rightJacketArt);
            EnableAlphaHitTest(_rightStarFrame);
            var rightCardBtn = rightCard.gameObject.AddComponent<Button>();
            rightCardBtn.targetGraphic = _rightStarFrame;
            rightCardBtn.onClick.AddListener(() => CycleSong(1));

            // Center main jacket
            _centerJacketRoot = BuildJacketDisplay("CenterSongJacket", _songSelectPanel.transform, new Vector2(0f, 42f), 500f, 408f, out _centerStarFrame, out _centerJacketArt);

            // Bottom 4 blue slanted setting buttons (created before hexagon so hexagon layers in front)
            Color tabFill = new Color32(0, 136, 255, 255);
            Color tabBorder = new Color32(0, 43, 92, 255);

            var leftSlantSprite = ProceduralSprites.CreateBorderedParallelogramSprite(820, 320, 0.0f, 0.82f, 0.18f, 1.0f, 22f, tabFill, tabBorder);
            var rightSlantSprite = ProceduralSprites.CreateBorderedParallelogramSprite(820, 320, 0.18f, 1.0f, 0.0f, 0.82f, 22f, tabFill, tabBorder);

            var mouseRecogBtn = CreateSpriteButton("MouseRecogTabBtn", _songSelectPanel.transform, leftSlantSprite, "マウス認識", new Vector2(-740f, -460f), new Vector2(410f, 160f), 40);
            mouseRecogBtn.onClick.AddListener(() => OpenModal(ModalType.MouseAssign));

            var sensTabBtn = CreateSpriteButton("SensitivityTabBtn", _songSelectPanel.transform, leftSlantSprite, "感度設定", new Vector2(-365f, -460f), new Vector2(410f, 160f), 40);
            sensTabBtn.onClick.AddListener(() => OpenModal(ModalType.Sensitivity));

            var speedTabBtn = CreateSpriteButton("NoteSpeedTabBtn", _songSelectPanel.transform, rightSlantSprite, "ノーツ速度", new Vector2(365f, -460f), new Vector2(410f, 160f), 40);
            speedTabBtn.onClick.AddListener(() => OpenModal(ModalType.NoteSpeed));

            var volTabBtn = CreateSpriteButton("VolumeTabBtn", _songSelectPanel.transform, rightSlantSprite, "音量設定", new Vector2(740f, -460f), new Vector2(410f, 160f), 40);
            // Per user request: pressing Volume Settings does nothing ("音量設定は押しても何も起きなくてOK")
            volTabBtn.onClick.AddListener(() => { });

            // Center hexagon Start button overlapping the bottom bar
            var startHexBtn = CreateSpriteButton("HexStartBtn", _songSelectPanel.transform, _hexButtonSprite, "スタート", new Vector2(0f, -380f), new Vector2(500f, 320f), 88);
            startHexBtn.onClick.AddListener(() =>
            {
                PlayClickSfx();
                StartPlayTransition();
            });

            _selectPermWarningBox = CreatePermissionWarningBox(_songSelectPanel.transform, new Vector2(0f, -225f));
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

            starFrameImg = CreateImage("StarburstFrame", rootGo.transform, _octagramFrameSprite, Color.white);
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

            var backingImg = CreateImage("JacketBacking", maskGo.transform, null, new Color32(0, 24, 104, 255));
            backingImg.rectTransform.sizeDelta = new Vector2(diamondSize, diamondSize);
            backingImg.raycastTarget = false;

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
            Color darkPanel = RhythmDifficultyInfo.GetSelectDarkPanelColor(_selectedDifficulty);
            Color outlineCol = RhythmDifficultyInfo.GetInnerBadgeColor(_selectedDifficulty);

            _targetSelectBgColor = RhythmDifficultyInfo.GetSelectBgColor(_selectedDifficulty);
            if (instantBg)
            {
                _currentSelectBgColor = _targetSelectBgColor;
                if (_selectBgImage != null) _selectBgImage.color = _currentSelectBgColor;
                if (_masterBgImage != null) _masterBgImage.color = _currentSelectBgColor;
            }

            if (_selectBannerImg != null) _selectBannerImg.color = darkPanel;
            if (_diffBoxBg != null) _diffBoxBg.color = darkPanel;
            if (_diffNameText != null) _diffNameText.text = RhythmDifficultyInfo.GetDisplayName(_selectedDifficulty);
            if (_diffNameOutlineOuter != null) _diffNameOutlineOuter.effectColor = outlineCol;
            if (_diffNameOutlineInner != null) _diffNameOutlineInner.effectColor = outlineCol;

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
                string title = !string.IsNullOrEmpty(curSong.title) ? curSong.title : curSong.id;

                if (_selectedSongTitleText != null)
                {
                    _selectedSongTitleText.text = $"{title}   —   BPM {bpm:0.#}  ({noteCount} Notes)";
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

            var generated = ProceduralSprites.CreateDefaultJacketSprite(colA, colB, 512);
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
            _modalOverlayPanel = CreatePanel("ModalOverlayPanel", _viewportRect);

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
            _playPanel = CreatePanel("RhythmPlayPanel", _viewportRect);
            _rhythmController = new RhythmGameController(
                _viewportRect,
                _playPanel,
                _uiFont,
                _sfxSource,
                _musicSource,
                _crosshairSprite,
                _circleSprite,
                _popClip,
                _finishClip,
                _quanticoBoldFont
            );
            _rhythmController.OnFinished += OnRhythmFinished;
        }

        // =========================================================
        // 5. RESULT SCREEN
        // =========================================================
        private void BuildResultPanel()
        {
            _resultPanel = CreatePanel("RhythmResultPanel", _viewportRect);

            _resultBgImage = CreateImage(
                "ResultBackground",
                _resultPanel.transform,
                _resultBgSprite != null ? _resultBgSprite : _softResultBgSprite,
                Color.white
            );
            StretchFull(_resultBgImage.rectTransform);
            _resultBgImage.raycastTarget = false;

            // Left side: Song Jacket + Difficulty Icon at bottom-right of jacket
            BuildJacketDisplay(
                "ResultJacket",
                _resultPanel.transform,
                new Vector2(-522f, 9f),
                660f,
                538f,
                out _resultJacketStarFrame,
                out _resultJacketArt
            );

            _resultDiffEmblem = CreateImage("ResultDiffEmblem", _resultPanel.transform, _diffEmblemSprites[0], Color.white);
            _resultDiffEmblem.rectTransform.anchoredPosition = new Vector2(-178f, -172f);
            _resultDiffEmblem.rectTransform.sizeDelta = new Vector2(290f, 290f);
            _resultDiffEmblem.preserveAspect = true;
            _resultDiffEmblem.raycastTarget = false;

            // Right side: Rank emblem inside crown diamond
            _rankSprites.TryGetValue("X", out var initialRankSprite);
            _resultRankImage = CreateImage("ResultRankImage", _resultPanel.transform, initialRankSprite, Color.white);
            _resultRankImage.rectTransform.anchoredPosition = new Vector2(480f, 294f);
            _resultRankImage.rectTransform.sizeDelta = new Vector2(118f, 114f);
            _resultRankImage.preserveAspect = true;
            _resultRankImage.raycastTarget = false;

            // Percentage score inside rounded score box
            _resultRateText = CreateText(
                "ResultRate",
                _resultPanel.transform,
                "100.000%",
                new Vector2(476f, 81f),
                new Vector2(506f, 108f),
                92,
                Color.white,
                FontStyle.Normal,
                TextAnchor.MiddleRight
            );
            _resultRateText.font = _resultFont;
            _resultRateText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // 4 Judgement rows matching mockup positions and ResultBackground lines
            _resultPerfectValueText = BuildResultJudgeRow(_resultPanel.transform, "Perfect", _judgePerfectSprite, -45f, new Vector2(229f, 49f), -51f);
            _resultGreatValueText = BuildResultJudgeRow(_resultPanel.transform, "Great", _judgeGreatSprite, -119f, new Vector2(171f, 47f), -124f);
            _resultGoodValueText = BuildResultJudgeRow(_resultPanel.transform, "Good", _judgeGoodSprite, -193f, new Vector2(157f, 49f), -199f);
            _resultMissValueText = BuildResultJudgeRow(_resultPanel.transform, "Miss", _judgeMissSprite, -266f, new Vector2(144f, 49f), -272f);

            // Bottom-right rounded "menu" button
            var menuBtnSprite = ProceduralSprites.CreateBorderedRoundedRectSprite(
                555,
                126,
                26f,
                4.5f,
                new Color32(10, 0, 41, 255),
                new Color32(129, 129, 129, 255)
            );
            var backGo = new GameObject("BackToSongSelectBtn");
            backGo.transform.SetParent(_resultPanel.transform, false);
            var backRect = backGo.AddComponent<RectTransform>();
            backRect.anchoredPosition = new Vector2(666f, -462f);
            backRect.sizeDelta = new Vector2(555f, 126f);

            var backImg = backGo.AddComponent<Image>();
            backImg.sprite = menuBtnSprite;
            EnableAlphaHitTest(backImg);
            _resultBackToSelectBtn = backGo.AddComponent<Button>();
            ApplyButtonColors(_resultBackToSelectBtn);

            var backTxt = CreateText("Label", backGo.transform, "menu", Vector2.zero, new Vector2(555f, 126f), 84, Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            backTxt.font = _resultFont;

            _resultBackToSelectBtn.onClick.AddListener(() =>
            {
                if (_transitionPhase != TransitionPhase.None) return;
                PlayClickSfx();
                StartScreenTransition(ScreenState.SongSelect, CurrentSong, _selectedDifficulty);
            });
        }

        private void BuildSharedAnimatedBorder()
        {
            _sharedBorderRoot = new GameObject("AnimatedGradientBorder");
            _sharedBorderRoot.transform.SetParent(_viewportRect, false);
            var rootRect = _sharedBorderRoot.AddComponent<RectTransform>();
            StretchFull(rootRect);

            var maskImg = _sharedBorderRoot.AddComponent<Image>();
            maskImg.sprite = ProceduralSprites.CreateBorderMaskSprite(960, 540, 15);
            maskImg.raycastTarget = false;

            var mask = _sharedBorderRoot.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var gradSprite = ProceduralSprites.CreateHorizontalGradientSprite(
                256,
                4,
                new Color32(0, 240, 255, 255),
                new Color32(255, 0, 255, 255)
            );
            var gradImg = CreateImage("RotatingGradient", _sharedBorderRoot.transform, gradSprite, Color.white);
            gradImg.raycastTarget = false;
            _sharedBorderGradRect = gradImg.rectTransform;
            _sharedBorderGradRect.anchoredPosition = Vector2.zero;
            _sharedBorderGradRect.sizeDelta = new Vector2(2400f, 2400f);
        }

        private Text BuildResultJudgeRow(Transform parent, string labelName, Sprite labelSprite, float labelY, Vector2 labelSize, float valueY)
        {
            var labelImg = CreateImage($"Label_{labelName}", parent, labelSprite, Color.white);
            labelImg.rectTransform.pivot = new Vector2(0f, 0.5f);
            labelImg.rectTransform.anchoredPosition = new Vector2(208f, labelY);
            float w = labelSprite != null
                ? labelSize.y * (labelSprite.rect.width / Mathf.Max(1f, labelSprite.rect.height))
                : labelSize.x;
            labelImg.rectTransform.sizeDelta = new Vector2(w, labelSize.y);
            labelImg.preserveAspect = true;
            labelImg.raycastTarget = false;

            var valTxt = CreateText(
                $"Value_{labelName}",
                parent,
                "0",
                new Vector2(618f, valueY),
                new Vector2(260f, 54f),
                50,
                Color.white,
                FontStyle.Normal,
                TextAnchor.MiddleRight
            );
            valTxt.font = _resultFont;
            return valTxt;
        }

        private SongMetadata FindSongById(string songId)
        {
            if (_songs == null || string.IsNullOrEmpty(songId)) return null;
            for (int i = 0; i < _songs.Count; i++)
            {
                if (_songs[i].id == songId) return _songs[i];
            }
            return null;
        }

        private void OnRhythmFinished(RhythmResultData res)
        {
            if (_resultBgImage != null)
            {
                _resultBgImage.sprite = _resultBgSprite != null ? _resultBgSprite : _softResultBgSprite;
            }

            if (_resultJacketStarFrame != null)
            {
                _resultJacketStarFrame.color = RhythmDifficultyInfo.GetAccentColor(res.Difficulty);
            }
            if (_resultJacketArt != null)
            {
                _resultJacketArt.sprite = GetOrBuildJacketSprite(FindSongById(res.SongId) ?? CurrentSong);
            }
            if (_resultDiffEmblem != null)
            {
                _resultDiffEmblem.sprite = _diffEmblemSprites[(int)res.Difficulty];
            }

            string rankKey = res.GetRank();
            if (!_rankSprites.TryGetValue(rankKey, out Sprite rankSprite) || rankSprite == null)
            {
                _rankSprites.TryGetValue("C-", out rankSprite);
            }
            if (_resultRankImage != null)
            {
                _resultRankImage.sprite = rankSprite;
                _resultRankImage.enabled = rankSprite != null;
                if (rankSprite != null)
                {
                    float aspect = rankSprite.rect.width / Mathf.Max(1f, rankSprite.rect.height);
                    _resultRankImage.rectTransform.sizeDelta = aspect >= 1.15f
                        ? new Vector2(150f, 92f)
                        : new Vector2(118f, 114f);
                }
            }

            if (_resultRateText != null) _resultRateText.text = $"{res.AchievementPercent:0.000}%";

            if (_resultPerfectValueText != null) _resultPerfectValueText.text = res.PerfectCount.ToString();
            if (_resultGreatValueText != null) _resultGreatValueText.text = res.GreatCount.ToString();
            if (_resultGoodValueText != null) _resultGoodValueText.text = res.GoodCount.ToString();
            if (_resultMissValueText != null) _resultMissValueText.text = res.MissCount.ToString();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            StartScreenTransition(ScreenState.Result, FindSongById(res.SongId) ?? CurrentSong, res.Difficulty);
        }

        // =========================================================
        // 6. SLIDING TRIANGLE PLAY TRANSITION OVERLAY
        // =========================================================
        private void BuildTransitionPanel()
        {
            _transitionPanel = CreatePanel("TransitionPanel", _viewportRect);
            _transitionPanel.SetActive(false);

            var blocker = CreateImage("TransitionBlocker", _transitionPanel.transform, null, new Color(0f, 0f, 0f, 0f));
            StretchFull(blocker.rectTransform);
            blocker.raycastTarget = true;

            _transitionLeftImg = CreateImage("TransitionLeftTri", _transitionPanel.transform, _leftTriSprite, Color.white);
            _transitionLeftRect = _transitionLeftImg.rectTransform;
            _transitionLeftRect.anchorMin = new Vector2(0.5f, 0.5f);
            _transitionLeftRect.anchorMax = new Vector2(0.5f, 0.5f);
            _transitionLeftRect.pivot = new Vector2(0.5f, 0.5f);
            _transitionLeftRect.sizeDelta = new Vector2(RefWidth, RefHeight);
            _transitionLeftImg.raycastTarget = false;

            _transitionRightImg = CreateImage("TransitionRightTri", _transitionPanel.transform, _rightTriSprite, Color.white);
            _transitionRightRect = _transitionRightImg.rectTransform;
            _transitionRightRect.anchorMin = new Vector2(0.5f, 0.5f);
            _transitionRightRect.anchorMax = new Vector2(0.5f, 0.5f);
            _transitionRightRect.pivot = new Vector2(0.5f, 0.5f);
            _transitionRightRect.sizeDelta = new Vector2(RefWidth, RefHeight);
            _transitionRightImg.raycastTarget = false;

            _loadingDiffBadge = CreateImage("LoadingDiffBadge", _transitionRightRect, _diffEmblemSprites[0], Color.white);
            _loadingDiffBadge.rectTransform.anchoredPosition = new Vector2(245f, -330f);
            _loadingDiffBadge.rectTransform.sizeDelta = new Vector2(340f, 340f);
            _loadingDiffBadge.preserveAspect = true;
            _loadingDiffBadge.raycastTarget = false;

            BuildJacketDisplay("LoadingJacket", _transitionRightRect, new Vector2(680f, -250f), 500f, 408f, out _loadingStarFrame, out _loadingJacketArt);
        }

        private void StartPlayTransition()
        {
            StartScreenTransition(ScreenState.Playing, CurrentSong, _selectedDifficulty);
        }

        private void StartScreenTransition(ScreenState targetScreen, SongMetadata song, RhythmDifficulty difficulty)
        {
            if (_transitionPhase != TransitionPhase.None) return;

            _transitionTargetScreen = targetScreen;
            int diffIdx = (int)difficulty;
            if (_transitionLeftImg != null) _transitionLeftImg.color = RhythmDifficultyInfo.GetLoadingTopLeftColor(difficulty);
            if (_transitionRightImg != null) _transitionRightImg.color = RhythmDifficultyInfo.GetLoadingBottomRightColor(difficulty);
            if (_loadingDiffBadge != null) _loadingDiffBadge.sprite = _diffEmblemSprites[diffIdx];
            if (_loadingStarFrame != null) _loadingStarFrame.color = RhythmDifficultyInfo.GetAccentColor(difficulty);
            if (_loadingJacketArt != null) _loadingJacketArt.sprite = GetOrBuildJacketSprite(song);

            if (_transitionLeftRect != null) _transitionLeftRect.anchoredPosition = new Vector2(-RefWidth, 0f);
            if (_transitionRightRect != null) _transitionRightRect.anchoredPosition = new Vector2(RefWidth, 0f);

            if (_transitionPanel != null) _transitionPanel.SetActive(true);
            _transitionPhase = TransitionPhase.Closing;
            _transitionTimer = 0f;
        }

        private void UpdatePlayTransition()
        {
            _transitionTimer += Time.unscaledDeltaTime;

            if (_transitionPhase == TransitionPhase.Closing)
            {
                float t = Mathf.Clamp01(_transitionTimer / TransitionSlideDuration);
                float e = 1f - Mathf.Pow(1f - t, 3f);
                if (_transitionLeftRect != null) _transitionLeftRect.anchoredPosition = new Vector2(Mathf.Lerp(-RefWidth, 0f, e), 0f);
                if (_transitionRightRect != null) _transitionRightRect.anchoredPosition = new Vector2(Mathf.Lerp(RefWidth, 0f, e), 0f);

                if (t >= 1f)
                {
                    if (_transitionLeftRect != null) _transitionLeftRect.anchoredPosition = Vector2.zero;
                    if (_transitionRightRect != null) _transitionRightRect.anchoredPosition = Vector2.zero;
                    _transitionPhase = TransitionPhase.Holding;
                    _transitionTimer = 0f;
                }
            }
            else if (_transitionPhase == TransitionPhase.Holding)
            {
                if (_transitionTimer >= TransitionHoldDuration)
                {
                    SetScreen(_transitionTargetScreen);
                    _transitionPhase = TransitionPhase.Opening;
                    _transitionTimer = 0f;
                }
            }
            else if (_transitionPhase == TransitionPhase.Opening)
            {
                float t = Mathf.Clamp01(_transitionTimer / TransitionSlideDuration);
                float e = t * t * t;
                if (_transitionLeftRect != null) _transitionLeftRect.anchoredPosition = new Vector2(Mathf.Lerp(0f, -RefWidth, e), 0f);
                if (_transitionRightRect != null) _transitionRightRect.anchoredPosition = new Vector2(Mathf.Lerp(0f, RefWidth, e), 0f);

                if (t >= 1f)
                {
                    _transitionPhase = TransitionPhase.None;
                    if (_transitionPanel != null) _transitionPanel.SetActive(false);
                    if (_screen == ScreenState.Playing)
                    {
                        _rhythmController?.BeginCountdown();
                    }
                }
            }
        }

        // =========================================================
        // SCREEN STATE TRANSITION
        // =========================================================
        private void SetScreen(ScreenState next)
        {
            _screen = next;
            CloseModal();

            if (next != _transitionTargetScreen && _transitionPhase != TransitionPhase.None)
            {
                _transitionPhase = TransitionPhase.None;
                if (_transitionPanel != null) _transitionPanel.SetActive(false);
            }

            _titlePanel.SetActive(next == ScreenState.Title);
            _songSelectPanel.SetActive(next == ScreenState.SongSelect);
            _playPanel.SetActive(next == ScreenState.Playing);
            _resultPanel.SetActive(next == ScreenState.Result);
            if (_sharedBorderRoot != null)
            {
                _sharedBorderRoot.SetActive(next == ScreenState.Title || next == ScreenState.SongSelect || next == ScreenState.Result);
            }

            if (next != ScreenState.Playing)
            {
                _rhythmController?.StopGame();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (next == ScreenState.Title)
            {
                _masterBgImage.color = TitleBgColor;
                _titleBlinkActive = false;
                _titleBlinkTimer = 0f;
                if (_titleDoubleClickImage != null) _titleDoubleClickImage.color = Color.white;
            }
            else if (next == ScreenState.SongSelect)
            {
                ReloadSongList();
                RefreshSongSelectVisuals(true);
            }
            else if (next == ScreenState.Playing)
            {
                bool waitForTransition = _transitionPhase != TransitionPhase.None;
                _rhythmController?.StartGame(CurrentSong, _selectedDifficulty, _rhythmApproachSpeed, waitForTransition);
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

        private void LoadRankSprites()
        {
            _rankSprites.Clear();
            var map = new (string key, string path)[]
            {
                ("X", "UI/Rank_X"),
                ("S+", "UI/Rank_SPlus"),
                ("S", "UI/Rank_S"),
                ("A+", "UI/Rank_APlus"),
                ("A", "UI/Rank_A"),
                ("A-", "UI/Rank_AMinus"),
                ("B+", "UI/Rank_BPlus"),
                ("B", "UI/Rank_B"),
                ("B-", "UI/Rank_BMinus"),
                ("C+", "UI/Rank_CPlus"),
                ("C", "UI/Rank_C"),
                ("C-", "UI/Rank_CMinus"),
            };
            for (int i = 0; i < map.Length; i++)
            {
                _rankSprites[map[i].key] = LoadSpriteFromResources(map[i].path);
            }
        }

        private static Sprite LoadSpriteFromResources(string resourcePath)
        {
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite;

            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;
            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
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
            int ss = fontSize <= 48 ? 4 : 2;
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size * ss;
            rect.localScale = Vector3.one / ss;

            var txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize * ss;
            txt.color = color;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static void EnableAlphaHitTest(Image img, float threshold = 0.5f)
        {
            if (img != null && img.sprite != null && img.sprite.texture != null && img.sprite.texture.isReadable)
            {
                img.alphaHitTestMinimumThreshold = threshold;
            }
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
            EnableAlphaHitTest(img);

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
            EnableAlphaHitTest(img);

            var btn = go.AddComponent<Button>();
            ApplyButtonColors(btn);

            var txt = CreateText("Label", go.transform, label, Vector2.zero, size, fontSize, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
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
