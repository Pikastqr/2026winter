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
            Volume,
            Sensitivity,
            NoteSpeed,
            AimAssist
        }

        private enum CaptureTarget
        {
            None,
            Left,
            Right
        }

        private enum PreviewState
        {
            Stopped,
            DelayBeforeStart,
            WaitingForLoad,
            Playing,
            FadingOut
        }

        private const float RefWidth = 1920f;
        private const float RefHeight = 1080f;
        private const float TransitionSlideDuration = 0.30f;
        private const float TransitionHoldDuration = 1.0f;

        private const float PreviewMaxVolume = 0.85f;
        private const float PreviewSwitchSilence = 0.5f;
        private const float PreviewStopFadeDuration = 0.5f;
        private const float PreviewLoopFadeIn = 0.35f;
        private const float PreviewLoopFadeOut = 1.2f;

        private const string LeftSensKey = "DM_LeftSens";
        private const string RightSensKey = "DM_RightSens";
        private const string RhythmSpeedKey = "DM_RhythmSpeed";
        private const string TapAssistKey = "DM_TapAssist";
        private const string LongAssistKey = "DM_LongAssist";
        private const string BgmVolumeKey = "DM_BgmVolume";
        private const string SeVolumeKey = "DM_SeVolume";
        private const string LastDiffKey = "DM_LastDifficulty";
        private const string LastSongIdKey = "DM_LastSongId";

        private const float MinSensitivity = 0.2f;
        private const float MaxSensitivity = 3.0f;
        private const float MinApproachSpeed = 0.5f;
        private const float MaxApproachSpeed = 2.5f;

        private const int DefaultSensitivityLevel = 6;
        private const int DefaultNoteSpeedLevel = 3;
        private const int DefaultAssistLevel = 5;
        private const float DefaultVolumePercent = 100f;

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
        private static readonly Color MenuBlueCursorColor = new Color32(0, 128, 255, 255);
        private static readonly Color MenuOrangeCursorColor = new Color32(255, 166, 50, 255);
        private static readonly Color MenuCyanNoteColor = new Color32(0, 255, 242, 255);
        private static readonly Color MenuYellowNoteColor = new Color32(246, 255, 0, 255);

        private sealed class MenuBurstRing
        {
            public RectTransform Rect;
            public Image Image;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        private ScreenState _screen = ScreenState.Title;
        private ModalType _modal = ModalType.None;
        private CaptureTarget _captureTarget = CaptureTarget.None;
        private float _captureIgnoreTimer = 0f;

        private Font _uiFont;
        private bool _uiFontIsPreBold;
        private Font _resultFont;
        private Font _quanticoBoldFont;
        private Sprite _crosshairSprite;
        private Sprite _menuThinRingSprite;
        private Sprite _menuThinStarSprite;
        private GraphicRaycaster _canvasRaycaster;
        private BaseInputModule _eventSystemInputModule;
        private RectTransform _menuBurstLayer;
        private readonly List<MenuBurstRing> _menuBursts = new List<MenuBurstRing>(16);
        private Image _menuCursorImg;
        private RectTransform _menuCursorRect;
        private Color _menuCursorColor = MenuBlueCursorColor;
        private float _menuCursorPulse;
        private Vector2 _menuCursorPos;
        private bool _virtualMenuActive;
        private bool _virtualPrimaryDown;
        private bool _osRightVirtualPressing;
        private bool _pendingRelockOnRelease;
        private int _relockRetryFrames;
        private bool _editorExplicitEscUnlock;
        private bool _osCursorBlanked;
        private Texture2D _blankCursorTex;
        private PointerEventData _virtualPointerData;
        private readonly List<RaycastResult> _virtualRaycastResults = new List<RaycastResult>(16);
        private GameObject _virtualHoveredGo;
        private GameObject _virtualPressedGo;
        private GameObject _virtualClickGo;
        private GameObject _virtualDragGo;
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
        private Sprite _resultAllPerfectSprite;
        private Sprite _resultFullComboSprite;
        private Sprite _judgePerfectSprite;
        private Sprite _judgeGreatSprite;
        private Sprite _judgeGoodSprite;
        private Sprite _judgeMissSprite;
        private readonly Dictionary<string, Sprite> _rankSprites = new Dictionary<string, Sprite>();
        private Sprite _titleLogoSprite;
        private Sprite _titleDoubleClickSprite;
        private Sprite _leftTriSprite;
        private Sprite _rightTriSprite;
        private Sprite _settingsCardBgSprite;
        private sealed class JacketSlot
        {
            public RectTransform Root;
            public float StarSize;
            public float DiamondSize;
            public Image FrameImg;
            public RectTransform MaskRect;
            public Image MaskImg;
            public Mask MaskComp;
            public Image BackingImg;
            public Image ArtImg;
            public GameObject EffectMaskGo;
            public RectTransform EffectMaskRect;
            public Image EffectMaskImg;
            public Image EffectImg;
            public RectTransform EffectRect;
            public Image Effect2Img;
            public RectTransform Effect2Rect;
            public bool EnableAlphaHit;
            public bool HasEffect;
            public bool HasEffect2;
            public AnimatedJacketData AnimData;
            public int LastAnimFrame;
        }

        private Sprite _settingsButtonBgSprite;
        private Sprite _settingsButtonBgSlicedSprite;
        private Sprite _settingsSliderTrackSprite;
        private Sprite _settingsSliderHandleSprite;
        private Sprite _settingsValueBoxSprite;
        private readonly Sprite[] _diffEmblemSprites = new Sprite[RhythmDifficultyInfo.Count];
        private readonly Dictionary<string, Sprite> _jacketCache = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> _jacketExtraCache = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, AnimatedJacketData> _jacketAnimCache = new Dictionary<string, AnimatedJacketData>();
        private float _jacketAnimClock;

        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private AudioSource _previewMusicSource;
        private float _previewSongVolume = 1f;
        private AudioClip _popClip;
        private AudioClip _finishClip;

        private PreviewState _previewState = PreviewState.Stopped;
        private SongMetadata _previewSong;
        private AudioClip _previewClip;
        private float _previewStartSec;
        private float _previewEndSec;
        private float _previewDelayTimer;
        private float _previewFadeStartVol;
        private float _previewFadeTimer;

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
        private readonly List<SongMetadata> _hiddenSongs = new List<SongMetadata>();
        private const float SecretUnlockHoldDuration = 2.0f;
        private bool _secretUnlocked;
        private int _secretInsertedIndex = -1;
        private bool _lockSecretOnReturnToSelect;
        private bool _isAutoPlaySession;
        private float _secretHoldTimer;
        private float _secretLockHoldTimer;
        private string _lastNonHiddenSongId = string.Empty;
        private int _selectedSongIndex = 0;

        private sealed class SecretUnlockBurstItem
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public RectTransform HeadPivot;
            public Vector2 Origin;
            public Vector2 Dir;
            public float StartDist;
            public float EndDist;
            public float Elapsed;
            public float Duration;
            public float StartScale;
            public float PeakScale;
            public float EndScale;
            public float SpinRate;
            public bool IsFlash;
            public bool IsImplode;
        }

        private const float SecretUnlockPopDuration = 0.24f;
        private RectTransform _secretBurstLayer;
        private readonly List<SecretUnlockBurstItem> _secretUnlockBursts = new List<SecretUnlockBurstItem>();
        private float _rightJacketUnlockPopTimer;
        private bool _secretBurstSpawnedThisFrame;
        private Sprite _burstStarSprite;
        private Sprite _burstFatStarSprite;
        private Sprite _burstCometTailSprite;
        private Sprite _burstKiteTailSprite;
        private Sprite _burstThinDiamondSprite;
        private Sprite _burstGlowSprite;
        private RhythmDifficulty _selectedDifficulty = RhythmDifficulty.Nova;
        private Color _currentSelectBgColor;
        private Color _targetSelectBgColor;
        private float _carouselPopAnim = 1f;

        private const float CarouselSideX = 415f;
        private const float CarouselOffX = 560f;
        private const float CarouselY = 42f;
        private const float CarouselSideScale = 0.592f;
        private const float CarouselOffScale = 0.38f;
        private const float CarouselSlideDuration = 0.26f;
        private const float JacketEffectBobPeriod = 2.6f;
        private const float JacketEffectBobTravelRatio = 0.033f;
        private const float JacketEffectLayerBDelay = 0.45f;

        private Image _selectBgImage;
        private SelectBackgroundController _titleBgFx;
        private SelectBackgroundController _selectBgFx;
        private Button _diffPrevBtn;
        private Button _diffNextBtn;
        private Text _diffNameText;
        private Outline _diffNameOutlineOuter;
        private Outline _diffNameOutlineInner;
        private Image _diffBoxBg;

        // Transition Overlay UI
        private RectTransform _transitionLeftRect;
        private RectTransform _transitionRightRect;
        private Image _transitionLeftImg;
        private Image _transitionRightImg;
        private JacketSlot _loadingJacketSlot;
        private TransitionPhase _transitionPhase = TransitionPhase.None;
        private ScreenState _transitionTargetScreen = ScreenState.Playing;
        private float _transitionTimer;

        private RectTransform _centerJacketRoot;
        private RectTransform _leftJacketRoot;
        private RectTransform _rightJacketRoot;
        private RectTransform _outgoingJacketRoot;
        private CanvasGroup _centerJacketGroup;
        private CanvasGroup _leftJacketGroup;
        private CanvasGroup _rightJacketGroup;
        private CanvasGroup _outgoingJacketGroup;
        private JacketSlot _centerJacketSlot;
        private JacketSlot _leftJacketSlot;
        private JacketSlot _rightJacketSlot;
        private JacketSlot _outgoingJacketSlot;
        private float _centerEffectPhase;
        private float _carouselSlideTimer;
        private int _carouselSlideDir;
        private Text _selectedSongTitleText;
        private GameObject _selectPermWarningBox;

        // Modals
        private GameObject _mouseAssignCard;
        private GameObject _volumeCard;
        private GameObject _sensitivityCard;
        private GameObject _noteSpeedCard;
        private GameObject _aimAssistCard;

        // Volume Modal UI
        private Text _bgmVolumeValueText;
        private Slider _bgmVolumeSlider;
        private Text _seVolumeValueText;
        private Slider _seVolumeSlider;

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
        private Text _noteSpeedValueText;
        private Slider _noteSpeedSlider;

        // Aim Assist Modal UI
        private Text _tapAssistValueText;
        private Slider _tapAssistSlider;
        private Text _longAssistValueText;
        private Slider _longAssistSlider;

        // Gameplay Controller
        private RhythmGameController _rhythmController;

        // Shared animated border UI
        private GameObject _sharedBorderRoot;
        private RectTransform _sharedBorderGradRect;
        private float _borderGradAngle;

        // Result UI
        private Image _resultBgImage;
        private JacketSlot _resultJacketSlot;
        private float _resultEffectPhase;
        private Image _resultDiffEmblem;
        private Image _resultRankImage;
        private Text _resultSongTitleText;
        private Image _resultClearBadgeImage;
        private Text _resultMaxComboValueText;
        private Text _resultRateText;
        private Text _resultPerfectValueText;
        private Text _resultGreatValueText;
        private Text _resultGoodValueText;
        private Text _resultMissValueText;
        private Button _resultBackToSelectBtn;
        private float _resultUnlockTimer;

        // Persistent settings
        private float _leftSensitivity = 0.936842f;
        private float _rightSensitivity = 0.936842f;
        private float _rhythmApproachSpeed = 0.710526f;
        private float _tapAssistPercent = 100f;
        private float _longAssistPercent = 100f;
        private float _bgmVolumePercent = DefaultVolumePercent;
        private float _seVolumePercent = DefaultVolumePercent;

        private float BgmVolumeScale => Mathf.Clamp01(_bgmVolumePercent / 100f);
        private float SeVolumeScale => Mathf.Clamp01(_seVolumePercent / 100f);

        private static float AssistLevelToPercent(int level) => Mathf.Clamp(level, 0, 5) * 20f;
        private static int PercentToAssistLevel(float pct) => Mathf.Clamp(Mathf.RoundToInt(pct / 20f), 0, 5);

        private static float SensitivityLevelToValue(int level)
            => Mathf.Lerp(MinSensitivity, MaxSensitivity, (Mathf.Clamp(level, 1, 20) - 1) / 19f);

        private static int SensitivityValueToLevel(float val)
            => Mathf.Clamp(Mathf.RoundToInt((Mathf.Clamp(val, MinSensitivity, MaxSensitivity) - MinSensitivity) / (MaxSensitivity - MinSensitivity) * 19f) + 1, 1, 20);

        private static float NoteSpeedLevelToValue(int level)
            => Mathf.Lerp(MinApproachSpeed, MaxApproachSpeed, (Mathf.Clamp(level, 1, 20) - 1) / 19f);

        private static int NoteSpeedValueToLevel(float val)
            => Mathf.Clamp(Mathf.RoundToInt((Mathf.Clamp(val, MinApproachSpeed, MaxApproachSpeed) - MinApproachSpeed) / (MaxApproachSpeed - MinApproachSpeed) * 19f) + 1, 1, 20);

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

            var bundledJpFont = Resources.Load<Font>("Fonts/GenChokuGothic-EMG3-Bold");
            _uiFontIsPreBold = bundledJpFont != null;
            _uiFont = bundledJpFont ?? Font.CreateDynamicFontFromOSFont(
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
            _menuThinRingSprite = ProceduralSprites.CreateThinRingSprite(256);
            _menuThinStarSprite = ProceduralSprites.CreateThinHollowStarSprite(512);
            _roundedRectSprite = ProceduralSprites.CreateRoundedRectSprite(192, 36);
            _circleSprite = ProceduralSprites.CreateCircleSprite(256);
            _solidTriSprite = ProceduralSprites.CreateTriangleSprite(192);
            _roundedTriSprite = ProceduralSprites.CreateRoundedTriangleSprite(320, 0.06f);
            _bottomRoundedRectSprite = ProceduralSprites.CreateBottomRoundedRectSprite(880, 380, 52f);
            _octagramFrameSprite = ProceduralSprites.CreateDiamondSprite(1024);
            _diamondSprite = ProceduralSprites.CreateDiamondSprite(512);
            _hexButtonSprite = ProceduralSprites.CreateBorderedHexagonSprite(1000, 640, 28f);
            _softResultBgSprite = ProceduralSprites.CreateSoftResultBgSprite(960, 540);
            _resultBgSprite = LoadSpriteFromResources("UI/ResultBackground");
            _resultAllPerfectSprite = LoadSpriteFromResources("UI/Result_AllPerfect");
            _resultFullComboSprite = LoadSpriteFromResources("UI/Result_FullCombo");
            _judgePerfectSprite = LoadSpriteFromResources("UI/Judge_Perfect");
            _judgeGreatSprite = LoadSpriteFromResources("UI/Judge_Great");
            _judgeGoodSprite = LoadSpriteFromResources("UI/Judge_Good");
            _judgeMissSprite = LoadSpriteFromResources("UI/Judge_Miss");
            LoadRankSprites();
            _titleLogoSprite = LoadSpriteFromResources("UI/Title_Logo");
            _titleDoubleClickSprite = LoadSpriteFromResources("UI/Title_DoubleClick");
            _leftTriSprite = ProceduralSprites.CreateDiagonalTriangleSprite(1280, 720, true);
            _rightTriSprite = ProceduralSprites.CreateDiagonalTriangleSprite(1280, 720, false);
            EnsureSecretBurstSprites();

            _settingsCardBgSprite = LoadSlicedSpriteFromResources("UI/Settings_CardBg", new Vector4(36f, 36f, 36f, 36f));
            _settingsButtonBgSprite = LoadSpriteFromResources("UI/Settings_ButtonBg");
            _settingsButtonBgSlicedSprite = LoadSlicedSpriteFromResources("UI/Settings_ButtonBg", new Vector4(45f, 16f, 45f, 16f));
            _settingsSliderTrackSprite = LoadSpriteFromResources("UI/Settings_SliderTrack");
            _settingsSliderHandleSprite = LoadSpriteFromResources("UI/Settings_SliderHandle");
            _settingsValueBoxSprite = LoadSlicedSpriteFromResources("UI/Settings_ValueBox", new Vector4(16f, 14f, 16f, 14f));

            for (int i = 0; i < RhythmDifficultyInfo.Count; i++)
            {
                var diff = (RhythmDifficulty)i;
                string key = RhythmDifficultyInfo.GetFileKey(diff);
                _diffEmblemSprites[i] = LoadSpriteFromResources($"UI/DiffLabel_{key}")
                    ?? LoadSpriteFromResources($"UI/Diff_{key}")
                    ?? ProceduralSprites.CreateDifficultyEmblemSprite(diff, 256);
            }

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _previewMusicSource = gameObject.AddComponent<AudioSource>();
            _previewMusicSource.playOnAwake = false;
            _previewMusicSource.loop = false;
            _previewMusicSource.volume = 0f;

            _popClip = ProceduralSprites.CreatePopSound();
            _finishClip = ProceduralSprites.CreateFinishSound();

            _leftSensitivity = SensitivityLevelToValue(SensitivityValueToLevel(PlayerPrefs.GetFloat(LeftSensKey, SensitivityLevelToValue(DefaultSensitivityLevel))));
            _rightSensitivity = SensitivityLevelToValue(SensitivityValueToLevel(PlayerPrefs.GetFloat(RightSensKey, SensitivityLevelToValue(DefaultSensitivityLevel))));
            _rhythmApproachSpeed = NoteSpeedLevelToValue(NoteSpeedValueToLevel(PlayerPrefs.GetFloat(RhythmSpeedKey, NoteSpeedLevelToValue(DefaultNoteSpeedLevel))));
            _tapAssistPercent = AssistLevelToPercent(PercentToAssistLevel(PlayerPrefs.GetFloat(TapAssistKey, AssistLevelToPercent(DefaultAssistLevel))));
            _longAssistPercent = AssistLevelToPercent(PercentToAssistLevel(PlayerPrefs.GetFloat(LongAssistKey, AssistLevelToPercent(DefaultAssistLevel))));
            _bgmVolumePercent = Mathf.Clamp(Mathf.Round(PlayerPrefs.GetFloat(BgmVolumeKey, DefaultVolumePercent)), 0f, 100f);
            _seVolumePercent = Mathf.Clamp(Mathf.Round(PlayerPrefs.GetFloat(SeVolumeKey, DefaultVolumePercent)), 0f, 100f);
            _selectedDifficulty = RhythmDifficulty.Stardust;

            ReloadSongList();
            PrewarmHiddenSongAssets();

            _currentSelectBgColor = RhythmDifficultyInfo.GetSelectBgColor(_selectedDifficulty);
            _targetSelectBgColor = _currentSelectBgColor;

            EnsureEventSystem();
            BuildCanvasUI();

            MultiMouseInput.Initialize();
            SetScreen(ScreenState.Title);
            RequestAutoRelock(15);
            ApplyMenuCursorLockForScreen(true);
            // Open mouse recognition settings modal immediately on game startup
            OpenModal(ModalType.MouseAssign, false);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                DeactivateVirtualMenuPointer();
                _pendingRelockOnRelease = false;
                _relockRetryFrames = 0;
                Cursor.lockState = CursorLockMode.None;
                RestoreOsCursor();
                if (_menuCursorImg != null) _menuCursorImg.gameObject.SetActive(false);
            }
            else
            {
                RequestAutoRelock(12);
                if (_screen == ScreenState.Playing)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    ApplyHiddenOsCursor(true);
                }
                else
                {
                    ApplyMenuCursorLockForScreen(true);
                }
            }
        }

        private void OnDestroy()
        {
            DeactivateVirtualMenuPointer();
            _pendingRelockOnRelease = false;
            Cursor.lockState = CursorLockMode.None;
            RestoreOsCursor();
            if (_blankCursorTex != null)
            {
                Destroy(_blankCursorTex);
                _blankCursorTex = null;
            }
            MultiMouseInput.Shutdown();
        }

        private void OnApplicationQuit()
        {
            DeactivateVirtualMenuPointer();
            _pendingRelockOnRelease = false;
            Cursor.lockState = CursorLockMode.None;
            RestoreOsCursor();
            MultiMouseInput.Shutdown();
        }

        private void ReloadSongList()
        {
            if (_lockSecretOnReturnToSelect)
            {
                _secretUnlocked = false;
                _secretInsertedIndex = -1;
                _lockSecretOnReturnToSelect = false;
                _secretHoldTimer = 0f;
                _secretLockHoldTimer = 0f;
            }

            string prevId = string.Empty;
            if (_songs != null && _selectedSongIndex >= 0 && _selectedSongIndex < _songs.Count)
            {
                var cur = _songs[_selectedSongIndex];
                if (cur != null && (!cur.hidden || _secretUnlocked))
                {
                    prevId = cur.id;
                }
            }
            if (string.IsNullOrEmpty(prevId))
            {
                prevId = !string.IsNullOrEmpty(_lastNonHiddenSongId)
                    ? _lastNonHiddenSongId
                    : PlayerPrefs.GetString(LastSongIdKey, string.Empty);
            }

            var allSongs = ChartDatabase.LoadSongs();
            _songs = new List<SongMetadata>();
            _hiddenSongs.Clear();
            if (allSongs != null)
            {
                for (int i = 0; i < allSongs.Count; i++)
                {
                    var s = allSongs[i];
                    if (s == null) continue;
                    if (s.hidden)
                    {
                        _hiddenSongs.Add(s);
                    }
                    else
                    {
                        _songs.Add(s);
                    }
                }
            }
            if (_songs.Count == 0)
            {
                _songs = new List<SongMetadata>
                {
                    new SongMetadata { id = "pikaMusic", title = "ティルリア", audioFile = "pikaMusic.wav", bpm = 136.0f, beatOffset = 0.0f, duration = 105.509f, jacketColorA = "#5AB2FF", jacketColorB = "#1CF200" }
                };
            }

            if (_secretUnlocked && _hiddenSongs.Count > 0)
            {
                int insertAt = Mathf.Clamp(_secretInsertedIndex, 0, _songs.Count);
                _songs.InsertRange(insertAt, _hiddenSongs);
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

            if (CurrentSong != null && !CurrentSong.hidden)
            {
                _lastNonHiddenSongId = CurrentSong.id;
            }
        }

        private void UnlockSecretSongs()
        {
            if (_secretUnlocked || _hiddenSongs.Count == 0 || _songs == null || _songs.Count == 0) return;

            int curIdx = Mathf.Clamp(_selectedSongIndex, 0, _songs.Count - 1);
            int insertIdx = curIdx + 1;
            _songs.InsertRange(insertIdx, _hiddenSongs);
            _secretUnlocked = true;
            _secretInsertedIndex = insertIdx;
            _secretHoldTimer = 0f;
            _secretLockHoldTimer = 0f;

            PlayClickSfx();
            RefreshSongSelectVisuals(false);
            Vector2 spawnPos = _rightJacketRoot != null ? _rightJacketRoot.anchoredPosition : new Vector2(CarouselSideX, CarouselY);
            SpawnSecretUnlockEffect(spawnPos, _selectedDifficulty);
            _rightJacketUnlockPopTimer = SecretUnlockPopDuration;
        }

        private void LockSecretSongs()
        {
            if (!_secretUnlocked || _songs == null || _songs.Count == 0) return;

            int count = _songs.Count;
            int curIdx = Mathf.Clamp(_selectedSongIndex, 0, count - 1);
            int prevIdx = (curIdx - 1 + count) % count;
            int nextIdx = (curIdx + 1) % count;
            bool wasOnHidden = _songs[curIdx] != null && _songs[curIdx].hidden;

            Vector2 vanishOrigin;
            if (wasOnHidden)
            {
                vanishOrigin = _centerJacketRoot != null ? _centerJacketRoot.anchoredPosition : new Vector2(0f, CarouselY);
            }
            else if (_songs[nextIdx] != null && _songs[nextIdx].hidden)
            {
                vanishOrigin = _rightJacketRoot != null ? _rightJacketRoot.anchoredPosition : new Vector2(CarouselSideX, CarouselY);
            }
            else if (_songs[prevIdx] != null && _songs[prevIdx].hidden)
            {
                vanishOrigin = _leftJacketRoot != null ? _leftJacketRoot.anchoredPosition : new Vector2(-CarouselSideX, CarouselY);
            }
            else
            {
                vanishOrigin = _rightJacketRoot != null ? _rightJacketRoot.anchoredPosition : new Vector2(CarouselSideX, CarouselY);
            }

            string targetSongId = string.Empty;
            if (wasOnHidden)
            {
                for (int step = 1; step < count; step++)
                {
                    int idx = (curIdx - step + count) % count;
                    if (_songs[idx] != null && !_songs[idx].hidden)
                    {
                        targetSongId = _songs[idx].id;
                        break;
                    }
                }
            }
            else if (_songs[curIdx] != null)
            {
                targetSongId = _songs[curIdx].id;
            }

            _secretUnlocked = false;
            _secretInsertedIndex = -1;
            _lockSecretOnReturnToSelect = false;
            _secretHoldTimer = 0f;
            _secretLockHoldTimer = 0f;
            _rightJacketUnlockPopTimer = 0f;

            _songs.RemoveAll(s => s == null || s.hidden);
            if (_songs.Count == 0)
            {
                ReloadSongList();
            }

            _selectedSongIndex = 0;
            if (!string.IsNullOrEmpty(targetSongId))
            {
                for (int i = 0; i < _songs.Count; i++)
                {
                    if (_songs[i].id == targetSongId)
                    {
                        _selectedSongIndex = i;
                        break;
                    }
                }
            }

            if (CurrentSong != null && !CurrentSong.hidden)
            {
                _lastNonHiddenSongId = CurrentSong.id;
                PlayerPrefs.SetString(LastSongIdKey, CurrentSong.id);
            }

            if (_popClip != null && _sfxSource != null)
            {
                _sfxSource.pitch = 0.78f;
                _sfxSource.PlayOneShot(_popClip, 0.7f * SeVolumeScale);
            }

            RefreshSongSelectVisuals(false);
            _carouselSlideDir = 0;
            ResetCarouselToRest();
            if (wasOnHidden)
            {
                _carouselPopAnim = 0.90f;
                BeginSongPreview(CurrentSong, PreviewSwitchSilence);
            }

            SpawnSecretVanishEffect(vanishOrigin, _selectedDifficulty);
        }

        private static void GetDifficultyBurstColors(RhythmDifficulty diff, out Color glowCol, out Color coreCol, out Color hotCol)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust:
                    glowCol = new Color32(0, 235, 255, 174);
                    coreCol = new Color32(125, 245, 255, 255);
                    hotCol = new Color32(240, 252, 255, 245);
                    break;
                case RhythmDifficulty.Comet:
                    glowCol = new Color32(255, 245, 80, 174);
                    coreCol = new Color32(255, 252, 165, 255);
                    hotCol = new Color32(255, 255, 238, 245);
                    break;
                case RhythmDifficulty.Meteor:
                    glowCol = new Color32(255, 75, 85, 189);
                    coreCol = new Color32(255, 150, 150, 255);
                    hotCol = new Color32(255, 238, 238, 245);
                    break;
                default:
                    glowCol = new Color32(255, 80, 255, 189);
                    coreCol = new Color32(255, 170, 255, 255);
                    hotCol = new Color32(255, 242, 255, 245);
                    break;
            }
        }

        private void PrewarmHiddenSongAssets()
        {
            if (_hiddenSongs == null) return;
            for (int i = 0; i < _hiddenSongs.Count; i++)
            {
                var s = _hiddenSongs[i];
                if (s == null) continue;
                GetOrBuildJacketSprite(s);
                GetOrLoadCustomJacketSuffix(s, "_frame");
                GetOrLoadCustomJacketSuffix(s, "_mask");
                GetOrLoadCustomJacketSuffix(s, "_effect");
                GetOrLoadCustomJacketSuffix(s, "_effect2");
                GetOrLoadCustomJacketAnim(s);
            }
        }

        private void EnsureSecretBurstSprites()
        {
            if (_burstStarSprite == null) _burstStarSprite = ProceduralSprites.CreateFourPointStarSprite(256, 0.25f);
            if (_burstFatStarSprite == null) _burstFatStarSprite = ProceduralSprites.CreateFourPointStarSprite(256, 0.40f);
            if (_burstCometTailSprite == null) _burstCometTailSprite = ProceduralSprites.CreateCometTailSprite(256, 32);
            if (_burstKiteTailSprite == null) _burstKiteTailSprite = ProceduralSprites.CreateKiteTailSprite(256, 64);
            if (_burstThinDiamondSprite == null) _burstThinDiamondSprite = ProceduralSprites.CreateThinDiamondSprite(128, 32);
            if (_burstGlowSprite == null) _burstGlowSprite = CreateRadialGlowSprite(128);
        }

        private static Sprite CreateRadialGlowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) / size - 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.2f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private void SpawnSecretUnlockEffect(Vector2 origin, RhythmDifficulty diff)
        {
            if (_secretBurstLayer == null) return;
            EnsureSecretBurstSprites();
            ClearSecretUnlockEffects();

            GetDifficultyBurstColors(diff, out Color glowCol, out Color coreCol, out Color hotCol);

            // Central luminous radial flash
            var flashRoot = new GameObject("UnlockFlash").AddComponent<RectTransform>();
            flashRoot.transform.SetParent(_secretBurstLayer, false);
            flashRoot.anchoredPosition = origin;
            flashRoot.sizeDelta = new Vector2(360f, 360f);
            var flashGroup = flashRoot.gameObject.AddComponent<CanvasGroup>();
            flashGroup.blocksRaycasts = false;
            flashGroup.interactable = false;
            var flashGlow = CreateImage("Glow", flashRoot, _burstGlowSprite, glowCol);
            flashGlow.rectTransform.sizeDelta = new Vector2(360f, 360f);
            flashGlow.raycastTarget = false;
            var flashInner = CreateImage("InnerGlow", flashRoot, _burstGlowSprite, hotCol);
            flashInner.rectTransform.sizeDelta = new Vector2(180f, 180f);
            flashInner.raycastTarget = false;

            if (diff == RhythmDifficulty.Nova)
            {
                var novaA = CreateImage("NovaFlashA", flashRoot, _burstFatStarSprite, new Color(coreCol.r, coreCol.g, coreCol.b, 0.92f));
                novaA.rectTransform.sizeDelta = new Vector2(320f, 320f);
                novaA.raycastTarget = false;
                var novaB = CreateImage("NovaFlashB", flashRoot, _burstFatStarSprite, new Color(coreCol.r, coreCol.g, coreCol.b, 0.92f));
                novaB.rectTransform.sizeDelta = new Vector2(320f, 320f);
                novaB.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                novaB.raycastTarget = false;
            }

            _secretUnlockBursts.Add(new SecretUnlockBurstItem
            {
                Root = flashRoot,
                Group = flashGroup,
                Origin = origin,
                Dir = Vector2.zero,
                StartDist = 0f,
                EndDist = 0f,
                Elapsed = 0f,
                Duration = 0.26f,
                StartScale = 0.45f,
                PeakScale = 1.45f,
                EndScale = 1.45f,
                SpinRate = 0f,
                IsFlash = true,
                IsImplode = false
            });

            // 4-directional diagonal burst
            float[] angles = { 45f, 135f, 225f, 315f };
            for (int i = 0; i < angles.Length; i++)
            {
                float angleDeg = angles[i];
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                var root = new GameObject($"UnlockBurst_{i}").AddComponent<RectTransform>();
                root.transform.SetParent(_secretBurstLayer, false);
                root.anchoredPosition = origin + dir * 10f;
                root.sizeDelta = new Vector2(128f, 128f);
                var group = root.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;

                bool useMeteorStyle = (diff == RhythmDifficulty.Meteor) || (diff == RhythmDifficulty.Nova && i % 2 == 0);
                bool useCometStyle = (diff == RhythmDifficulty.Comet) || (diff == RhythmDifficulty.Nova && i % 2 == 1);

                if (useMeteorStyle)
                {
                    var tailHalo = CreateImage("KiteTailHalo", root, _burstKiteTailSprite, new Color(glowCol.r, glowCol.g, glowCol.b, 0.72f));
                    tailHalo.rectTransform.pivot = new Vector2(0f, 0.5f);
                    tailHalo.rectTransform.anchoredPosition = Vector2.zero;
                    tailHalo.rectTransform.sizeDelta = new Vector2(195f, 36f);
                    tailHalo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg + 180f);
                    tailHalo.raycastTarget = false;

                    var tailCore = CreateImage("KiteTailCore", root, _burstKiteTailSprite, new Color(coreCol.r, coreCol.g, coreCol.b, 0.96f));
                    tailCore.rectTransform.pivot = new Vector2(0f, 0.5f);
                    tailCore.rectTransform.anchoredPosition = Vector2.zero;
                    tailCore.rectTransform.sizeDelta = new Vector2(185f, 20f);
                    tailCore.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg + 180f);
                    tailCore.raycastTarget = false;
                }
                else if (useCometStyle)
                {
                    var tailHalo = CreateImage("CometTailHalo", root, _burstCometTailSprite, new Color(glowCol.r, glowCol.g, glowCol.b, 0.75f));
                    tailHalo.rectTransform.pivot = new Vector2(0f, 0.5f);
                    tailHalo.rectTransform.anchoredPosition = Vector2.zero;
                    tailHalo.rectTransform.sizeDelta = new Vector2(170f, 14f);
                    tailHalo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg + 180f);
                    tailHalo.raycastTarget = false;

                    var tailCore = CreateImage("CometTailCore", root, _burstCometTailSprite, new Color(hotCol.r, hotCol.g, hotCol.b, 0.96f));
                    tailCore.rectTransform.pivot = new Vector2(0f, 0.5f);
                    tailCore.rectTransform.anchoredPosition = Vector2.zero;
                    tailCore.rectTransform.sizeDelta = new Vector2(165f, 8f);
                    tailCore.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg + 180f);
                    tailCore.raycastTarget = false;
                }

                float headSize = useMeteorStyle ? 112f : (useCometStyle ? 94f : 96f);
                var halo = CreateImage("HeadHalo", root, _burstGlowSprite, glowCol);
                halo.rectTransform.sizeDelta = new Vector2(headSize * 1.9f, headSize * 1.9f);
                halo.raycastTarget = false;

                var headPivot = new GameObject("HeadPivot").AddComponent<RectTransform>();
                headPivot.transform.SetParent(root, false);
                headPivot.sizeDelta = new Vector2(headSize, headSize);

                if (useMeteorStyle)
                {
                    var mainStar = CreateImage("MainStar", headPivot, _burstStarSprite, coreCol);
                    mainStar.rectTransform.sizeDelta = new Vector2(headSize, headSize);
                    mainStar.raycastTarget = false;

                    float spikeRadius = headSize * 0.44f;
                    float spikeLen = headSize * 0.40f;
                    float spikeWid = headSize * 0.105f;
                    for (int k = 0; k < 4; k++)
                    {
                        float deg = 45f + k * 90f;
                        float srad = deg * Mathf.Deg2Rad;
                        var spike = CreateImage($"DiagSpike_{k}", headPivot, _burstThinDiamondSprite, coreCol);
                        spike.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(srad), Mathf.Sin(srad)) * spikeRadius;
                        spike.rectTransform.sizeDelta = new Vector2(spikeLen, spikeWid);
                        spike.rectTransform.localRotation = Quaternion.Euler(0f, 0f, deg);
                        spike.raycastTarget = false;
                    }

                    var innerStar = CreateImage("HotStar", headPivot, _burstStarSprite, hotCol);
                    innerStar.rectTransform.sizeDelta = new Vector2(headSize * 0.56f, headSize * 0.56f);
                    innerStar.raycastTarget = false;
                }
                else
                {
                    var mainStar = CreateImage("MainStar", headPivot, _burstStarSprite, coreCol);
                    mainStar.rectTransform.sizeDelta = new Vector2(headSize, headSize);
                    mainStar.raycastTarget = false;

                    var innerStar = CreateImage("HotStar", headPivot, _burstStarSprite, hotCol);
                    innerStar.rectTransform.sizeDelta = new Vector2(headSize * 0.56f, headSize * 0.56f);
                    innerStar.raycastTarget = false;

                    if (useCometStyle)
                    {
                        headPivot.localRotation = Quaternion.Euler(0f, 0f, angleDeg - 45f);
                    }
                }

                _secretUnlockBursts.Add(new SecretUnlockBurstItem
                {
                    Root = root,
                    Group = group,
                    HeadPivot = headPivot,
                    Origin = origin,
                    Dir = dir,
                    StartDist = 10f,
                    EndDist = 275f,
                    Elapsed = 0f,
                    Duration = 0.46f,
                    StartScale = 0.55f,
                    PeakScale = 1.15f,
                    EndScale = 0.72f,
                    SpinRate = useMeteorStyle ? -180f : (useCometStyle ? -90f : -120f),
                    IsFlash = false,
                    IsImplode = false
                });
            }
            _secretBurstSpawnedThisFrame = true;
        }

        private void SpawnSecretVanishEffect(Vector2 origin, RhythmDifficulty diff)
        {
            if (_secretBurstLayer == null) return;
            EnsureSecretBurstSprites();
            ClearSecretUnlockEffects();

            GetDifficultyBurstColors(diff, out Color glowCol, out Color coreCol, out Color hotCol);

            // Collapsing central luminous radial flash
            var flashRoot = new GameObject("VanishFlash").AddComponent<RectTransform>();
            flashRoot.transform.SetParent(_secretBurstLayer, false);
            flashRoot.anchoredPosition = origin;
            flashRoot.sizeDelta = new Vector2(360f, 360f);
            var flashGroup = flashRoot.gameObject.AddComponent<CanvasGroup>();
            flashGroup.blocksRaycasts = false;
            flashGroup.interactable = false;
            flashGroup.alpha = 0f;
            var flashGlow = CreateImage("Glow", flashRoot, _burstGlowSprite, glowCol);
            flashGlow.rectTransform.sizeDelta = new Vector2(360f, 360f);
            flashGlow.raycastTarget = false;
            var flashInner = CreateImage("InnerGlow", flashRoot, _burstGlowSprite, hotCol);
            flashInner.rectTransform.sizeDelta = new Vector2(180f, 180f);
            flashInner.raycastTarget = false;

            if (diff == RhythmDifficulty.Nova)
            {
                var novaA = CreateImage("NovaFlashA", flashRoot, _burstFatStarSprite, new Color(coreCol.r, coreCol.g, coreCol.b, 0.92f));
                novaA.rectTransform.sizeDelta = new Vector2(320f, 320f);
                novaA.raycastTarget = false;
                var novaB = CreateImage("NovaFlashB", flashRoot, _burstFatStarSprite, new Color(coreCol.r, coreCol.g, coreCol.b, 0.92f));
                novaB.rectTransform.sizeDelta = new Vector2(320f, 320f);
                novaB.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                novaB.raycastTarget = false;
            }

            _secretUnlockBursts.Add(new SecretUnlockBurstItem
            {
                Root = flashRoot,
                Group = flashGroup,
                Origin = origin,
                Dir = Vector2.zero,
                StartDist = 0f,
                EndDist = 0f,
                Elapsed = 0f,
                Duration = 0.30f,
                StartScale = 1.25f,
                PeakScale = 1.25f,
                EndScale = 0.12f,
                SpinRate = 0f,
                IsFlash = true,
                IsImplode = true
            });

            // 4-directional inward imploding burst
            float[] angles = { 45f, 135f, 225f, 315f };
            for (int i = 0; i < angles.Length; i++)
            {
                float angleDeg = angles[i];
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                var root = new GameObject($"VanishBurst_{i}").AddComponent<RectTransform>();
                root.transform.SetParent(_secretBurstLayer, false);
                root.anchoredPosition = origin + dir * 235f;
                root.sizeDelta = new Vector2(128f, 128f);
                var group = root.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
                group.alpha = 0f;

                bool useMeteorStyle = (diff == RhythmDifficulty.Meteor) || (diff == RhythmDifficulty.Nova && i % 2 == 0);
                bool useCometStyle = (diff == RhythmDifficulty.Comet) || (diff == RhythmDifficulty.Nova && i % 2 == 1);

                if (useMeteorStyle)
                {
                    var tailHalo = CreateImage("KiteTailHalo", root, _burstKiteTailSprite, new Color(glowCol.r, glowCol.g, glowCol.b, 0.72f));
                    tailHalo.rectTransform.pivot = new Vector2(0f, 0.5f);
                    tailHalo.rectTransform.anchoredPosition = Vector2.zero;
                    tailHalo.rectTransform.sizeDelta = new Vector2(195f, 36f);
                    tailHalo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                    tailHalo.raycastTarget = false;

                    var tailCore = CreateImage("KiteTailCore", root, _burstKiteTailSprite, new Color(coreCol.r, coreCol.g, coreCol.b, 0.96f));
                    tailCore.rectTransform.pivot = new Vector2(0f, 0.5f);
                    tailCore.rectTransform.anchoredPosition = Vector2.zero;
                    tailCore.rectTransform.sizeDelta = new Vector2(185f, 20f);
                    tailCore.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                    tailCore.raycastTarget = false;
                }
                else if (useCometStyle)
                {
                    var tailHalo = CreateImage("CometTailHalo", root, _burstCometTailSprite, new Color(glowCol.r, glowCol.g, glowCol.b, 0.75f));
                    tailHalo.rectTransform.pivot = new Vector2(0f, 0.5f);
                    tailHalo.rectTransform.anchoredPosition = Vector2.zero;
                    tailHalo.rectTransform.sizeDelta = new Vector2(170f, 14f);
                    tailHalo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                    tailHalo.raycastTarget = false;

                    var tailCore = CreateImage("CometTailCore", root, _burstCometTailSprite, new Color(hotCol.r, hotCol.g, hotCol.b, 0.96f));
                    tailCore.rectTransform.pivot = new Vector2(0f, 0.5f);
                    tailCore.rectTransform.anchoredPosition = Vector2.zero;
                    tailCore.rectTransform.sizeDelta = new Vector2(165f, 8f);
                    tailCore.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                    tailCore.raycastTarget = false;
                }

                float headSize = useMeteorStyle ? 112f : (useCometStyle ? 94f : 96f);
                var halo = CreateImage("HeadHalo", root, _burstGlowSprite, glowCol);
                halo.rectTransform.sizeDelta = new Vector2(headSize * 1.9f, headSize * 1.9f);
                halo.raycastTarget = false;

                var headPivot = new GameObject("HeadPivot").AddComponent<RectTransform>();
                headPivot.transform.SetParent(root, false);
                headPivot.sizeDelta = new Vector2(headSize, headSize);

                if (useMeteorStyle)
                {
                    var mainStar = CreateImage("MainStar", headPivot, _burstStarSprite, coreCol);
                    mainStar.rectTransform.sizeDelta = new Vector2(headSize, headSize);
                    mainStar.raycastTarget = false;

                    float spikeRadius = headSize * 0.44f;
                    float spikeLen = headSize * 0.40f;
                    float spikeWid = headSize * 0.105f;
                    for (int k = 0; k < 4; k++)
                    {
                        float deg = 45f + k * 90f;
                        float srad = deg * Mathf.Deg2Rad;
                        var spike = CreateImage($"DiagSpike_{k}", headPivot, _burstThinDiamondSprite, coreCol);
                        spike.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(srad), Mathf.Sin(srad)) * spikeRadius;
                        spike.rectTransform.sizeDelta = new Vector2(spikeLen, spikeWid);
                        spike.rectTransform.localRotation = Quaternion.Euler(0f, 0f, deg);
                        spike.raycastTarget = false;
                    }

                    var innerStar = CreateImage("HotStar", headPivot, _burstStarSprite, hotCol);
                    innerStar.rectTransform.sizeDelta = new Vector2(headSize * 0.56f, headSize * 0.56f);
                    innerStar.raycastTarget = false;
                }
                else
                {
                    var mainStar = CreateImage("MainStar", headPivot, _burstStarSprite, coreCol);
                    mainStar.rectTransform.sizeDelta = new Vector2(headSize, headSize);
                    mainStar.raycastTarget = false;

                    var innerStar = CreateImage("HotStar", headPivot, _burstStarSprite, hotCol);
                    innerStar.rectTransform.sizeDelta = new Vector2(headSize * 0.56f, headSize * 0.56f);
                    innerStar.raycastTarget = false;

                    if (useCometStyle)
                    {
                        headPivot.localRotation = Quaternion.Euler(0f, 0f, angleDeg + 135f);
                    }
                }

                _secretUnlockBursts.Add(new SecretUnlockBurstItem
                {
                    Root = root,
                    Group = group,
                    HeadPivot = headPivot,
                    Origin = origin,
                    Dir = dir,
                    StartDist = 235f,
                    EndDist = 0f,
                    Elapsed = 0f,
                    Duration = 0.38f,
                    StartScale = 0.95f,
                    PeakScale = 0.95f,
                    EndScale = 0.15f,
                    SpinRate = useMeteorStyle ? 180f : (useCometStyle ? 90f : 120f),
                    IsFlash = false,
                    IsImplode = true
                });
            }
            _secretBurstSpawnedThisFrame = true;
        }

        private void UpdateSecretUnlockEffects(float dt)
        {
            if (_secretUnlockBursts.Count == 0) return;

            float stepDt;
            if (_secretBurstSpawnedThisFrame)
            {
                _secretBurstSpawnedThisFrame = false;
                stepDt = 0f;
            }
            else
            {
                stepDt = Mathf.Min(Mathf.Max(0f, dt), 0.05f);
            }

            for (int i = _secretUnlockBursts.Count - 1; i >= 0; i--)
            {
                var item = _secretUnlockBursts[i];
                item.Elapsed += stepDt;
                float t = Mathf.Clamp01(item.Elapsed / Mathf.Max(0.01f, item.Duration));
                if (t >= 1f)
                {
                    if (item.Root != null) Destroy(item.Root.gameObject);
                    _secretUnlockBursts.RemoveAt(i);
                    continue;
                }

                if (item.IsFlash)
                {
                    if (item.IsImplode)
                    {
                        float easeIn = t * t;
                        float scale = Mathf.Lerp(item.StartScale, item.EndScale, easeIn);
                        item.Root.localScale = Vector3.one * scale;
                        float alpha = t < 0.18f
                            ? t / 0.18f
                            : (t < 0.55f ? 1f : Mathf.Pow(1f - (t - 0.55f) / 0.45f, 1.8f));
                        item.Group.alpha = alpha;
                    }
                    else
                    {
                        float easeOut = 1f - Mathf.Pow(1f - t, 3f);
                        float scale = Mathf.Lerp(item.StartScale, item.PeakScale, easeOut);
                        item.Root.localScale = Vector3.one * scale;
                        item.Group.alpha = Mathf.Pow(1f - t, 1.8f);
                    }
                }
                else
                {
                    if (item.IsImplode)
                    {
                        float easeIn = t * t;
                        item.Root.anchoredPosition = item.Origin + item.Dir * Mathf.Lerp(item.StartDist, item.EndDist, easeIn);
                        float scale = Mathf.Lerp(item.StartScale, item.EndScale, easeIn);
                        item.Root.localScale = Vector3.one * scale;

                        float alpha = t < 0.18f
                            ? t / 0.18f
                            : (t < 0.62f ? 1f : Mathf.Pow(1f - (t - 0.62f) / 0.38f, 1.8f));
                        item.Group.alpha = alpha;
                    }
                    else
                    {
                        float easeOut = 1f - Mathf.Pow(1f - t, 3f);
                        item.Root.anchoredPosition = item.Origin + item.Dir * Mathf.Lerp(item.StartDist, item.EndDist, easeOut);

                        float scale;
                        if (t < 0.20f)
                        {
                            float p = t / 0.20f;
                            scale = Mathf.Lerp(item.StartScale, item.PeakScale, 1f - Mathf.Pow(1f - p, 2f));
                        }
                        else
                        {
                            float p = (t - 0.20f) / 0.80f;
                            scale = Mathf.Lerp(item.PeakScale, item.EndScale, p);
                        }
                        item.Root.localScale = Vector3.one * scale;

                        float alpha = t < 0.42f ? 1f : Mathf.Pow(1f - (t - 0.42f) / 0.58f, 1.8f);
                        item.Group.alpha = alpha;
                    }

                    if (item.HeadPivot != null && Mathf.Abs(item.SpinRate) > 0.01f)
                    {
                        item.HeadPivot.localRotation = Quaternion.Euler(0f, 0f, item.HeadPivot.localRotation.eulerAngles.z + item.SpinRate * stepDt);
                    }
                }
            }
        }

        private void ClearSecretUnlockEffects()
        {
            for (int i = 0; i < _secretUnlockBursts.Count; i++)
            {
                if (_secretUnlockBursts[i].Root != null)
                {
                    Destroy(_secretUnlockBursts[i].Root.gameObject);
                }
            }
            _secretUnlockBursts.Clear();
            _secretBurstSpawnedThisFrame = false;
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

            _jacketAnimClock += Time.unscaledDeltaTime;

            if (_transitionPhase != TransitionPhase.None)
            {
                UpdatePlayTransition();
            }

            UpdateSongSelectPreview();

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
                    _rhythmController?.Tick(_leftSensitivity, _rightSensitivity, _tapAssistPercent, _longAssistPercent, _borderGradAngle);
                    break;

                case ScreenState.Result:
                    UpdateJacketEffectBob(_resultJacketSlot, ref _resultEffectPhase, true);
                    UpdateJacketFrameAnim(_resultJacketSlot);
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

            UpdateMenuCursor();
        }

        private void EnsureBlankCursorTexture()
        {
            if (_blankCursorTex != null) return;
            _blankCursorTex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            _blankCursorTex.hideFlags = HideFlags.HideAndDontSave;
            var clear = new Color32[16 * 16];
            for (int i = 0; i < clear.Length; i++) clear[i] = new Color32(0, 0, 0, 0);
            _blankCursorTex.SetPixels32(clear);
            _blankCursorTex.Apply(false, false);
        }

        private void ApplyHiddenOsCursor(bool forceRefresh)
        {
            EnsureBlankCursorTexture();
            if (!_osCursorBlanked)
            {
                Cursor.SetCursor(_blankCursorTex, Vector2.zero, CursorMode.Auto);
                _osCursorBlanked = true;
            }
            if (forceRefresh)
            {
                Cursor.visible = true;
            }
            Cursor.visible = false;
        }

        private void RestoreOsCursor()
        {
            if (_osCursorBlanked)
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                _osCursorBlanked = false;
            }
            Cursor.visible = true;
        }

        private void RequestAutoRelock(int frames = 12)
        {
            _editorExplicitEscUnlock = false;
            _relockRetryFrames = Mathf.Max(_relockRetryFrames, frames);
        }

        private void ApplyMenuCursorLockForScreen(bool forceRefresh = false)
        {
            if (Application.isFocused && MultiMouseInput.HasPermission && MultiMouseInput.ConnectedCount > 0)
            {
                Cursor.lockState = CursorLockMode.Locked;
                ApplyHiddenOsCursor(forceRefresh);
            }
            else if (Application.isFocused)
            {
                Cursor.lockState = CursorLockMode.None;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                RestoreOsCursor();
            }
        }

        private void EnsureVirtualPointerReady()
        {
            if (_eventSystemInputModule == null && EventSystem.current != null)
            {
                _eventSystemInputModule = EventSystem.current.GetComponent<BaseInputModule>();
            }
            if (_virtualPointerData == null && EventSystem.current != null)
            {
                _virtualPointerData = new PointerEventData(EventSystem.current);
            }
        }

        private void DeactivateVirtualMenuPointer()
        {
            if (_virtualHoveredGo != null && _virtualPointerData != null)
            {
                ExecuteEvents.Execute(_virtualHoveredGo, _virtualPointerData, ExecuteEvents.pointerExitHandler);
            }
            if (_virtualPressedGo != null && _virtualPointerData != null)
            {
                ExecuteEvents.Execute(_virtualPressedGo, _virtualPointerData, ExecuteEvents.pointerUpHandler);
            }
            if (_virtualDragGo != null && _virtualPointerData != null)
            {
                ExecuteEvents.Execute(_virtualDragGo, _virtualPointerData, ExecuteEvents.endDragHandler);
            }
            _virtualHoveredGo = null;
            _virtualPressedGo = null;
            _virtualClickGo = null;
            _virtualDragGo = null;
            _virtualPrimaryDown = false;
            _osRightVirtualPressing = false;
            _virtualMenuActive = false;

            EnsureVirtualPointerReady();
            if (_eventSystemInputModule != null && !_eventSystemInputModule.enabled)
            {
                _eventSystemInputModule.enabled = true;
            }
        }

        private void UpdateMenuCursor()
        {
            if (_menuCursorImg == null || _menuCursorRect == null || _canvasRect == null) return;

            if (_screen == ScreenState.Playing)
            {
                DeactivateVirtualMenuPointer();
                ClearMenuBursts();
                _pendingRelockOnRelease = false;
                if (_menuCursorImg.gameObject.activeSelf) _menuCursorImg.gameObject.SetActive(false);
                if (Application.isFocused)
                {
                    if (MultiMouseInput.HasPermission && MultiMouseInput.ConnectedCount > 0
                        && (Cursor.lockState != CursorLockMode.Locked || _relockRetryFrames > 0))
                    {
                        bool wasLocked = Cursor.lockState == CursorLockMode.Locked;
                        Cursor.lockState = CursorLockMode.Locked;
                        ApplyHiddenOsCursor(!wasLocked || _relockRetryFrames == 1);
                        if (_relockRetryFrames > 0) _relockRetryFrames--;
                    }
                    else
                    {
                        ApplyHiddenOsCursor(false);
                    }
                }
                return;
            }

            UpdateMenuBursts();

            bool hasMouse = TryGetMenuMouseState(out Vector2 osScreenPos, out bool osLeftDown, out bool osRightDown, out bool osLeftClicked, out bool osRightClicked);
            bool insideView = Application.isFocused
                && hasMouse
                && osScreenPos.x >= 0f && osScreenPos.x <= Screen.width
                && osScreenPos.y >= 0f && osScreenPos.y <= Screen.height;

            if (_editorExplicitEscUnlock)
            {
                if (insideView && (osLeftClicked || osRightClicked))
                {
                    _editorExplicitEscUnlock = false;
                    _pendingRelockOnRelease = true;
                }
                else
                {
                    if (_virtualMenuActive) DeactivateVirtualMenuPointer();
                    RestoreOsCursor();
                    if (_menuCursorImg.gameObject.activeSelf) _menuCursorImg.gameObject.SetActive(false);
                    return;
                }
            }

            if (Application.isFocused && MultiMouseInput.HasPermission && MultiMouseInput.ConnectedCount > 0)
            {
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    if (_relockRetryFrames > 0 || insideView || _pendingRelockOnRelease)
                    {
                        if (!osLeftDown && !osRightDown)
                        {
                            _pendingRelockOnRelease = false;
                            Cursor.lockState = CursorLockMode.Locked;
                            ApplyHiddenOsCursor(true);
                            if (_relockRetryFrames > 0) _relockRetryFrames--;
                        }
                        else
                        {
                            _pendingRelockOnRelease = true;
                        }
                    }
                }
                else if (_relockRetryFrames > 0)
                {
                    _relockRetryFrames--;
                    ApplyHiddenOsCursor(_relockRetryFrames == 0);
                }
            }

            bool canVirtual = Application.isFocused
                && MultiMouseInput.HasPermission
                && MultiMouseInput.ConnectedCount > 0
                && Cursor.lockState == CursorLockMode.Locked;

            bool hasLeft = MultiMouseInput.TryGetLeftState(out var leftState);
            bool hasRight = MultiMouseInput.TryGetRightState(out var rightState);
            bool distinctRight = hasRight && (!hasLeft || MultiMouseInput.RightDeviceId != MultiMouseInput.LeftDeviceId);

            bool leftActive = hasLeft && (leftState.MovedMagnitude > 0.5f || leftState.AnyClickedThisFrame);
            bool rightActive = distinctRight && (rightState.MovedMagnitude > 0.5f || rightState.AnyClickedThisFrame);

            if (leftActive && !rightActive)
            {
                _menuCursorColor = MenuBlueCursorColor;
            }
            else if (rightActive && !leftActive)
            {
                _menuCursorColor = MenuOrangeCursorColor;
            }
            else if (leftActive && rightActive)
            {
                bool leftDominant = (leftState.MovedMagnitude * _leftSensitivity) >= (rightState.MovedMagnitude * _rightSensitivity);
                _menuCursorColor = leftDominant ? MenuBlueCursorColor : MenuOrangeCursorColor;
            }

            if (canVirtual)
            {
                _pendingRelockOnRelease = false;
                EnsureVirtualPointerReady();
                _virtualMenuActive = true;
                if (_eventSystemInputModule != null && _eventSystemInputModule.enabled)
                {
                    _eventSystemInputModule.enabled = false;
                }

                Vector2 delta = Vector2.zero;
                if (hasLeft && leftState.MovedMagnitude > 0f)
                {
                    delta += new Vector2(leftState.DeltaX * _leftSensitivity, -leftState.DeltaY * _leftSensitivity);
                }
                if (distinctRight && rightState.MovedMagnitude > 0f)
                {
                    delta += new Vector2(rightState.DeltaX * _rightSensitivity, -rightState.DeltaY * _rightSensitivity);
                }

                float maxX = RefWidth * 0.5f - 12f;
                float maxY = RefHeight * 0.5f - 12f;
                _menuCursorPos.x = Mathf.Clamp(_menuCursorPos.x + delta.x, -maxX, maxX);
                _menuCursorPos.y = Mathf.Clamp(_menuCursorPos.y + delta.y, -maxY, maxY);

                Vector3 worldPt = _viewportRect != null ? _viewportRect.TransformPoint(_menuCursorPos) : (Vector3)_menuCursorPos;
                Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(null, worldPt);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, null, out Vector2 localPt))
                {
                    localPt = _menuCursorPos;
                }

                bool anyBurstClick = SpawnMenuClickBurstsForHands(localPt, hasLeft, leftState, distinctRight, rightState);
                if (anyBurstClick)
                {
                    _menuCursorPulse = 1f;
                }
                else
                {
                    _menuCursorPulse = Mathf.Max(0f, _menuCursorPulse - Time.unscaledDeltaTime * 7f);
                }

                _menuCursorRect.anchoredPosition = localPt;
                _menuCursorRect.localScale = Vector3.one * (1f + _menuCursorPulse * 0.30f);
                _menuCursorImg.color = _menuCursorColor;
                if (!_menuCursorImg.gameObject.activeSelf) _menuCursorImg.gameObject.SetActive(true);
                ApplyHiddenOsCursor(false);

                bool primaryDown = _captureTarget == CaptureTarget.None
                    && ((hasLeft && leftState.AnyButtonDown) || (distinctRight && rightState.AnyButtonDown));
                DispatchVirtualPointerUI(screenPos, primaryDown);
                return;
            }

            if (_virtualMenuActive)
            {
                DeactivateVirtualMenuPointer();
            }

            if (!insideView)
            {
                _pendingRelockOnRelease = false;
                _osRightVirtualPressing = false;
                RestoreOsCursor();
                if (_menuCursorImg.gameObject.activeSelf) _menuCursorImg.gameObject.SetActive(false);
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, osScreenPos, null, out Vector2 osLocalPt))
            {
                _menuCursorRect.anchoredPosition = osLocalPt;
            }
            if (_viewportRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(_viewportRect, osScreenPos, null, out Vector2 vpPt))
            {
                _menuCursorPos = new Vector2(
                    Mathf.Clamp(vpPt.x, -RefWidth * 0.5f + 12f, RefWidth * 0.5f - 12f),
                    Mathf.Clamp(vpPt.y, -RefHeight * 0.5f + 12f, RefHeight * 0.5f - 12f)
                );
            }

            bool rawHandBursts = SpawnMenuClickBurstsForHands(osLocalPt, hasLeft, leftState, distinctRight, rightState);
            if (!rawHandBursts && (osLeftClicked || osRightClicked))
            {
                Color noteCol = _menuCursorColor == MenuOrangeCursorColor ? MenuYellowNoteColor : MenuCyanNoteColor;
                if (osLeftClicked) SpawnMenuBurst(osLocalPt, noteCol, false);
                if (osRightClicked) SpawnMenuBurst(osLocalPt, noteCol, true);
            }

            if (rawHandBursts || osLeftClicked || osRightClicked)
            {
                _menuCursorPulse = 1f;
            }
            else
            {
                _menuCursorPulse = Mathf.Max(0f, _menuCursorPulse - Time.unscaledDeltaTime * 7f);
            }

            _menuCursorRect.localScale = Vector3.one * (1f + _menuCursorPulse * 0.30f);
            _menuCursorImg.color = _menuCursorColor;
            if (!_menuCursorImg.gameObject.activeSelf) _menuCursorImg.gameObject.SetActive(true);
            ApplyHiddenOsCursor(false);

            if (_captureTarget == CaptureTarget.None && !osLeftDown && (osRightDown || _osRightVirtualPressing))
            {
                DispatchVirtualPointerUI(osScreenPos, osRightDown);
                _osRightVirtualPressing = osRightDown;
            }
            else if (_osRightVirtualPressing)
            {
                DispatchVirtualPointerUI(osScreenPos, false);
                _osRightVirtualPressing = false;
            }
        }

        private bool SpawnMenuClickBurstsForHands(
            Vector2 canvasPos,
            bool hasLeft,
            MouseDeviceState leftState,
            bool distinctRight,
            MouseDeviceState rightState)
        {
            bool spawned = false;
            if (hasLeft)
            {
                if (leftState.RightClickedThisFrame)
                {
                    SpawnMenuBurst(canvasPos, MenuCyanNoteColor, false);
                    spawned = true;
                }
                if (leftState.LeftClickedThisFrame)
                {
                    SpawnMenuBurst(canvasPos, MenuCyanNoteColor, true);
                    spawned = true;
                }
            }
            if (distinctRight)
            {
                if (rightState.LeftClickedThisFrame)
                {
                    SpawnMenuBurst(canvasPos, MenuYellowNoteColor, false);
                    spawned = true;
                }
                if (rightState.RightClickedThisFrame)
                {
                    SpawnMenuBurst(canvasPos, MenuYellowNoteColor, true);
                    spawned = true;
                }
            }
            return spawned;
        }

        private void SpawnMenuBurst(Vector2 canvasPos, Color color, bool isStar)
        {
            if (_menuBurstLayer == null) return;
            Sprite sprite = isStar ? _menuThinStarSprite : _menuThinRingSprite;
            if (sprite == null) return;

            float baseSize = 76f;
            float burstSize = isStar ? baseSize * 1.16f : baseSize;
            var img = CreateImage("MenuBurst", _menuBurstLayer, sprite, new Color(color.r, color.g, color.b, 0.85f));
            img.raycastTarget = false;
            img.rectTransform.anchoredPosition = canvasPos;
            img.rectTransform.sizeDelta = new Vector2(burstSize, burstSize);
            img.rectTransform.localScale = Vector3.one * 0.5f;
            _menuBursts.Add(new MenuBurstRing
            {
                Rect = img.rectTransform,
                Image = img,
                Elapsed = 0f,
                Duration = 0.24f,
                BaseColor = new Color(color.r, color.g, color.b, 0.85f)
            });
        }

        private void UpdateMenuBursts()
        {
            for (int i = _menuBursts.Count - 1; i >= 0; i--)
            {
                var b = _menuBursts[i];
                b.Elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(b.Elapsed / b.Duration);
                if (t >= 1f)
                {
                    if (b.Rect != null) Destroy(b.Rect.gameObject);
                    _menuBursts.RemoveAt(i);
                    continue;
                }
                b.Rect.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.55f, 1f - (1f - t) * (1f - t));
                var c = b.BaseColor;
                c.a *= (1f - t);
                b.Image.color = c;
            }
        }

        private void ClearMenuBursts()
        {
            for (int i = 0; i < _menuBursts.Count; i++)
            {
                if (_menuBursts[i].Rect != null) Destroy(_menuBursts[i].Rect.gameObject);
            }
            _menuBursts.Clear();
        }

        private void DispatchVirtualPointerUI(Vector2 screenPos, bool primaryDown)
        {
            if (_canvasRaycaster == null) return;
            EnsureVirtualPointerReady();
            if (_virtualPointerData == null) return;

            Vector2 prevPos = _virtualPointerData.position;
            _virtualPointerData.Reset();
            _virtualPointerData.pointerId = -1;
            _virtualPointerData.position = screenPos;
            _virtualPointerData.delta = screenPos - prevPos;
            _virtualPointerData.button = PointerEventData.InputButton.Left;

            _virtualRaycastResults.Clear();
            _canvasRaycaster.Raycast(_virtualPointerData, _virtualRaycastResults);

            RaycastResult topHit = _virtualRaycastResults.Count > 0 ? _virtualRaycastResults[0] : default;
            _virtualPointerData.pointerCurrentRaycast = topHit;
            GameObject hitGo = topHit.gameObject;

            GameObject newHover = hitGo != null ? ExecuteEvents.GetEventHandler<IPointerEnterHandler>(hitGo) : null;
            if (newHover != _virtualHoveredGo)
            {
                if (_virtualHoveredGo != null)
                {
                    ExecuteEvents.Execute(_virtualHoveredGo, _virtualPointerData, ExecuteEvents.pointerExitHandler);
                }
                _virtualHoveredGo = newHover;
                if (_virtualHoveredGo != null)
                {
                    ExecuteEvents.Execute(_virtualHoveredGo, _virtualPointerData, ExecuteEvents.pointerEnterHandler);
                }
            }

            if (!_virtualPrimaryDown && primaryDown)
            {
                _virtualPointerData.pressPosition = screenPos;
                _virtualPointerData.pointerPressRaycast = topHit;
                _virtualPointerData.eligibleForClick = true;

                if (hitGo != null)
                {
                    _virtualPressedGo = ExecuteEvents.ExecuteHierarchy(hitGo, _virtualPointerData, ExecuteEvents.pointerDownHandler);
                    _virtualClickGo = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hitGo);
                    _virtualDragGo = ExecuteEvents.GetEventHandler<IDragHandler>(hitGo);
                    if (_virtualPressedGo == null)
                    {
                        _virtualPressedGo = _virtualClickGo ?? _virtualDragGo;
                    }
                    if (_virtualDragGo != null)
                    {
                        ExecuteEvents.Execute(_virtualDragGo, _virtualPointerData, ExecuteEvents.initializePotentialDrag);
                        ExecuteEvents.Execute(_virtualDragGo, _virtualPointerData, ExecuteEvents.beginDragHandler);
                    }
                }
                else
                {
                    _virtualPressedGo = null;
                    _virtualClickGo = null;
                    _virtualDragGo = null;
                }
            }
            else if (_virtualPrimaryDown && primaryDown)
            {
                if (_virtualDragGo != null)
                {
                    _virtualPointerData.dragging = true;
                    ExecuteEvents.Execute(_virtualDragGo, _virtualPointerData, ExecuteEvents.dragHandler);
                }
            }
            else if (_virtualPrimaryDown && !primaryDown)
            {
                if (_virtualPressedGo != null)
                {
                    ExecuteEvents.Execute(_virtualPressedGo, _virtualPointerData, ExecuteEvents.pointerUpHandler);
                }
                if (hitGo != null && _virtualClickGo != null)
                {
                    GameObject curClick = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hitGo);
                    if (curClick == _virtualClickGo)
                    {
                        ExecuteEvents.Execute(_virtualClickGo, _virtualPointerData, ExecuteEvents.pointerClickHandler);
                    }
                }
                if (_virtualDragGo != null)
                {
                    ExecuteEvents.Execute(_virtualDragGo, _virtualPointerData, ExecuteEvents.endDragHandler);
                }
                _virtualPressedGo = null;
                _virtualClickGo = null;
                _virtualDragGo = null;
            }

            _virtualPrimaryDown = primaryDown;
        }

        private static bool TryGetMenuMouseState(out Vector2 screenPos, out bool leftDown, out bool rightDown, out bool leftClicked, out bool rightClicked)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                screenPos = Mouse.current.position.ReadValue();
                leftDown = Mouse.current.leftButton.isPressed;
                rightDown = Mouse.current.rightButton.isPressed || Mouse.current.middleButton.isPressed;
                leftClicked = Mouse.current.leftButton.wasPressedThisFrame;
                rightClicked = Mouse.current.rightButton.wasPressedThisFrame || Mouse.current.middleButton.wasPressedThisFrame;
                return true;
            }
            screenPos = Vector2.zero;
            leftDown = false;
            rightDown = false;
            leftClicked = false;
            rightClicked = false;
            return false;
#else
            screenPos = Input.mousePosition;
            leftDown = Input.GetMouseButton(0);
            rightDown = Input.GetMouseButton(1) || Input.GetMouseButton(2);
            leftClicked = Input.GetMouseButtonDown(0);
            rightClicked = Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
            return true;
#endif
        }

        private void HandleEscape()
        {
            if (_captureTarget != CaptureTarget.None)
            {
                _captureTarget = CaptureTarget.None;
                RefreshMouseAssignModalUI();
                RequestAutoRelock(12);
                return;
            }

            if (_modal != ModalType.None)
            {
                CloseModal();
                RequestAutoRelock(12);
                return;
            }

            if (_transitionPhase != TransitionPhase.None)
            {
                RequestAutoRelock(12);
                return;
            }

            if (_screen == ScreenState.Playing)
            {
                _rhythmController?.StopGame();
                RequestAutoRelock(12);
                ApplyMenuCursorLockForScreen(true);
                StartScreenTransition(ScreenState.SongSelect, CurrentSong, _selectedDifficulty);
            }
            else if (_screen == ScreenState.Result)
            {
                RequestAutoRelock(12);
                StartScreenTransition(ScreenState.SongSelect, CurrentSong, _selectedDifficulty);
            }
            else if (_screen == ScreenState.SongSelect)
            {
                RequestAutoRelock(12);
                StartScreenTransition(ScreenState.Title, CurrentSong, _selectedDifficulty);
            }
            else
            {
#if UNITY_EDITOR
                _editorExplicitEscUnlock = true;
                _relockRetryFrames = 0;
                _pendingRelockOnRelease = false;
                DeactivateVirtualMenuPointer();
                RestoreOsCursor();
                if (_menuCursorImg != null) _menuCursorImg.gameObject.SetActive(false);
#endif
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

        private static bool IsSecretUnlockKeysHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.sKey.isPressed && Keyboard.current.aKey.isPressed;
#else
            return Input.GetKey(KeyCode.S) && Input.GetKey(KeyCode.A);
#endif
        }

        private static bool IsSecretLockKeyHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.dKey.isPressed;
#else
            return Input.GetKey(KeyCode.D);
#endif
        }

        private void EnsureEventSystem()
        {
            var existing = FindAnyObjectByType<EventSystem>();
            if (existing != null)
            {
                _eventSystemInputModule = existing.GetComponent<BaseInputModule>();
                return;
            }
            var esGo = new GameObject("EventSystem");
            DontDestroyOnLoad(esGo);
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            _eventSystemInputModule = esGo.AddComponent<InputSystemUIInputModule>();
#else
            _eventSystemInputModule = esGo.AddComponent<StandaloneInputModule>();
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

            _canvasRaycaster = canvasGo.AddComponent<GraphicRaycaster>();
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

            var burstLayerGo = new GameObject("MenuBurstLayer");
            burstLayerGo.transform.SetParent(_canvasRect, false);
            _menuBurstLayer = burstLayerGo.AddComponent<RectTransform>();
            StretchFull(_menuBurstLayer);

            _menuCursorImg = CreateImage("MenuCrosshairCursor", _canvasRect, _crosshairSprite, _menuCursorColor);
            _menuCursorImg.raycastTarget = false;
            _menuCursorRect = _menuCursorImg.rectTransform;
            _menuCursorRect.anchorMin = new Vector2(0.5f, 0.5f);
            _menuCursorRect.anchorMax = new Vector2(0.5f, 0.5f);
            _menuCursorRect.pivot = new Vector2(0.5f, 0.5f);
            _menuCursorRect.sizeDelta = new Vector2(96f, 96f);
            _menuCursorImg.gameObject.SetActive(false);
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

            var titleBgFxGo = new GameObject("TitleBgFxLayer");
            titleBgFxGo.transform.SetParent(_titlePanel.transform, false);
            var titleBgFxRect = titleBgFxGo.AddComponent<RectTransform>();
            StretchFull(titleBgFxRect);
            _titleBgFx = new SelectBackgroundController(titleBgFxRect, true, 0.40f);

            var titleLogoImg = CreateImage("TitleLogo", _titlePanel.transform, _titleLogoSprite, Color.white);
            titleLogoImg.rectTransform.anchoredPosition = new Vector2(0f, 158f);
            float logoW = 760f;
            float logoH = _titleLogoSprite != null
                ? logoW * (_titleLogoSprite.rect.height / Mathf.Max(1f, _titleLogoSprite.rect.width))
                : 183f;
            titleLogoImg.rectTransform.sizeDelta = new Vector2(logoW, logoH);
            titleLogoImg.preserveAspect = true;
            titleLogoImg.raycastTarget = false;

            _titleDoubleClickImage = CreateImage("DoubleClickToStart", _titlePanel.transform, _titleDoubleClickSprite, Color.white);
            _titleDoubleClickImage.rectTransform.anchoredPosition = new Vector2(0f, -313f);
            float dcH = 39f;
            float dcW = _titleDoubleClickSprite != null
                ? dcH * (_titleDoubleClickSprite.rect.width / Mathf.Max(1f, _titleDoubleClickSprite.rect.height))
                : 438f;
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

        private void SelectRandomSongForTitleEntry()
        {
            ReloadSongList();
            if (_songs != null && _songs.Count > 0)
            {
                _selectedSongIndex = UnityEngine.Random.Range(0, _songs.Count);
                if (CurrentSong != null && !CurrentSong.hidden)
                {
                    _lastNonHiddenSongId = CurrentSong.id;
                    PlayerPrefs.SetString(LastSongIdKey, CurrentSong.id);
                }
            }
        }

        private void UpdateTitleScreen()
        {
            _titleBgFx?.Tick(Time.unscaledDeltaTime);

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
                    SelectRandomSongForTitleEntry();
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

            var bgFxGo = new GameObject("SelectBgFxLayer");
            bgFxGo.transform.SetParent(_songSelectPanel.transform, false);
            var bgFxRect = bgFxGo.AddComponent<RectTransform>();
            StretchFull(bgFxRect);
            _selectBgFx = new SelectBackgroundController(bgFxRect);

            // Top-center Difficulty Selector: ◀ [ Difficulty Box ] ▶
            _diffPrevBtn = CreateIconButton(
                "DiffPrevBtn",
                _songSelectPanel.transform,
                _roundedTriSprite,
                new Vector2(-305f, 446f),
                new Vector2(108f, 108f),
                CyanArrowColor,
                180f
            );
            _diffPrevBtn.onClick.AddListener(() => CycleDifficulty(-1));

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

            _diffNextBtn = CreateIconButton(
                "DiffNextBtn",
                _songSelectPanel.transform,
                _roundedTriSprite,
                new Vector2(305f, 446f),
                new Vector2(108f, 108f),
                YellowArrowColor,
                0f
            );
            _diffNextBtn.onClick.AddListener(() => CycleDifficulty(1));

            // Song title & BPM info between top difficulty box and center octagram jacket
            _selectedSongTitleText = CreateText(
                "SelectedSongTitle",
                _songSelectPanel.transform,
                "ティルリア <BPM 136>",
                new Vector2(0f, 314f),
                new Vector2(1400f, 76f),
                52,
                Color.white,
                FontStyle.Normal,
                TextAnchor.MiddleCenter
            );
            _selectedSongTitleText.font = _quanticoBoldFont;
            _selectedSongTitleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var titleShadow = _selectedSongTitleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            titleShadow.effectDistance = new Vector2(6f, -6f);

            // Center Song Carousel: [PrevJacket] [CenterJacket] [NextJacket] inside CarouselLayer, with arrows above
            var carouselLayer = CreatePanel("CarouselLayer", _songSelectPanel.transform);

            _outgoingJacketSlot = BuildJacketDisplay("OutgoingSongJacket", carouselLayer.transform, new Vector2(0f, CarouselY), 454f, 408f);
            _outgoingJacketRoot = _outgoingJacketSlot.Root;
            _outgoingJacketSlot.FrameImg.raycastTarget = false;
            _outgoingJacketGroup = _outgoingJacketRoot.gameObject.AddComponent<CanvasGroup>();
            _outgoingJacketGroup.blocksRaycasts = false;
            _outgoingJacketGroup.interactable = false;
            _outgoingJacketRoot.gameObject.SetActive(false);

            _leftJacketSlot = BuildJacketDisplay("PrevSongJacket", carouselLayer.transform, new Vector2(-CarouselSideX, CarouselY), 454f, 408f, true);
            _leftJacketRoot = _leftJacketSlot.Root;
            _leftJacketRoot.localScale = Vector3.one * CarouselSideScale;
            _leftJacketGroup = _leftJacketRoot.gameObject.AddComponent<CanvasGroup>();
            var leftCardBtn = _leftJacketRoot.gameObject.AddComponent<Button>();
            leftCardBtn.targetGraphic = _leftJacketSlot.FrameImg;
            leftCardBtn.onClick.AddListener(() => CycleSong(-1));

            _rightJacketSlot = BuildJacketDisplay("NextSongJacket", carouselLayer.transform, new Vector2(CarouselSideX, CarouselY), 454f, 408f, true);
            _rightJacketRoot = _rightJacketSlot.Root;
            _rightJacketRoot.localScale = Vector3.one * CarouselSideScale;
            _rightJacketGroup = _rightJacketRoot.gameObject.AddComponent<CanvasGroup>();
            var rightCardBtn = _rightJacketRoot.gameObject.AddComponent<Button>();
            rightCardBtn.targetGraphic = _rightJacketSlot.FrameImg;
            rightCardBtn.onClick.AddListener(() => CycleSong(1));

            _centerJacketSlot = BuildJacketDisplay("CenterSongJacket", carouselLayer.transform, new Vector2(0f, CarouselY), 454f, 408f);
            _centerJacketRoot = _centerJacketSlot.Root;
            _centerJacketGroup = _centerJacketRoot.gameObject.AddComponent<CanvasGroup>();

            var burstLayerGo = new GameObject("SecretUnlockBurstLayer");
            burstLayerGo.transform.SetParent(_songSelectPanel.transform, false);
            _secretBurstLayer = burstLayerGo.AddComponent<RectTransform>();
            StretchFull(_secretBurstLayer);

            var songPrevArrow = CreateIconButton(
                "SongPrevArrow",
                _songSelectPanel.transform,
                _roundedTriSprite,
                new Vector2(-715f, CarouselY),
                new Vector2(148f, 148f),
                CyanArrowColor,
                180f
            );
            songPrevArrow.onClick.AddListener(() => CycleSong(-1));

            var songNextArrow = CreateIconButton(
                "SongNextArrow",
                _songSelectPanel.transform,
                _roundedTriSprite,
                new Vector2(715f, CarouselY),
                new Vector2(148f, 148f),
                YellowArrowColor,
                0f
            );
            songNextArrow.onClick.AddListener(() => CycleSong(1));

            // Bottom gray corner caps behind the 4 slanted setting buttons (non-clickable) + 4 gapless blue buttons
            Color grayFill = new Color32(108, 114, 128, 255);
            Color grayBorder = new Color32(54, 58, 69, 255);
            var leftCornerSprite = ProceduralSprites.CreateBorderedParallelogramSprite(276, 320, 0f, 34f / 138f, 0f, 1f, 22f, grayFill, grayBorder);
            var rightCornerSprite = ProceduralSprites.CreateBorderedParallelogramSprite(276, 320, 104f / 138f, 1f, 0f, 1f, 22f, grayFill, grayBorder);

            var leftCornerCap = CreateImage("LeftCornerCap", _songSelectPanel.transform, leftCornerSprite, Color.white);
            leftCornerCap.rectTransform.anchoredPosition = new Vector2(-891f, -460f);
            leftCornerCap.rectTransform.sizeDelta = new Vector2(138f, 160f);
            leftCornerCap.raycastTarget = false;

            var rightCornerCap = CreateImage("RightCornerCap", _songSelectPanel.transform, rightCornerSprite, Color.white);
            rightCornerCap.rectTransform.anchoredPosition = new Vector2(891f, -460f);
            rightCornerCap.rectTransform.sizeDelta = new Vector2(138f, 160f);
            rightCornerCap.raycastTarget = false;

            Color tabFill = new Color32(0, 136, 255, 255);
            Color tabBorder = new Color32(0, 62, 116, 255);

            var leftSlantSprite = ProceduralSprites.CreateBorderedParallelogramSprite(896, 320, 0.0f, 344f / 448f, 104f / 448f, 1.0f, 22f, tabFill, tabBorder);
            var rightSlantSprite = ProceduralSprites.CreateBorderedParallelogramSprite(896, 320, 104f / 448f, 1.0f, 0.0f, 344f / 448f, 22f, tabFill, tabBorder);

            var volumeTabBtn = CreateSpriteButton("VolumeTabBtn", _songSelectPanel.transform, leftSlantSprite, "音量設定", new Vector2(-706f, -460f), new Vector2(448f, 160f), 38, new Vector2(-6f, 10f));
            volumeTabBtn.onClick.AddListener(() => OpenModal(ModalType.Volume));

            var sensTabBtn = CreateSpriteButton("SensitivityTabBtn", _songSelectPanel.transform, leftSlantSprite, "感度設定", new Vector2(-364f, -460f), new Vector2(448f, 160f), 38, new Vector2(-6f, 10f));
            sensTabBtn.onClick.AddListener(() => OpenModal(ModalType.Sensitivity));

            var speedTabBtn = CreateSpriteButton("NoteSpeedTabBtn", _songSelectPanel.transform, rightSlantSprite, "ノーツ速度", new Vector2(364f, -460f), new Vector2(448f, 160f), 38, new Vector2(6f, 10f));
            speedTabBtn.onClick.AddListener(() => OpenModal(ModalType.NoteSpeed));

            var assistTabBtn = CreateSpriteButton("AssistTabBtn", _songSelectPanel.transform, rightSlantSprite, "アシスト設定", new Vector2(706f, -460f), new Vector2(448f, 160f), 36, new Vector2(6f, 10f));
            assistTabBtn.onClick.AddListener(() => OpenModal(ModalType.AimAssist));

            // Center hexagon Start button overlapping the bottom bar
            var startHexBtn = CreateSpriteButton("HexStartBtn", _songSelectPanel.transform, _hexButtonSprite, "スタート", new Vector2(0f, -380f), new Vector2(500f, 320f), 88);
            startHexBtn.onClick.AddListener(() =>
            {
                PlayClickSfx();
                StartPlayTransition(false);
            });

            var autoPlaySprite = ProceduralSprites.CreateBorderedRoundedRectSprite(
                560, 152, 28f, 10f,
                new Color32(16, 26, 66, 238),
                new Color32(0, 232, 255, 255)
            );
            var autoPlayBtn = CreateSpriteButton(
                "AutoPlayBtn",
                _songSelectPanel.transform,
                autoPlaySprite,
                "Auto Play",
                new Vector2(740f, -296f),
                new Vector2(280f, 76f),
                34
            );
            var autoPlayLabel = autoPlayBtn.GetComponentInChildren<Text>();
            if (autoPlayLabel != null)
            {
                autoPlayLabel.font = _quanticoBoldFont;
                autoPlayLabel.fontStyle = FontStyle.Normal;
            }
            autoPlayBtn.onClick.AddListener(() =>
            {
                PlayClickSfx();
                StartPlayTransition(true);
            });

            _selectPermWarningBox = CreatePermissionWarningBox(_songSelectPanel.transform, new Vector2(0f, -225f));
        }

        private JacketSlot BuildJacketDisplay(
            string name,
            Transform parent,
            Vector2 pos,
            float starSize,
            float diamondSize,
            bool enableAlphaHit = false)
        {
            var rootGo = new GameObject(name);
            rootGo.transform.SetParent(parent, false);
            var rootRect = rootGo.AddComponent<RectTransform>();
            rootRect.anchoredPosition = pos;
            rootRect.sizeDelta = new Vector2(starSize, starSize);

            var starFrameImg = CreateImage("StarburstFrame", rootGo.transform, _octagramFrameSprite, Color.white);
            starFrameImg.rectTransform.sizeDelta = new Vector2(starSize, starSize);
            starFrameImg.raycastTarget = enableAlphaHit;
            if (enableAlphaHit)
            {
                EnableAlphaHitTest(starFrameImg);
            }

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

            var artImg = CreateImage("JacketArt", maskGo.transform, null, Color.white);
            artImg.rectTransform.sizeDelta = new Vector2(diamondSize, diamondSize);
            artImg.raycastTarget = false;

            var effectMaskGo = new GameObject("EffectMask");
            effectMaskGo.transform.SetParent(rootGo.transform, false);
            var effectMaskRect = effectMaskGo.AddComponent<RectTransform>();
            effectMaskRect.sizeDelta = new Vector2(diamondSize, diamondSize);
            var effectMaskImg = effectMaskGo.AddComponent<Image>();
            effectMaskImg.sprite = _diamondSprite;
            effectMaskImg.raycastTarget = false;
            var effectMask = effectMaskGo.AddComponent<Mask>();
            effectMask.showMaskGraphic = false;

            var effectImg = CreateImage("JacketEffect", effectMaskGo.transform, null, Color.white);
            effectImg.rectTransform.sizeDelta = new Vector2(starSize, starSize);
            effectImg.raycastTarget = false;

            var effect2Img = CreateImage("JacketEffect2", effectMaskGo.transform, null, Color.white);
            effect2Img.rectTransform.sizeDelta = new Vector2(starSize, starSize);
            effect2Img.raycastTarget = false;
            effectMaskGo.SetActive(false);

            return new JacketSlot
            {
                Root = rootRect,
                StarSize = starSize,
                DiamondSize = diamondSize,
                FrameImg = starFrameImg,
                MaskRect = maskRect,
                MaskImg = maskImg,
                MaskComp = mask,
                BackingImg = backingImg,
                ArtImg = artImg,
                EffectMaskGo = effectMaskGo,
                EffectMaskRect = effectMaskRect,
                EffectMaskImg = effectMaskImg,
                EffectImg = effectImg,
                EffectRect = effectImg.rectTransform,
                Effect2Img = effect2Img,
                Effect2Rect = effect2Img.rectTransform,
                EnableAlphaHit = enableAlphaHit,
                HasEffect = false,
                HasEffect2 = false
            };
        }

        private Sprite GetOrLoadCustomJacketSuffix(SongMetadata song, string suffix)
        {
            if (song == null || string.IsNullOrEmpty(song.id) || string.IsNullOrEmpty(suffix)) return null;
            string key = $"{song.id}:{suffix}";
            if (_jacketExtraCache.TryGetValue(key, out Sprite cached))
            {
                return cached;
            }
            Sprite loaded = ChartDatabase.TryLoadCustomJacketSuffix(song, suffix);
            _jacketExtraCache[key] = loaded;
            return loaded;
        }

        private AnimatedJacketData GetOrLoadCustomJacketAnim(SongMetadata song)
        {
            if (song == null || string.IsNullOrEmpty(song.id)) return null;
            if (_jacketAnimCache.TryGetValue(song.id, out AnimatedJacketData cached))
            {
                return cached;
            }
            AnimatedJacketData loaded = ChartDatabase.TryLoadCustomJacketAnimation(song);
            _jacketAnimCache[song.id] = loaded;
            return loaded;
        }

        private Sprite GetAnimatedJacketFrame(AnimatedJacketData anim, out int frameIndex)
        {
            int count = anim.Frames.Length;
            float dur = Mathf.Max(0.02f, anim.FrameDuration);
            frameIndex = Mathf.FloorToInt(_jacketAnimClock / dur) % count;
            if (frameIndex < 0) frameIndex += count;
            return anim.Frames[frameIndex];
        }

        private void UpdateJacketFrameAnim(JacketSlot slot)
        {
            if (slot == null || slot.ArtImg == null || slot.AnimData == null || slot.AnimData.Frames == null || slot.AnimData.Frames.Length == 0)
            {
                return;
            }
            Sprite frame = GetAnimatedJacketFrame(slot.AnimData, out int frameIdx);
            if (frameIdx != slot.LastAnimFrame)
            {
                slot.LastAnimFrame = frameIdx;
                slot.ArtImg.sprite = frame;
            }
        }

        private void ApplySongToJacketSlot(JacketSlot slot, SongMetadata song, Color tint)
        {
            if (slot == null) return;

            Sprite customFrame = GetOrLoadCustomJacketSuffix(song, "_frame");
            Sprite customMask = GetOrLoadCustomJacketSuffix(song, "_mask");
            Sprite customEffect = GetOrLoadCustomJacketSuffix(song, "_effect");
            Sprite customEffect2 = GetOrLoadCustomJacketSuffix(song, "_effect2");
            AnimatedJacketData anim = GetOrLoadCustomJacketAnim(song);
            slot.AnimData = anim;
            slot.LastAnimFrame = -1;
            Sprite artSprite;
            if (anim != null && anim.Frames != null && anim.Frames.Length > 0)
            {
                artSprite = GetAnimatedJacketFrame(anim, out int frameIdx);
                slot.LastAnimFrame = frameIdx;
            }
            else
            {
                artSprite = GetOrBuildJacketSprite(song);
            }

            bool useCustomShape = customFrame != null;
            Sprite frameSprite = useCustomShape ? customFrame : _octagramFrameSprite;

            if (slot.FrameImg != null)
            {
                slot.FrameImg.sprite = null;
                slot.FrameImg.alphaHitTestMinimumThreshold = 0f;
                slot.FrameImg.sprite = frameSprite;
                slot.FrameImg.color = tint;
                if (slot.EnableAlphaHit)
                {
                    EnableAlphaHitTest(slot.FrameImg);
                }
            }

            if (useCustomShape)
            {
                Vector2 fullSize = new Vector2(slot.StarSize, slot.StarSize);
                if (slot.MaskRect != null) slot.MaskRect.sizeDelta = fullSize;
                if (slot.MaskComp != null) slot.MaskComp.enabled = false;
                if (slot.MaskImg != null) slot.MaskImg.enabled = false;
                if (slot.BackingImg != null) slot.BackingImg.enabled = false;
                if (slot.ArtImg != null)
                {
                    slot.ArtImg.rectTransform.sizeDelta = fullSize;
                    slot.ArtImg.sprite = artSprite;
                    slot.ArtImg.color = tint;
                }
            }
            else
            {
                Vector2 diamondSize = new Vector2(slot.DiamondSize, slot.DiamondSize);
                if (slot.MaskRect != null) slot.MaskRect.sizeDelta = diamondSize;
                if (slot.MaskImg != null)
                {
                    slot.MaskImg.sprite = _diamondSprite;
                    slot.MaskImg.enabled = true;
                }
                if (slot.MaskComp != null) slot.MaskComp.enabled = true;
                if (slot.BackingImg != null)
                {
                    slot.BackingImg.rectTransform.sizeDelta = diamondSize;
                    slot.BackingImg.enabled = true;
                }
                if (slot.ArtImg != null)
                {
                    slot.ArtImg.rectTransform.sizeDelta = diamondSize;
                    slot.ArtImg.sprite = artSprite;
                    slot.ArtImg.color = tint;
                }
            }

            slot.HasEffect = customEffect != null;
            slot.HasEffect2 = customEffect2 != null;
            bool anyEffect = slot.HasEffect || slot.HasEffect2;
            if (slot.EffectMaskGo != null)
            {
                slot.EffectMaskGo.SetActive(anyEffect);
            }
            if (anyEffect)
            {
                Vector2 maskSize = useCustomShape
                    ? new Vector2(slot.StarSize, slot.StarSize)
                    : new Vector2(slot.DiamondSize, slot.DiamondSize);
                Sprite maskSprite = (useCustomShape && customMask != null) ? customMask : _diamondSprite;
                if (slot.EffectMaskRect != null) slot.EffectMaskRect.sizeDelta = maskSize;
                if (slot.EffectMaskImg != null) slot.EffectMaskImg.sprite = maskSprite;
                if (slot.EffectImg != null)
                {
                    slot.EffectImg.enabled = slot.HasEffect;
                    slot.EffectImg.sprite = customEffect;
                    slot.EffectImg.color = tint;
                }
                if (slot.EffectRect != null)
                {
                    slot.EffectRect.sizeDelta = new Vector2(slot.StarSize, slot.StarSize);
                    slot.EffectRect.anchoredPosition = Vector2.zero;
                }
                if (slot.Effect2Img != null)
                {
                    slot.Effect2Img.enabled = slot.HasEffect2;
                    slot.Effect2Img.sprite = customEffect2;
                    slot.Effect2Img.color = tint;
                }
                if (slot.Effect2Rect != null)
                {
                    slot.Effect2Rect.sizeDelta = new Vector2(slot.StarSize, slot.StarSize);
                    slot.Effect2Rect.anchoredPosition = Vector2.zero;
                }
            }
        }

        private static void ApplyJacketEffectBob(JacketSlot slot, float phase, bool active)
        {
            if (slot == null) return;
            if (!active || (!slot.HasEffect && !slot.HasEffect2))
            {
                if (slot.EffectRect != null) slot.EffectRect.anchoredPosition = Vector2.zero;
                if (slot.Effect2Rect != null) slot.Effect2Rect.anchoredPosition = Vector2.zero;
                return;
            }

            float omega = (Mathf.PI * 2f) / JacketEffectBobPeriod;
            float travel = slot.StarSize * JacketEffectBobTravelRatio;
            float yA = slot.HasEffect
                ? travel * 0.5f * (1f - Mathf.Cos(phase * omega))
                : 0f;
            float phaseB = Mathf.Max(0f, phase - JacketEffectLayerBDelay);
            float yB = slot.HasEffect2
                ? travel * 0.5f * (1f - Mathf.Cos(phaseB * omega))
                : 0f;
            if (slot.EffectRect != null) slot.EffectRect.anchoredPosition = new Vector2(0f, yA);
            if (slot.Effect2Rect != null) slot.Effect2Rect.anchoredPosition = new Vector2(0f, yB);
        }

        private static void UpdateJacketEffectBob(JacketSlot slot, ref float phase, bool active)
        {
            if (slot == null) return;
            if (!active || (!slot.HasEffect && !slot.HasEffect2))
            {
                phase = 0f;
                ApplyJacketEffectBob(slot, 0f, false);
                return;
            }

            phase += Time.deltaTime;
            ApplyJacketEffectBob(slot, phase, true);
        }

        private void CycleDifficulty(int delta)
        {
            int next = Mathf.Clamp((int)_selectedDifficulty + delta, 0, RhythmDifficultyInfo.Count - 1);
            if (next == (int)_selectedDifficulty) return;

            _selectedDifficulty = (RhythmDifficulty)next;
            PlayerPrefs.SetInt(LastDiffKey, (int)_selectedDifficulty);
            PlayClickSfx();
            _carouselPopAnim = 0.92f;
            RefreshSongSelectVisuals(false);
        }

        private void CycleSong(int delta)
        {
            if (_songs == null || _songs.Count == 0 || delta == 0) return;

            int oldCount = _songs.Count;
            int oldCur = Mathf.Clamp(_selectedSongIndex, 0, oldCount - 1);
            var exitingSong = delta > 0
                ? _songs[(oldCur - 1 + oldCount) % oldCount]
                : _songs[(oldCur + 1) % oldCount];

            ApplySongToJacketSlot(_outgoingJacketSlot, exitingSong, Color.white);
            ApplyJacketEffectBob(_outgoingJacketSlot, _centerEffectPhase, true);
            if (_outgoingJacketRoot != null)
            {
                _outgoingJacketRoot.gameObject.SetActive(true);
            }

            _selectedSongIndex = (_selectedSongIndex + delta) % oldCount;
            if (_selectedSongIndex < 0) _selectedSongIndex += oldCount;

            if (CurrentSong != null && !CurrentSong.hidden)
            {
                _lastNonHiddenSongId = CurrentSong.id;
                PlayerPrefs.SetString(LastSongIdKey, CurrentSong.id);
            }
            PlayClickSfx();
            _carouselSlideDir = delta > 0 ? -1 : 1;
            _carouselSlideTimer = 0f;
            _carouselPopAnim = 1f;
            RefreshSongSelectVisuals(false);
            ApplyCarouselSlideLayout(0f);
            if (_screen == ScreenState.SongSelect && _transitionPhase == TransitionPhase.None)
            {
                BeginSongPreview(CurrentSong, PreviewSwitchSilence);
            }
        }

        private void RefreshSongSelectVisuals(bool instantBg)
        {
            Color darkPanel = RhythmDifficultyInfo.GetSelectDarkPanelColor(_selectedDifficulty);
            Color outlineCol = RhythmDifficultyInfo.GetInnerBadgeColor(_selectedDifficulty);

            _targetSelectBgColor = RhythmDifficultyInfo.GetSelectBgColor(_selectedDifficulty);
            if (instantBg)
            {
                _currentSelectBgColor = _targetSelectBgColor;
                if (_selectBgImage != null) _selectBgImage.color = _currentSelectBgColor;
                if (_masterBgImage != null) _masterBgImage.color = _currentSelectBgColor;
            }
            _selectBgFx?.SetDifficulty(_selectedDifficulty, instantBg);

            if (_diffBoxBg != null) _diffBoxBg.color = darkPanel;
            if (_diffNameText != null) _diffNameText.text = RhythmDifficultyInfo.GetDisplayName(_selectedDifficulty);
            if (_diffNameOutlineOuter != null) _diffNameOutlineOuter.effectColor = outlineCol;
            if (_diffNameOutlineInner != null) _diffNameOutlineInner.effectColor = outlineCol;

            if (_diffPrevBtn != null) _diffPrevBtn.interactable = _selectedDifficulty > RhythmDifficulty.Stardust;
            if (_diffNextBtn != null) _diffNextBtn.interactable = _selectedDifficulty < RhythmDifficulty.Nova;

            if (_songs != null && _songs.Count > 0)
            {
                int count = _songs.Count;
                int curIdx = Mathf.Clamp(_selectedSongIndex, 0, count - 1);
                int prevIdx = (curIdx - 1 + count) % count;
                int nextIdx = (curIdx + 1) % count;

                var curSong = _songs[curIdx];
                var prevSong = _songs[prevIdx];
                var nextSong = _songs[nextIdx];

                ApplySongToJacketSlot(_centerJacketSlot, curSong, Color.white);
                ApplySongToJacketSlot(_leftJacketSlot, prevSong, Color.white);
                ApplySongToJacketSlot(_rightJacketSlot, nextSong, Color.white);
                ApplyJacketEffectBob(_centerJacketSlot, _centerEffectPhase, true);
                ApplyJacketEffectBob(_leftJacketSlot, _centerEffectPhase, true);
                ApplyJacketEffectBob(_rightJacketSlot, _centerEffectPhase, true);

                var chart = ChartDatabase.LoadChart(curSong, _selectedDifficulty);
                float bpm = chart != null && chart.bpm > 1f ? chart.bpm : curSong.bpm;
                string title = !string.IsNullOrEmpty(curSong.title) ? curSong.title : curSong.id;

                if (_selectedSongTitleText != null)
                {
                    string displayLine = $"{title} <BPM {bpm:0.#}>";
                    _selectedSongTitleText.text = displayLine;
                    bool asciiTitle = IsAsciiOnly(displayLine);
                    _selectedSongTitleText.font = asciiTitle ? _quanticoBoldFont : _uiFont;
                    _selectedSongTitleText.fontStyle = (!asciiTitle && !_uiFontIsPreBold) ? FontStyle.Bold : FontStyle.Normal;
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
            _selectBgFx?.Tick(Time.deltaTime);

            if (_carouselSlideDir != 0)
            {
                _carouselSlideTimer += Time.deltaTime;
                float rawT = Mathf.Clamp01(_carouselSlideTimer / CarouselSlideDuration);
                ApplyCarouselSlideLayout(rawT);
                if (rawT >= 1f)
                {
                    _carouselSlideDir = 0;
                    ResetCarouselToRest();
                }
            }
            else if (_carouselPopAnim < 1f)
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

            _centerEffectPhase += Time.deltaTime;
            ApplyJacketEffectBob(_centerJacketSlot, _centerEffectPhase, true);
            ApplyJacketEffectBob(_leftJacketSlot, _centerEffectPhase, true);
            ApplyJacketEffectBob(_rightJacketSlot, _centerEffectPhase, true);
            UpdateJacketFrameAnim(_centerJacketSlot);
            UpdateJacketFrameAnim(_leftJacketSlot);
            UpdateJacketFrameAnim(_rightJacketSlot);
            if (_carouselSlideDir != 0)
            {
                ApplyJacketEffectBob(_outgoingJacketSlot, _centerEffectPhase, true);
                UpdateJacketFrameAnim(_outgoingJacketSlot);
            }

            if (_modal == ModalType.None && _transitionPhase == TransitionPhase.None)
            {
                if (!_secretUnlocked && _hiddenSongs.Count > 0)
                {
                    _secretLockHoldTimer = 0f;
                    if (IsSecretUnlockKeysHeld())
                    {
                        _secretHoldTimer += Time.unscaledDeltaTime;
                        if (_secretHoldTimer >= SecretUnlockHoldDuration)
                        {
                            UnlockSecretSongs();
                        }
                    }
                    else
                    {
                        _secretHoldTimer = 0f;
                    }
                }
                else if (_secretUnlocked)
                {
                    _secretHoldTimer = 0f;
                    if (IsSecretLockKeyHeld())
                    {
                        _secretLockHoldTimer += Time.unscaledDeltaTime;
                        if (_secretLockHoldTimer >= SecretUnlockHoldDuration)
                        {
                            LockSecretSongs();
                        }
                    }
                    else
                    {
                        _secretLockHoldTimer = 0f;
                    }
                }
                else
                {
                    _secretHoldTimer = 0f;
                    _secretLockHoldTimer = 0f;
                }
            }
            else
            {
                _secretHoldTimer = 0f;
                _secretLockHoldTimer = 0f;
            }

            if (_rightJacketUnlockPopTimer > 0f && _carouselSlideDir == 0 && _rightJacketRoot != null)
            {
                _rightJacketUnlockPopTimer = Mathf.Max(0f, _rightJacketUnlockPopTimer - Mathf.Min(Time.unscaledDeltaTime, 0.05f));
                float p = 1f - (_rightJacketUnlockPopTimer / SecretUnlockPopDuration);
                float mult = p < 0.45f
                    ? Mathf.Lerp(0.78f, 1.06f, Mathf.SmoothStep(0f, 1f, p / 0.45f))
                    : Mathf.Lerp(1.06f, 1.0f, Mathf.SmoothStep(0f, 1f, (p - 0.45f) / 0.55f));
                _rightJacketRoot.localScale = Vector3.one * (CarouselSideScale * mult);
            }
            else if (_rightJacketUnlockPopTimer > 0f && _carouselSlideDir != 0)
            {
                _rightJacketUnlockPopTimer = 0f;
            }

            UpdateSecretUnlockEffects(Time.unscaledDeltaTime);

            if (_selectPermWarningBox != null)
            {
                _selectPermWarningBox.SetActive(!MultiMouseInput.HasPermission && _modal == ModalType.None);
            }
        }

        private void ResetCarouselToRest()
        {
            if (_outgoingJacketRoot != null) _outgoingJacketRoot.gameObject.SetActive(false);
            if (_leftJacketRoot != null)
            {
                _leftJacketRoot.anchoredPosition = new Vector2(-CarouselSideX, CarouselY);
                _leftJacketRoot.localScale = Vector3.one * CarouselSideScale;
            }
            if (_rightJacketRoot != null)
            {
                _rightJacketRoot.anchoredPosition = new Vector2(CarouselSideX, CarouselY);
                _rightJacketRoot.localScale = Vector3.one * CarouselSideScale;
            }
            if (_centerJacketRoot != null)
            {
                _centerJacketRoot.anchoredPosition = new Vector2(0f, CarouselY);
                _centerJacketRoot.localScale = Vector3.one;
                _centerJacketRoot.SetAsLastSibling();
            }
            if (_leftJacketGroup != null) _leftJacketGroup.alpha = 1f;
            if (_centerJacketGroup != null) _centerJacketGroup.alpha = 1f;
            if (_rightJacketGroup != null) _rightJacketGroup.alpha = 1f;
            if (_outgoingJacketGroup != null) _outgoingJacketGroup.alpha = 0f;
        }

        private void ApplyCarouselSlideLayout(float rawT)
        {
            if (rawT >= 1f || _carouselSlideDir == 0)
            {
                ResetCarouselToRest();
                return;
            }

            float e = 1f - Mathf.Pow(1f - rawT, 3f);
            if (_carouselSlideDir < 0)
            {
                // Carousel shifts left: Right -> Center, Center -> Left, Left -> Outgoing Left, New Right enters
                if (_centerJacketRoot != null)
                {
                    _centerJacketRoot.anchoredPosition = new Vector2(Mathf.Lerp(CarouselSideX, 0f, e), CarouselY);
                    _centerJacketRoot.localScale = Vector3.one * Mathf.Lerp(CarouselSideScale, 1f, e);
                }
                if (_leftJacketRoot != null)
                {
                    _leftJacketRoot.anchoredPosition = new Vector2(Mathf.Lerp(0f, -CarouselSideX, e), CarouselY);
                    _leftJacketRoot.localScale = Vector3.one * Mathf.Lerp(1f, CarouselSideScale, e);
                }
                if (_rightJacketRoot != null)
                {
                    _rightJacketRoot.anchoredPosition = new Vector2(Mathf.Lerp(CarouselOffX, CarouselSideX, e), CarouselY);
                    _rightJacketRoot.localScale = Vector3.one * Mathf.Lerp(CarouselOffScale, CarouselSideScale, e);
                }
                if (_outgoingJacketRoot != null)
                {
                    _outgoingJacketRoot.anchoredPosition = new Vector2(Mathf.Lerp(-CarouselSideX, -CarouselOffX, e), CarouselY);
                    _outgoingJacketRoot.localScale = Vector3.one * Mathf.Lerp(CarouselSideScale, CarouselOffScale, e);
                }

                if (_centerJacketGroup != null) _centerJacketGroup.alpha = 1f;
                if (_leftJacketGroup != null) _leftJacketGroup.alpha = 1f;
                if (_rightJacketGroup != null) _rightJacketGroup.alpha = Mathf.Lerp(0f, 1f, e);
                if (_outgoingJacketGroup != null) _outgoingJacketGroup.alpha = Mathf.Lerp(1f, 0f, e);

                if (_outgoingJacketRoot != null) _outgoingJacketRoot.SetAsFirstSibling();
                if (_rightJacketRoot != null) _rightJacketRoot.SetSiblingIndex(1);
                if (e < 0.45f)
                {
                    if (_centerJacketRoot != null) _centerJacketRoot.SetSiblingIndex(2);
                    if (_leftJacketRoot != null) _leftJacketRoot.SetAsLastSibling();
                }
                else
                {
                    if (_leftJacketRoot != null) _leftJacketRoot.SetSiblingIndex(2);
                    if (_centerJacketRoot != null) _centerJacketRoot.SetAsLastSibling();
                }
            }
            else
            {
                // Carousel shifts right: Left -> Center, Center -> Right, Right -> Outgoing Right, New Left enters
                if (_centerJacketRoot != null)
                {
                    _centerJacketRoot.anchoredPosition = new Vector2(Mathf.Lerp(-CarouselSideX, 0f, e), CarouselY);
                    _centerJacketRoot.localScale = Vector3.one * Mathf.Lerp(CarouselSideScale, 1f, e);
                }
                if (_rightJacketRoot != null)
                {
                    _rightJacketRoot.anchoredPosition = new Vector2(Mathf.Lerp(0f, CarouselSideX, e), CarouselY);
                    _rightJacketRoot.localScale = Vector3.one * Mathf.Lerp(1f, CarouselSideScale, e);
                }
                if (_leftJacketRoot != null)
                {
                    _leftJacketRoot.anchoredPosition = new Vector2(Mathf.Lerp(-CarouselOffX, -CarouselSideX, e), CarouselY);
                    _leftJacketRoot.localScale = Vector3.one * Mathf.Lerp(CarouselOffScale, CarouselSideScale, e);
                }
                if (_outgoingJacketRoot != null)
                {
                    _outgoingJacketRoot.anchoredPosition = new Vector2(Mathf.Lerp(CarouselSideX, CarouselOffX, e), CarouselY);
                    _outgoingJacketRoot.localScale = Vector3.one * Mathf.Lerp(CarouselSideScale, CarouselOffScale, e);
                }

                if (_centerJacketGroup != null) _centerJacketGroup.alpha = 1f;
                if (_rightJacketGroup != null) _rightJacketGroup.alpha = 1f;
                if (_leftJacketGroup != null) _leftJacketGroup.alpha = Mathf.Lerp(0f, 1f, e);
                if (_outgoingJacketGroup != null) _outgoingJacketGroup.alpha = Mathf.Lerp(1f, 0f, e);

                if (_outgoingJacketRoot != null) _outgoingJacketRoot.SetAsFirstSibling();
                if (_leftJacketRoot != null) _leftJacketRoot.SetSiblingIndex(1);
                if (e < 0.45f)
                {
                    if (_centerJacketRoot != null) _centerJacketRoot.SetSiblingIndex(2);
                    if (_rightJacketRoot != null) _rightJacketRoot.SetAsLastSibling();
                }
                else
                {
                    if (_rightJacketRoot != null) _rightJacketRoot.SetSiblingIndex(2);
                    if (_centerJacketRoot != null) _centerJacketRoot.SetAsLastSibling();
                }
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
            BuildVolumeModal();
            BuildSensitivityModal();
            BuildNoteSpeedModal();
            BuildAimAssistModal();
        }

        private void BuildMouseAssignModal()
        {
            _mouseAssignCard = CreateModalCard("MouseAssignCard", new Vector2(860f, 540f), "マウス認識");
            var t = _mouseAssignCard.transform;

            // Left mouse row
            _leftActivityDot = CreateImage("LeftDot", t, _circleSprite, new Color32(18, 0, 92, 255));
            _leftActivityDot.rectTransform.anchoredPosition = new Vector2(-368f, 122f);
            _leftActivityDot.rectTransform.sizeDelta = new Vector2(26f, 26f);

            CreateText("LeftTitle", t, "左マウス（水色）", new Vector2(-230f, 122f), new Vector2(230f, 48f), 26, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            _assignLeftDeviceText = CreateSettingsValueBox(t, "LeftDevBox", new Vector2(28f, 122f), new Vector2(300f, 52f), "未割り当て", 20, false);

            var assignLeftBtn = CreateSettingsActionButton(t, "AssignLeftBtn", "変更する", new Vector2(284f, 122f), new Vector2(164f, 54f), 22, true);
            assignLeftBtn.onClick.AddListener(() =>
            {
                _captureTarget = CaptureTarget.Left;
                _captureIgnoreTimer = 0.18f;
                RefreshMouseAssignModalUI();
            });

            // Right mouse row
            _rightActivityDot = CreateImage("RightDot", t, _circleSprite, new Color32(18, 0, 92, 255));
            _rightActivityDot.rectTransform.anchoredPosition = new Vector2(-368f, 48f);
            _rightActivityDot.rectTransform.sizeDelta = new Vector2(26f, 26f);

            CreateText("RightTitle", t, "右マウス（黄色）", new Vector2(-230f, 48f), new Vector2(230f, 48f), 26, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            _assignRightDeviceText = CreateSettingsValueBox(t, "RightDevBox", new Vector2(28f, 48f), new Vector2(300f, 52f), "未割り当て", 20, false);

            var assignRightBtn = CreateSettingsActionButton(t, "AssignRightBtn", "変更する", new Vector2(284f, 48f), new Vector2(164f, 54f), 22, true);
            assignRightBtn.onClick.AddListener(() =>
            {
                _captureTarget = CaptureTarget.Right;
                _captureIgnoreTimer = 0.18f;
                RefreshMouseAssignModalUI();
            });

            _assignCaptureHintText = CreateText("CaptureHint", t, "", new Vector2(0f, -18f), new Vector2(780f, 44f), 22, new Color32(255, 248, 160, 255), FontStyle.Bold, TextAnchor.MiddleCenter);

            var swapBtn = CreateSettingsActionButton(t, "SwapBtn", "左右を入れ替え", new Vector2(-145f, -82f), new Vector2(250f, 56f), 23, false);
            swapBtn.onClick.AddListener(() =>
            {
                MultiMouseInput.SwapLeftRight();
                RefreshMouseAssignModalUI();
            });

            var reinitBtn = CreateSettingsActionButton(t, "ReinitBtn", "マウス再検出", new Vector2(145f, -82f), new Vector2(250f, 56f), 23, false);
            reinitBtn.onClick.AddListener(() =>
            {
                MultiMouseInput.Initialize();
                RefreshMouseAssignModalUI();
            });

            var permBtn = CreateSettingsActionButton(t, "ModalPermBtn", "入力監視の権限 (Mac)", new Vector2(-280f, -184f), new Vector2(230f, 54f), 18, false);
            permBtn.onClick.AddListener(() =>
            {
                MultiMouseInput.RequestPermission();
                MultiMouseInput.Initialize();
                RefreshMouseAssignModalUI();
            });
            _modalPermBtnObj = permBtn.gameObject;

            var closeBtn = CreateSettingsOkButton(t, "CloseMouseModalBtn", new Vector2(0f, -184f));
            closeBtn.onClick.AddListener(CloseModal);
        }

        private void BuildVolumeModal()
        {
            _volumeCard = CreateModalCard("VolumeCard", new Vector2(800f, 500f), "音量設定");
            var t = _volumeCard.transform;

            CreateText("BgmVolTitle", t, "BGM", new Vector2(-98f, 98f), new Vector2(280f, 50f), 32, Color.white, FontStyle.Bold, TextAnchor.MiddleRight);
            _bgmVolumeValueText = CreateSettingsValueBox(t, "BgmVolVal", new Vector2(100f, 98f), new Vector2(100f, 50f), $"{Mathf.RoundToInt(_bgmVolumePercent)}", 32, true);
            var bgmUnit = CreateText("BgmVolUnit", t, "%", new Vector2(180f, 98f), new Vector2(50f, 50f), 32, Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
            bgmUnit.font = _resultFont;

            _bgmVolumeSlider = CreateSettingsSlider(t, new Vector2(0f, 44f), 0f, 100f, _bgmVolumePercent, true);
            _bgmVolumeSlider.onValueChanged.AddListener(val =>
            {
                _bgmVolumePercent = Mathf.Clamp(Mathf.Round(val), 0f, 100f);
                PlayerPrefs.SetFloat(BgmVolumeKey, _bgmVolumePercent);
                _bgmVolumeValueText.text = $"{Mathf.RoundToInt(_bgmVolumePercent)}";
                _rhythmController?.SetVolumeScales(BgmVolumeScale, SeVolumeScale);
            });

            CreateText("SeVolTitle", t, "SE", new Vector2(-98f, -30f), new Vector2(280f, 50f), 32, Color.white, FontStyle.Bold, TextAnchor.MiddleRight);
            _seVolumeValueText = CreateSettingsValueBox(t, "SeVolVal", new Vector2(100f, -30f), new Vector2(100f, 50f), $"{Mathf.RoundToInt(_seVolumePercent)}", 32, true);
            var seUnit = CreateText("SeVolUnit", t, "%", new Vector2(180f, -30f), new Vector2(50f, 50f), 32, Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
            seUnit.font = _resultFont;

            _seVolumeSlider = CreateSettingsSlider(t, new Vector2(0f, -82f), 0f, 100f, _seVolumePercent, true);
            _seVolumeSlider.onValueChanged.AddListener(val =>
            {
                _seVolumePercent = Mathf.Clamp(Mathf.Round(val), 0f, 100f);
                PlayerPrefs.SetFloat(SeVolumeKey, _seVolumePercent);
                _seVolumeValueText.text = $"{Mathf.RoundToInt(_seVolumePercent)}";
                _rhythmController?.SetVolumeScales(BgmVolumeScale, SeVolumeScale);
            });

            var resetBtn = CreateSettingsActionButton(t, "ResetVolumeBtn", "初期値", new Vector2(-265f, -174f), new Vector2(160f, 60f), 24, false);
            resetBtn.onClick.AddListener(() =>
            {
                _bgmVolumePercent = DefaultVolumePercent;
                _seVolumePercent = DefaultVolumePercent;
                PlayerPrefs.SetFloat(BgmVolumeKey, _bgmVolumePercent);
                PlayerPrefs.SetFloat(SeVolumeKey, _seVolumePercent);
                _bgmVolumeSlider.SetValueWithoutNotify(_bgmVolumePercent);
                _seVolumeSlider.SetValueWithoutNotify(_seVolumePercent);
                _bgmVolumeValueText.text = $"{Mathf.RoundToInt(DefaultVolumePercent)}";
                _seVolumeValueText.text = $"{Mathf.RoundToInt(DefaultVolumePercent)}";
                _rhythmController?.SetVolumeScales(BgmVolumeScale, SeVolumeScale);
            });

            var closeBtn = CreateSettingsOkButton(t, "CloseVolumeModalBtn", new Vector2(0f, -174f));
            closeBtn.onClick.AddListener(CloseModal);
        }

        private void BuildSensitivityModal()
        {
            _sensitivityCard = CreateModalCard("SensitivityCard", new Vector2(800f, 500f), "感度設定");
            var t = _sensitivityCard.transform;

            int initLeftLevel = SensitivityValueToLevel(_leftSensitivity);
            CreateText("LeftSensTitle", t, "左（水色）の感度", new Vector2(-96f, 98f), new Vector2(290f, 50f), 30, Color.white, FontStyle.Bold, TextAnchor.MiddleRight);
            _leftSensLabel = CreateSettingsValueBox(t, "LeftSensVal", new Vector2(114f, 98f), new Vector2(100f, 50f), $"{initLeftLevel}", 32, true);
            _leftSensSlider = CreateSettingsSlider(t, new Vector2(0f, 44f), 1f, 20f, initLeftLevel, true);
            _leftSensSlider.onValueChanged.AddListener(val =>
            {
                int level = Mathf.Clamp(Mathf.RoundToInt(val), 1, 20);
                _leftSensitivity = SensitivityLevelToValue(level);
                PlayerPrefs.SetFloat(LeftSensKey, _leftSensitivity);
                _leftSensLabel.text = $"{level}";
            });

            int initRightLevel = SensitivityValueToLevel(_rightSensitivity);
            CreateText("RightSensTitle", t, "右（黄色）の感度", new Vector2(-96f, -30f), new Vector2(290f, 50f), 30, Color.white, FontStyle.Bold, TextAnchor.MiddleRight);
            _rightSensLabel = CreateSettingsValueBox(t, "RightSensVal", new Vector2(114f, -30f), new Vector2(100f, 50f), $"{initRightLevel}", 32, true);
            _rightSensSlider = CreateSettingsSlider(t, new Vector2(0f, -82f), 1f, 20f, initRightLevel, true);
            _rightSensSlider.onValueChanged.AddListener(val =>
            {
                int level = Mathf.Clamp(Mathf.RoundToInt(val), 1, 20);
                _rightSensitivity = SensitivityLevelToValue(level);
                PlayerPrefs.SetFloat(RightSensKey, _rightSensitivity);
                _rightSensLabel.text = $"{level}";
            });

            var resetBtn = CreateSettingsActionButton(t, "ResetSensBtn", "初期値", new Vector2(-265f, -174f), new Vector2(160f, 60f), 24, false);
            resetBtn.onClick.AddListener(() =>
            {
                int defLevel = DefaultSensitivityLevel;
                _leftSensitivity = SensitivityLevelToValue(defLevel);
                _rightSensitivity = SensitivityLevelToValue(defLevel);
                PlayerPrefs.SetFloat(LeftSensKey, _leftSensitivity);
                PlayerPrefs.SetFloat(RightSensKey, _rightSensitivity);
                _leftSensSlider.SetValueWithoutNotify(defLevel);
                _rightSensSlider.SetValueWithoutNotify(defLevel);
                _leftSensLabel.text = $"{defLevel}";
                _rightSensLabel.text = $"{defLevel}";
            });

            var closeBtn = CreateSettingsOkButton(t, "CloseSensModalBtn", new Vector2(0f, -174f));
            closeBtn.onClick.AddListener(CloseModal);
        }

        private void BuildNoteSpeedModal()
        {
            _noteSpeedCard = CreateModalCard("NoteSpeedCard", new Vector2(800f, 500f), "ノーツ速度");
            var t = _noteSpeedCard.transform;

            int initSpeedLevel = NoteSpeedValueToLevel(_rhythmApproachSpeed);
            CreateText("NoteSpeedTitle", t, "ノーツ速度", new Vector2(-98f, 74f), new Vector2(260f, 50f), 32, Color.white, FontStyle.Bold, TextAnchor.MiddleRight);
            _noteSpeedValueText = CreateSettingsValueBox(t, "NoteSpeedVal", new Vector2(104f, 74f), new Vector2(110f, 52f), $"{initSpeedLevel}", 32, true);

            _noteSpeedSlider = CreateSettingsSlider(t, new Vector2(0f, 10f), 1f, 20f, initSpeedLevel, true);
            _noteSpeedSlider.onValueChanged.AddListener(val =>
            {
                int level = Mathf.Clamp(Mathf.RoundToInt(val), 1, 20);
                _rhythmApproachSpeed = NoteSpeedLevelToValue(level);
                PlayerPrefs.SetFloat(RhythmSpeedKey, _rhythmApproachSpeed);
                UpdateNoteSpeedLabel();
            });

            _noteSpeedLabel = CreateText("NoteSpeedLabel", t, "", new Vector2(0f, -56f), new Vector2(640f, 44f), 24, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);

            var resetBtn = CreateSettingsActionButton(t, "ResetSpeedBtn", "初期値", new Vector2(-265f, -174f), new Vector2(160f, 60f), 24, false);
            resetBtn.onClick.AddListener(() =>
            {
                int defLevel = DefaultNoteSpeedLevel;
                _rhythmApproachSpeed = NoteSpeedLevelToValue(defLevel);
                PlayerPrefs.SetFloat(RhythmSpeedKey, _rhythmApproachSpeed);
                _noteSpeedSlider.SetValueWithoutNotify(defLevel);
                UpdateNoteSpeedLabel();
            });

            var closeBtn = CreateSettingsOkButton(t, "CloseSpeedModalBtn", new Vector2(0f, -174f));
            closeBtn.onClick.AddListener(CloseModal);
        }

        private void BuildAimAssistModal()
        {
            _aimAssistCard = CreateModalCard("AimAssistCard", new Vector2(800f, 500f), "エイムアシスト");
            var t = _aimAssistCard.transform;

            int initTapLevel = PercentToAssistLevel(_tapAssistPercent);
            CreateText("TapAssistTitle", t, "タップアシスト", new Vector2(-98f, 98f), new Vector2(280f, 50f), 32, Color.white, FontStyle.Bold, TextAnchor.MiddleRight);
            _tapAssistValueText = CreateSettingsValueBox(t, "TapAssistVal", new Vector2(100f, 98f), new Vector2(100f, 50f), $"{initTapLevel}", 32, true);

            _tapAssistSlider = CreateSettingsSlider(t, new Vector2(0f, 44f), 0f, 5f, initTapLevel, true);
            _tapAssistSlider.onValueChanged.AddListener(val =>
            {
                int level = Mathf.Clamp(Mathf.RoundToInt(val), 0, 5);
                _tapAssistPercent = AssistLevelToPercent(level);
                PlayerPrefs.SetFloat(TapAssistKey, _tapAssistPercent);
                _tapAssistValueText.text = $"{level}";
            });

            int initLongLevel = PercentToAssistLevel(_longAssistPercent);
            CreateText("LongAssistTitle", t, "ロングアシスト", new Vector2(-98f, -30f), new Vector2(280f, 50f), 32, Color.white, FontStyle.Bold, TextAnchor.MiddleRight);
            _longAssistValueText = CreateSettingsValueBox(t, "LongAssistVal", new Vector2(100f, -30f), new Vector2(100f, 50f), $"{initLongLevel}", 32, true);

            _longAssistSlider = CreateSettingsSlider(t, new Vector2(0f, -82f), 0f, 5f, initLongLevel, true);
            _longAssistSlider.onValueChanged.AddListener(val =>
            {
                int level = Mathf.Clamp(Mathf.RoundToInt(val), 0, 5);
                _longAssistPercent = AssistLevelToPercent(level);
                PlayerPrefs.SetFloat(LongAssistKey, _longAssistPercent);
                _longAssistValueText.text = $"{level}";
            });

            var resetBtn = CreateSettingsActionButton(t, "ResetAssistBtn", "初期値", new Vector2(-265f, -174f), new Vector2(160f, 60f), 24, false);
            resetBtn.onClick.AddListener(() =>
            {
                int defLevel = DefaultAssistLevel;
                _tapAssistPercent = AssistLevelToPercent(defLevel);
                _longAssistPercent = AssistLevelToPercent(defLevel);
                PlayerPrefs.SetFloat(TapAssistKey, _tapAssistPercent);
                PlayerPrefs.SetFloat(LongAssistKey, _longAssistPercent);
                _tapAssistSlider.SetValueWithoutNotify(defLevel);
                _longAssistSlider.SetValueWithoutNotify(defLevel);
                _tapAssistValueText.text = $"{defLevel}";
                _longAssistValueText.text = $"{defLevel}";
            });

            var closeBtn = CreateSettingsOkButton(t, "CloseAimAssistModalBtn", new Vector2(0f, -174f));
            closeBtn.onClick.AddListener(CloseModal);
        }

        private GameObject CreateModalCard(string name, Vector2 size, string headerTitle)
        {
            bool hasCustomBg = _settingsCardBgSprite != null;
            var cardImg = CreateImage(
                name,
                _modalOverlayPanel.transform,
                hasCustomBg ? _settingsCardBgSprite : _roundedRectSprite,
                hasCustomBg ? Color.white : ModalCardColor
            );
            cardImg.type = Image.Type.Sliced;
            cardImg.rectTransform.anchoredPosition = Vector2.zero;
            cardImg.rectTransform.sizeDelta = size;
            // Absorb clicks inside card so backdrop button doesn't close modal accidentally
            cardImg.raycastTarget = true;

            CreateText(
                "Header",
                cardImg.transform,
                headerTitle,
                new Vector2(0f, size.y * 0.5f - 58f),
                new Vector2(size.x - 80f, 70f),
                48,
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
            _volumeCard.SetActive(type == ModalType.Volume);
            _sensitivityCard.SetActive(type == ModalType.Sensitivity);
            _noteSpeedCard.SetActive(type == ModalType.NoteSpeed);
            _aimAssistCard.SetActive(type == ModalType.AimAssist);

            if (type == ModalType.MouseAssign)
            {
                RefreshMouseAssignModalUI();
            }
            else if (type == ModalType.Volume)
            {
                _bgmVolumeSlider.SetValueWithoutNotify(_bgmVolumePercent);
                _seVolumeSlider.SetValueWithoutNotify(_seVolumePercent);
                _bgmVolumeValueText.text = $"{Mathf.RoundToInt(_bgmVolumePercent)}";
                _seVolumeValueText.text = $"{Mathf.RoundToInt(_seVolumePercent)}";
            }
            else if (type == ModalType.Sensitivity)
            {
                int leftLevel = SensitivityValueToLevel(_leftSensitivity);
                int rightLevel = SensitivityValueToLevel(_rightSensitivity);
                _leftSensSlider.SetValueWithoutNotify(leftLevel);
                _rightSensSlider.SetValueWithoutNotify(rightLevel);
                _leftSensLabel.text = $"{leftLevel}";
                _rightSensLabel.text = $"{rightLevel}";
            }
            else if (type == ModalType.NoteSpeed)
            {
                _noteSpeedSlider.SetValueWithoutNotify(NoteSpeedValueToLevel(_rhythmApproachSpeed));
                UpdateNoteSpeedLabel();
            }
            else if (type == ModalType.AimAssist)
            {
                int tapLevel = PercentToAssistLevel(_tapAssistPercent);
                int longLevel = PercentToAssistLevel(_longAssistPercent);
                _tapAssistSlider.SetValueWithoutNotify(tapLevel);
                _longAssistSlider.SetValueWithoutNotify(longLevel);
                _tapAssistValueText.text = $"{tapLevel}";
                _longAssistValueText.text = $"{longLevel}";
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

            _leftActivityDot.color = Color.Lerp(new Color32(18, 0, 92, 255), new Color32(0, 255, 242, 255), _leftActivityGlow);
            _rightActivityDot.color = Color.Lerp(new Color32(18, 0, 92, 255), new Color32(246, 255, 0, 255), _rightActivityGlow);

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
            if (_noteSpeedValueText != null)
            {
                _noteSpeedValueText.text = $"{NoteSpeedValueToLevel(_rhythmApproachSpeed)}";
            }
            if (_noteSpeedLabel == null) return;
            float baseTime = _rhythmController != null
                ? _rhythmController.GetBaseApproachTime(CurrentSong, _selectedDifficulty)
                : RhythmDifficultyInfo.GetDefaultApproachTime(_selectedDifficulty);
            float effTime = Mathf.Clamp(baseTime / Mathf.Clamp(_rhythmApproachSpeed, MinApproachSpeed, MaxApproachSpeed), 0.25f, 2.6f);
            _noteSpeedLabel.text = $"表示時間: {effTime:0.00}秒";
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
                _quanticoBoldFont,
                _uiFontIsPreBold
            );
            _rhythmController.SetVolumeScales(BgmVolumeScale, SeVolumeScale);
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

            // Top-left Song Title
            _resultSongTitleText = CreateText(
                "ResultSongTitle",
                _resultPanel.transform,
                string.Empty,
                new Vector2(-904f, 462f),
                new Vector2(820f, 68f),
                48,
                Color.white,
                FontStyle.Normal,
                TextAnchor.MiddleLeft
            );
            _resultSongTitleText.rectTransform.pivot = new Vector2(0f, 0.5f);
            _resultSongTitleText.rectTransform.anchoredPosition = new Vector2(-904f, 462f);
            _resultSongTitleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _resultSongTitleText.raycastTarget = false;

            // Left side: Song Jacket + Difficulty Label overlapping bottom tip of jacket
            _resultJacketSlot = BuildJacketDisplay(
                "ResultJacket",
                _resultPanel.transform,
                new Vector2(-430f, 83f),
                599f,
                538f
            );

            Sprite initDiffSprite = _diffEmblemSprites[0];
            float diffLabelH = 134f;
            float diffLabelW = initDiffSprite != null
                ? diffLabelH * (initDiffSprite.rect.width / Mathf.Max(1f, initDiffSprite.rect.height))
                : 594f;
            _resultDiffEmblem = CreateImage("ResultDiffEmblem", _resultPanel.transform, initDiffSprite, Color.white);
            _resultDiffEmblem.rectTransform.anchoredPosition = new Vector2(-430f, -215f);
            _resultDiffEmblem.rectTransform.sizeDelta = new Vector2(diffLabelW, diffLabelH);
            _resultDiffEmblem.preserveAspect = true;
            _resultDiffEmblem.raycastTarget = false;

            // Right side: Rank emblem inside crown diamond
            _rankSprites.TryGetValue("X", out var initialRankSprite);
            _resultRankImage = CreateImage("ResultRankImage", _resultPanel.transform, initialRankSprite, Color.white);
            _resultRankImage.rectTransform.anchoredPosition = new Vector2(480f, 294f);
            _resultRankImage.rectTransform.sizeDelta = new Vector2(118f, 114f);
            _resultRankImage.preserveAspect = true;
            _resultRankImage.raycastTarget = false;

            // Left small triangle: FC / AP badge (hidden when neither FC nor AP)
            _resultClearBadgeImage = CreateImage("ResultClearBadge", _resultPanel.transform, null, Color.white);
            _resultClearBadgeImage.rectTransform.anchoredPosition = new Vector2(324f, 206f);
            _resultClearBadgeImage.rectTransform.sizeDelta = new Vector2(114f, 76f);
            _resultClearBadgeImage.preserveAspect = true;
            _resultClearBadgeImage.raycastTarget = false;
            _resultClearBadgeImage.enabled = false;

            // Right small triangle: Max Combo count + "Combo" label
            _resultMaxComboValueText = CreateText(
                "ResultMaxComboValue",
                _resultPanel.transform,
                "0",
                new Vector2(635f, 224f),
                new Vector2(160f, 40f),
                32,
                Color.white,
                FontStyle.Normal,
                TextAnchor.MiddleCenter
            );
            _resultMaxComboValueText.font = _resultFont;
            _resultMaxComboValueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _resultMaxComboValueText.raycastTarget = false;

            var maxComboLabel = CreateText(
                "ResultMaxComboLabel",
                _resultPanel.transform,
                "Combo",
                new Vector2(635f, 188f),
                new Vector2(160f, 32f),
                24,
                Color.white,
                FontStyle.Normal,
                TextAnchor.MiddleCenter
            );
            maxComboLabel.font = _resultFont;
            maxComboLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            maxComboLabel.raycastTarget = false;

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
            backRect.anchoredPosition = new Vector2(636f, -430f);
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
            var gradImg = CreateImage("RotatingGradient", _sharedBorderRoot.transform, gradSprite, new Color(1f, 1f, 1f, 0.80f));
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
            if (string.IsNullOrEmpty(songId)) return null;
            if (_songs != null)
            {
                for (int i = 0; i < _songs.Count; i++)
                {
                    if (_songs[i].id == songId) return _songs[i];
                }
            }
            for (int i = 0; i < _hiddenSongs.Count; i++)
            {
                if (_hiddenSongs[i].id == songId) return _hiddenSongs[i];
            }
            return null;
        }

        private void OnRhythmFinished(RhythmResultData res)
        {
            var song = FindSongById(res.SongId) ?? CurrentSong;
            if (_isAutoPlaySession)
            {
                _isAutoPlaySession = false;
                RequestAutoRelock(12);
                ApplyMenuCursorLockForScreen(true);
                StartScreenTransition(ScreenState.SongSelect, song, res.Difficulty);
                return;
            }

            if (_resultBgImage != null)
            {
                _resultBgImage.sprite = _resultBgSprite != null ? _resultBgSprite : _softResultBgSprite;
            }

            if (_resultSongTitleText != null)
            {
                string songTitle = !string.IsNullOrEmpty(res.SongTitle)
                    ? res.SongTitle
                    : (song != null && !string.IsNullOrEmpty(song.title) ? song.title : (res.SongId ?? string.Empty));
                bool asciiTitle = IsAsciiOnly(songTitle);
                _resultSongTitleText.text = songTitle;
                _resultSongTitleText.font = asciiTitle ? _quanticoBoldFont : _uiFont;
                _resultSongTitleText.fontStyle = (!asciiTitle && !_uiFontIsPreBold) ? FontStyle.Bold : FontStyle.Normal;
            }

            ApplySongToJacketSlot(_resultJacketSlot, song, Color.white);
            _resultEffectPhase = 0f;
            if (_resultDiffEmblem != null)
            {
                Sprite diffSprite = _diffEmblemSprites[(int)res.Difficulty];
                _resultDiffEmblem.sprite = diffSprite;
                float h = 134f;
                float w = diffSprite != null
                    ? h * (diffSprite.rect.width / Mathf.Max(1f, diffSprite.rect.height))
                    : 594f;
                _resultDiffEmblem.rectTransform.sizeDelta = new Vector2(w, h);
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

            if (_resultClearBadgeImage != null)
            {
                bool isAllPerfect = res.TotalNotes > 0
                    && res.PerfectCount >= res.TotalNotes
                    && res.GreatCount == 0
                    && res.GoodCount == 0
                    && res.MissCount == 0;
                bool isFullCombo = !isAllPerfect
                    && res.TotalNotes > 0
                    && res.MissCount == 0
                    && (res.PerfectCount + res.GreatCount + res.GoodCount) >= res.TotalNotes;
                Sprite badgeSprite = isAllPerfect
                    ? _resultAllPerfectSprite
                    : (isFullCombo ? _resultFullComboSprite : null);
                _resultClearBadgeImage.sprite = badgeSprite;
                _resultClearBadgeImage.enabled = badgeSprite != null;
            }

            if (_resultMaxComboValueText != null) _resultMaxComboValueText.text = res.MaxCombo.ToString();

            if (_resultRateText != null) _resultRateText.text = $"{res.AchievementPercent:0.000}%";

            if (_resultPerfectValueText != null) _resultPerfectValueText.text = res.PerfectCount.ToString();
            if (_resultGreatValueText != null) _resultGreatValueText.text = res.GreatCount.ToString();
            if (_resultGoodValueText != null) _resultGoodValueText.text = res.GoodCount.ToString();
            if (_resultMissValueText != null) _resultMissValueText.text = res.MissCount.ToString();

            RequestAutoRelock(12);
            ApplyMenuCursorLockForScreen(true);
            StartScreenTransition(ScreenState.Result, song, res.Difficulty);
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

            _loadingJacketSlot = BuildJacketDisplay("LoadingJacket", _transitionRightRect, new Vector2(680f, -250f), 454f, 408f);
        }

        private void StartPlayTransition(bool autoPlay = false)
        {
            _isAutoPlaySession = autoPlay;
            StartScreenTransition(ScreenState.Playing, CurrentSong, _selectedDifficulty);
        }

        private void StartScreenTransition(ScreenState targetScreen, SongMetadata song, RhythmDifficulty difficulty)
        {
            if (_transitionPhase != TransitionPhase.None) return;

            FadeOutSongPreview();
            _transitionTargetScreen = targetScreen;
            if (_transitionLeftImg != null) _transitionLeftImg.color = RhythmDifficultyInfo.GetLoadingTopLeftColor(difficulty);
            if (_transitionRightImg != null) _transitionRightImg.color = RhythmDifficultyInfo.GetLoadingBottomRightColor(difficulty);
            ApplySongToJacketSlot(_loadingJacketSlot, song, Color.white);

            if (_transitionLeftRect != null) _transitionLeftRect.anchoredPosition = new Vector2(-RefWidth, 0f);
            if (_transitionRightRect != null) _transitionRightRect.anchoredPosition = new Vector2(RefWidth, 0f);

            if (_transitionPanel != null) _transitionPanel.SetActive(true);
            _transitionPhase = TransitionPhase.Closing;
            _transitionTimer = 0f;
        }

        private void UpdatePlayTransition()
        {
            _transitionTimer += Time.unscaledDeltaTime;
            UpdateJacketFrameAnim(_loadingJacketSlot);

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
                    RequestAutoRelock(8);
                    if (_screen == ScreenState.Playing)
                    {
                        ApplyHiddenOsCursor(true);
                        _rhythmController?.BeginCountdown();
                    }
                    else
                    {
                        ApplyMenuCursorLockForScreen(true);
                        if (_screen == ScreenState.SongSelect)
                        {
                            BeginSongPreview(CurrentSong, 0f);
                        }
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
                _sharedBorderRoot.SetActive(true);
            }

            if (next == ScreenState.Playing)
            {
                DeactivateVirtualMenuPointer();
                ClearMenuBursts();
                RequestAutoRelock(12);
                ApplyHiddenOsCursor(true);
            }
            else
            {
                _isAutoPlaySession = false;
                _rhythmController?.StopGame();
                RequestAutoRelock(12);
                ApplyMenuCursorLockForScreen(true);
            }

            if (next != ScreenState.SongSelect)
            {
                _secretHoldTimer = 0f;
                _secretLockHoldTimer = 0f;
                _rightJacketUnlockPopTimer = 0f;
                ClearSecretUnlockEffects();
                FadeOutSongPreview();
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
                _carouselSlideDir = 0;
                _centerEffectPhase = 0f;
                ResetCarouselToRest();
                if (_transitionPhase == TransitionPhase.None)
                {
                    BeginSongPreview(CurrentSong, 0f);
                }
            }
            else if (next == ScreenState.Playing)
            {
                if (_secretUnlocked)
                {
                    _lockSecretOnReturnToSelect = true;
                }
                bool waitForTransition = _transitionPhase != TransitionPhase.None;
                _rhythmController?.StartGame(CurrentSong, _selectedDifficulty, _rhythmApproachSpeed, waitForTransition, _isAutoPlaySession);
            }
            else if (next == ScreenState.Result)
            {
                _resultEffectPhase = 0f;
                _resultUnlockTimer = 0.8f;
                if (_resultBackToSelectBtn != null) _resultBackToSelectBtn.interactable = false;
            }
        }

        private void PlayClickSfx()
        {
            if (_popClip != null && _sfxSource != null)
            {
                _sfxSource.pitch = 1.08f;
                _sfxSource.PlayOneShot(_popClip, 0.7f * SeVolumeScale);
            }
        }

        private void BeginSongPreview(SongMetadata song, float silenceDelaySec)
        {
            if (_previewMusicSource != null)
            {
                _previewMusicSource.Stop();
                _previewMusicSource.volume = 0f;
            }

            if (song == null)
            {
                _previewSong = null;
                _previewClip = null;
                _previewState = PreviewState.Stopped;
                return;
            }

            _previewSong = song;
            _previewSongVolume = (song != null && song.volume > 0f) ? Mathf.Clamp(song.volume, 0.05f, 1.5f) : 1f;
            _previewDelayTimer = Mathf.Max(0f, silenceDelaySec);
            PreparePreviewClip();
            if (_previewClip == null)
            {
                _previewState = PreviewState.Stopped;
                return;
            }

            _previewState = silenceDelaySec > 0f ? PreviewState.DelayBeforeStart : PreviewState.WaitingForLoad;
        }

        private void PreparePreviewClip()
        {
            _previewClip = ChartDatabase.LoadSongAudio(_previewSong);
            if (_previewClip == null) return;

            if (_previewClip.loadState == AudioDataLoadState.Unloaded)
            {
                _previewClip.LoadAudioData();
            }

            float clipLen = Mathf.Max(1f, _previewClip.length);
            if (_previewSong.previewStart >= 0f && _previewSong.previewEnd > _previewSong.previewStart + 2f)
            {
                _previewStartSec = Mathf.Clamp(_previewSong.previewStart, 0f, Mathf.Max(0f, clipLen - 1f));
                _previewEndSec = Mathf.Clamp(_previewSong.previewEnd, _previewStartSec + 1f, Mathf.Max(_previewStartSec + 1f, clipLen - 0.05f));
            }
            else
            {
                _previewStartSec = Mathf.Clamp(clipLen * 0.45f, 0f, Mathf.Max(0f, clipLen - 4f));
                _previewEndSec = Mathf.Min(clipLen - 0.05f, _previewStartSec + 16f);
            }
        }

        private void FadeOutSongPreview()
        {
            if (_previewMusicSource != null && _previewMusicSource.isPlaying && _previewMusicSource.volume > 0.001f)
            {
                _previewFadeStartVol = _previewMusicSource.volume;
                _previewFadeTimer = 0f;
                _previewState = PreviewState.FadingOut;
            }
            else
            {
                if (_previewMusicSource != null)
                {
                    _previewMusicSource.Stop();
                    _previewMusicSource.volume = 0f;
                }
                _previewState = PreviewState.Stopped;
            }
        }

        private void UpdateSongSelectPreview()
        {
            if (_previewMusicSource == null) return;

            if (_previewState == PreviewState.FadingOut)
            {
                _previewFadeTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(_previewFadeTimer / PreviewStopFadeDuration);
                _previewMusicSource.volume = Mathf.Lerp(_previewFadeStartVol, 0f, t);
                if (t >= 1f)
                {
                    _previewMusicSource.Stop();
                    _previewMusicSource.volume = 0f;
                    _previewState = PreviewState.Stopped;
                }
                return;
            }

            if (_screen != ScreenState.SongSelect || _transitionPhase != TransitionPhase.None)
            {
                if (_previewState != PreviewState.Stopped)
                {
                    FadeOutSongPreview();
                }
                return;
            }

            if (_previewState == PreviewState.DelayBeforeStart)
            {
                _previewDelayTimer -= Time.unscaledDeltaTime;
                if (_previewDelayTimer <= 0f)
                {
                    _previewState = PreviewState.WaitingForLoad;
                }
            }

            if (_previewState == PreviewState.WaitingForLoad)
            {
                if (_previewClip == null || _previewClip.loadState == AudioDataLoadState.Failed)
                {
                    _previewState = PreviewState.Stopped;
                    return;
                }
                if (_previewClip.loadState == AudioDataLoadState.Loaded)
                {
                    _previewMusicSource.clip = _previewClip;
                    _previewMusicSource.time = _previewStartSec;
                    _previewMusicSource.volume = 0f;
                    _previewMusicSource.Play();
                    _previewState = PreviewState.Playing;
                }
            }

            if (_previewState == PreviewState.Playing)
            {
                if (_previewClip == null)
                {
                    _previewState = PreviewState.Stopped;
                    return;
                }

                float curTime = _previewMusicSource.isPlaying
                    ? (_previewMusicSource.timeSamples / (float)_previewClip.frequency)
                    : _previewEndSec;

                if (!_previewMusicSource.isPlaying || curTime >= _previewEndSec - 0.02f)
                {
                    _previewMusicSource.time = _previewStartSec;
                    if (!_previewMusicSource.isPlaying)
                    {
                        _previewMusicSource.Play();
                    }
                    _previewMusicSource.volume = 0f;
                    return;
                }

                float fadeIn = Mathf.Clamp01((curTime - _previewStartSec) / PreviewLoopFadeIn);
                float fadeOut = Mathf.Clamp01((_previewEndSec - curTime) / PreviewLoopFadeOut);
                _previewMusicSource.volume = PreviewMaxVolume * _previewSongVolume * BgmVolumeScale * Mathf.Min(fadeIn, fadeOut);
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

        private static Sprite LoadSlicedSpriteFromResources(string resourcePath, Vector4 border)
        {
            var baseSprite = LoadSpriteFromResources(resourcePath);
            if (baseSprite == null || baseSprite.texture == null) return null;
            return Sprite.Create(
                baseSprite.texture,
                baseSprite.rect,
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                border
            );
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

            if (_uiFontIsPreBold)
            {
                if (style == FontStyle.Bold) style = FontStyle.Normal;
                else if (style == FontStyle.BoldAndItalic) style = FontStyle.Italic;
            }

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

        private static bool IsAsciiOnly(string s)
        {
            if (string.IsNullOrEmpty(s)) return true;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] > 127) return false;
            }
            return true;
        }

        private static void EnableAlphaHitTest(Image img, float threshold = 0.5f)
        {
            if (img != null && img.sprite != null && img.sprite.texture != null && img.sprite.texture.isReadable)
            {
                try
                {
                    img.alphaHitTestMinimumThreshold = threshold;
                }
                catch (System.InvalidOperationException)
                {
                    // Texture is Crunch-compressed or otherwise disallows alpha hit testing
                }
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
            int fontSize,
            Vector2 labelOffset = default)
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

            var txt = CreateText("Label", go.transform, label, labelOffset, size, fontSize, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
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

        private Text CreateSettingsValueBox(Transform parent, string name, Vector2 pos, Vector2 size, string initialValue, int fontSize = 32, bool useQuantico = true)
        {
            var boxImg = CreateImage(name, parent, _settingsValueBoxSprite != null ? _settingsValueBoxSprite : _roundedRectSprite, _settingsValueBoxSprite != null ? Color.white : new Color32(18, 0, 92, 255));
            boxImg.type = Image.Type.Sliced;
            boxImg.rectTransform.anchoredPosition = pos;
            boxImg.rectTransform.sizeDelta = size;
            boxImg.raycastTarget = false;

            var txt = CreateText("Value", boxImg.transform, initialValue, Vector2.zero, size, fontSize, Color.white, useQuantico ? FontStyle.Normal : FontStyle.Bold, TextAnchor.MiddleCenter);
            if (useQuantico && _resultFont != null)
            {
                txt.font = _resultFont;
            }
            return txt;
        }

        private Slider CreateSettingsSlider(Transform parent, Vector2 pos, float minVal, float maxVal, float initialVal, bool wholeNumbers)
        {
            var root = new GameObject("SettingsSlider");
            root.transform.SetParent(parent, false);
            var rootRect = root.AddComponent<RectTransform>();
            rootRect.anchoredPosition = pos;
            rootRect.sizeDelta = new Vector2(600f, 60f);

            var slider = root.AddComponent<Slider>();
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.wholeNumbers = wholeNumbers;
            slider.direction = Slider.Direction.LeftToRight;
            slider.value = initialVal;

            var track = CreateImage("Background", root.transform, _settingsSliderTrackSprite != null ? _settingsSliderTrackSprite : _roundedRectSprite, _settingsSliderTrackSprite != null ? Color.white : new Color32(18, 0, 92, 255));
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.anchoredPosition = Vector2.zero;
            track.rectTransform.sizeDelta = new Vector2(0f, 30f);
            track.raycastTarget = true;

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(root.transform, false);
            var handleAreaRect = handleArea.AddComponent<RectTransform>();
            StretchFull(handleAreaRect);
            handleAreaRect.offsetMin = new Vector2(20f, 0f);
            handleAreaRect.offsetMax = new Vector2(-20f, 0f);

            var handle = CreateImage("Handle", handleArea.transform, _settingsSliderHandleSprite != null ? _settingsSliderHandleSprite : _circleSprite, _settingsSliderHandleSprite != null ? Color.white : new Color32(221, 1, 255, 255));
            handle.rectTransform.sizeDelta = new Vector2(100f, 0f);
            handle.raycastTarget = true;

            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            var colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.selectedColor = Color.white;
            slider.colors = colors;

            return slider;
        }

        private Button CreateSettingsOkButton(Transform parent, string name, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(300f, 90f);

            var img = go.AddComponent<Image>();
            img.sprite = _settingsButtonBgSprite != null ? _settingsButtonBgSprite : _roundedRectSprite;
            img.type = _settingsButtonBgSprite != null ? Image.Type.Simple : Image.Type.Sliced;
            img.color = _settingsButtonBgSprite != null ? Color.white : new Color32(221, 1, 255, 255);

            var btn = go.AddComponent<Button>();
            ApplyButtonColors(btn);

            var txt = CreateText("Label", go.transform, "OK!!", Vector2.zero, new Vector2(300f, 90f), 44, Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            if (_resultFont != null)
            {
                txt.font = _resultFont;
            }
            return btn;
        }

        private Button CreateSettingsActionButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, int fontSize, bool magenta = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var img = go.AddComponent<Image>();
            if (magenta && _settingsButtonBgSlicedSprite != null)
            {
                img.sprite = _settingsButtonBgSlicedSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 90f / Mathf.Max(1f, size.y);
                img.color = Color.white;
            }
            else if (!magenta && _settingsValueBoxSprite != null)
            {
                img.sprite = _settingsValueBoxSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.sprite = _roundedRectSprite;
                img.type = Image.Type.Sliced;
                img.color = magenta ? new Color32(221, 1, 255, 255) : new Color32(18, 0, 92, 255);
            }

            var btn = go.AddComponent<Button>();
            ApplyButtonColors(btn);

            CreateText("Label", go.transform, label, Vector2.zero, size, fontSize, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            return btn;
        }
    }
}
