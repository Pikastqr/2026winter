using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DoubleMouse
{
    public class RhythmGameController
    {
        private sealed class LongChevronItem
        {
            public Image Image;
            public float T;
        }

        private sealed class LongSegmentVisual
        {
            public GameObject SegRoot;
            public int Hand;
            public Vector2 PosA;
            public Vector2 PosB;
            public float TimeA;
            public float TimeB;
            public Image OuterImg;
            public Image InnerImg;
            public Image JointBridgeImg;
            public readonly List<LongChevronItem> Chevrons = new List<LongChevronItem>(8);
        }

        private sealed class LongMidMarker
        {
            public float Time;
            public GameObject RootObj;
            public RectTransform ApproachRect;
            public Image ApproachImage;
        }

        private sealed class LiveNote
        {
            public RhythmNoteData Data;
            public GameObject Root;
            public RectTransform ApproachRect;
            public Image ApproachImage;

            public RectTransform HeadRect;
            public Image HeadImage;

            // Legacy Long visual (longId <= 0)
            public readonly List<LongSegmentVisual> Segments = new List<LongSegmentVisual>(4);
            public readonly List<LongMidMarker> MidMarkers = new List<LongMidMarker>(4);
            public RectTransform TrackOrbRect;
            public Image TrackOrbImage;

            public bool JudgedStart;
            public bool Holding;
            public bool Finished;
            public float HoldBreakTimer;
            public float HoldTickAccum;
        }

        private sealed class LiveLongSpan
        {
            public int LongId;
            public int Hand;
            public float StartTime;
            public float EndTime;
            public bool StartJudged;
            public readonly List<RhythmNoteData> Nodes = new List<RhythmNoteData>(8);
            public readonly List<LongSegmentVisual> Segments = new List<LongSegmentVisual>(8);
            public RectTransform TrackOrbRect;
            public Image TrackOrbImage;
            public Image EndCriticalStarImage;
        }

        private sealed class FloatingJudge
        {
            public RectTransform Rect;
            public Image Image;
            public float Elapsed;
            public float Duration;
            public Vector2 StartPos;
        }

        private sealed class BurstRing
        {
            public RectTransform Rect;
            public Image Image;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        private sealed class SimPairLine
        {
            public LiveNote NoteA;
            public LiveNote NoteB;
            public bool AllowWhileNoteAHolding;
            public RectTransform LineRect;
            public Image LineImage;
        }

        private struct LayerSortItem
        {
            public Transform Transform;
            public float SortTime;
            public int Hand;
            public float EndTime;
            public int TieId;
        }

        private sealed class QuadGradientEffect : BaseMeshEffect
        {
            private Color _bl = Color.white;
            private Color _tl = Color.white;
            private Color _tr = Color.white;
            private Color _br = Color.white;

            public void SetCorners(Color bl, Color tl, Color tr, Color br)
            {
                _bl = bl;
                _tl = tl;
                _tr = tr;
                _br = br;
                if (graphic != null)
                {
                    graphic.SetVerticesDirty();
                }
            }

            public override void ModifyMesh(VertexHelper vh)
            {
                if (!IsActive() || graphic == null) return;
                Rect r = graphic.rectTransform.rect;
                float w = Mathf.Max(1e-4f, r.width);
                float h = Mathf.Max(1e-4f, r.height);
                UIVertex v = default;
                int count = vh.currentVertCount;
                for (int i = 0; i < count; i++)
                {
                    vh.PopulateUIVertex(ref v, i);
                    float tx = Mathf.Clamp01((v.position.x - r.xMin) / w);
                    float ty = Mathf.Clamp01((v.position.y - r.yMin) / h);
                    Color bot = Color.Lerp(_bl, _br, tx);
                    Color top = Color.Lerp(_tl, _tr, tx);
                    Color c = Color.Lerp(bot, top, ty);
                    v.color *= c;
                    vh.SetUIVertex(v, i);
                }
            }
        }

        // Playfield palette
        private static readonly Color PlayfieldBlack = Color.black;
        private static readonly Color NeonMagenta = new Color32(255, 0, 255, 255);
        private static readonly Color CyanNoteColor = new Color32(0, 255, 242, 255);
        private static readonly Color YellowNoteColor = new Color32(246, 255, 0, 255);
        private static readonly Color BlueCursorColor = new Color32(0, 128, 255, 255);
        private static readonly Color OrangeCursorColor = new Color32(255, 166, 50, 255);
        private static readonly Color BorderGradCyan = new Color32(0, 240, 255, 255);
        private static readonly Color BorderGradPink = new Color32(255, 0, 255, 255);
        private const float BorderGradSpan = 2400f;
        private const float EdgeGlowDuration = 0.28f;
        private const float EdgeGlowPeakAlpha = 0.06f;
        private const float EdgeGlowWidth = 104f;

        private const float PerfectWindow = 0.095f;
        private const float GreatWindow = 0.175f;
        private const float GoodWindow = 0.265f;
        private const float HitRadius = 174f;
        private const float LongFollowRadius = 192f;
        private const float LongOuterWidth = 119f;
        private const float LongInnerWidth = 84f;
        private const float ChevronSize = 72f;
        private const float ChevronSpacing = 70f;

        private const float ComboJumpDuration = 0.13f;
        private const float ComboJumpHeight = 16f;

        private const float TapAssistMaxLeadTime = 0.45f;
        private const float TapAssistChordSlack = 0.12f;
        private const float TapAssistMaxSlowFactor = 0.2f;
        private const float TapAssistRingVisualRadius = 124f * 0.455f;
        private const float TapAssistStarVisualRadius = 141f * 0.452f;
        private const float LongAssistMaxAngleDeg = 45f;
        private const float SmoothVelTau = 0.035f;

        private readonly RectTransform _canvasRect;
        private readonly GameObject _panel;
        private readonly Font _font;
        private readonly Font _quanticoFont;
        private readonly bool _fontIsPreBold;
        private readonly AudioSource _sfxSource;
        private readonly AudioSource _musicSource;
        private readonly AudioClip _popClip;
        private readonly AudioClip _critClip;
        private readonly AudioClip _finishClip;
        private readonly AudioClip _hitSfxClip;
        private readonly AudioSource[] _hitSfxPool = new AudioSource[3];
        private int _hitSfxVoiceIdx;
        private float _lastHitSfxTime = -10f;
        private const float HitSfxMinInterval = 0.020f;

        private readonly Sprite _crosshairSprite;
        private readonly Sprite _thickRingSprite;
        private readonly Sprite _thinRingSprite;
        private readonly Sprite _hollowStarSprite;
        private readonly Sprite _thinStarSprite;
        private readonly Sprite _triangleSprite;
        private readonly Sprite _cornerTriangleSprite;
        private readonly Sprite _capsuleSprite;
        private readonly Sprite _circleSprite;
        private readonly Sprite _judgePerfectSprite;
        private readonly Sprite _judgeGreatSprite;
        private readonly Sprite _judgeGoodSprite;
        private readonly Sprite _judgeMissSprite;
        private readonly Sprite _edgeGlowSprite;
        private readonly Sprite[] _countdownSprites = new Sprite[4];
        private readonly Sprite _finishAllPerfectSprite;
        private readonly Sprite _finishFullComboSprite;
        private readonly Sprite _finishSSprite;
        private readonly Sprite _finishASprite;
        private readonly Sprite _finishBSprite;
        private readonly Sprite _finishCSprite;
        private readonly Sprite _finishStarRedSprite;
        private readonly Sprite _finishStarCyanPinkSprite;
        private readonly Sprite _finishRayRedSprite;
        private readonly Sprite _finishRayCyanPinkSprite;
        private readonly Sprite _finishApStreakSprite;

        private RectTransform _longsLayer;
        private RectTransform _simLinesLayer;
        private RectTransform _notesLayer;
        private RectTransform _effectsLayer;

        private RectTransform _blueCrosshair;
        private RectTransform _orangeCrosshair;
        private RectTransform _blueLine;
        private RectTransform _orangeLine;

        private Text _hudSongTitleText;
        private Text _hudComboText;
        private RectTransform _hudComboRect;
        private Vector2 _comboBasePos;
        private Text _hudScoreText;
        private RectTransform _progressFill;
        private Image _cornerBLImg;
        private Image _cornerTRImg;
        private float _borderGradAngle;
        private Image _countdownDimOverlay;
        private GameObject _finishFxRoot;
        private readonly Image[] _finishRayImgs = new Image[3];
        private readonly RectTransform[] _finishRayRects = new RectTransform[3];
        private readonly Image[] _finishApStreakImgs = new Image[6];
        private readonly RectTransform[] _finishApStreakRects = new RectTransform[6];
        private readonly Image[] _finishStarImgs = new Image[6];
        private readonly RectTransform[] _finishStarRects = new RectTransform[6];
        private Image _countdownImage;
        private RectTransform _countdownImageRect;
        private Image _edgeGlowImg;
        private QuadGradientEffect _edgeGlowGrad;
        private float _edgeGlowTimer;
        private float _edgeGlowStrength;

        private AudioClip _songClip;
        private SongMetadata _currentSong;
        private DifficultyChart _currentChart;
        private RhythmDifficulty _currentDifficulty;

        private readonly List<LiveNote> _liveNotes = new List<LiveNote>(32);
        private readonly List<LiveLongSpan> _liveLongSpans = new List<LiveLongSpan>(16);
        private readonly List<SimPairLine> _simLines = new List<SimPairLine>(16);
        private readonly List<FloatingJudge> _judges = new List<FloatingJudge>(24);
        private readonly List<BurstRing> _bursts = new List<BurstRing>(24);
        private readonly List<Vector2> _tmpPathPoints = new List<Vector2>(8);
        private readonly List<LayerSortItem> _layerSortTmp = new List<LayerSortItem>(32);

        private const float CountdownInitialDelay = 0.50f;
        private const float CountdownStepDuration = 1.00f;
        private const float CountdownPostStartDelay = 1.00f;
        private const float CountdownTotalToSongStart = CountdownInitialDelay + 4f * CountdownStepDuration + CountdownPostStartDelay;
        private const float CountdownFadeInFrac = 0.30f;
        private const float CountdownFadeOutStartFrac = 0.65f;
        private const float CountdownDimFadeStart = CountdownInitialDelay + 3f * CountdownStepDuration + CountdownFadeOutStartFrac * CountdownStepDuration;
        private const float CountdownDimFadeDuration = 0.22f;
        private const float FinishBannerDuration = 1.20f;
        private const float FinishBannerFadeInFrac = 0.24f;
        private const float FinishBannerFadeOutStartFrac = 0.72f;
        private const float FinishBannerTargetHeight = 165f;
        private const float FinishBannerMaxWidth = 1160f;
        private const float SongSilenceThreshold = 0.002f;
        private const float SongSilencePostDelay = 0.05f;

        private int _nextSpawnIdx;
        private float _songTime;
        private float _effectiveApproachTime = 1.0f;
        private float _lastNoteEndTime;
        private bool _songStarted;
        private bool _isPlaying;
        private bool _waitingForTransition;
        private float _countdownElapsed;
        private bool _isFinishBannerActive;
        private float _finishBannerElapsed;
        private Sprite _finishBannerSprite;
        private RhythmResultData _pendingFinishResult;
        private bool _songSilentTimeComputed;
        private float _songSilentFinishTime;
        private float _bgmVolumeScale = 1f;
        private float _seVolumeScale = 1f;
        private bool _finishShowStars;
        private bool _finishShowFcRays;
        private bool _finishShowApStreaks;
        private bool _finishUseCyanPinkFx;
        private bool _autoPlay;
        private Vector2 _autoBlueLastPos;
        private float _autoBlueLastTime;
        private Vector2 _autoOrangeLastPos;
        private float _autoOrangeLastTime;

        private static readonly Vector2[] FinishStarTargets =
        {
            new Vector2(-1150f, 0f),
            new Vector2(1150f, 0f),
            new Vector2(-860f, 710f),
            new Vector2(860f, 710f),
            new Vector2(-860f, -710f),
            new Vector2(860f, -710f),
        };
        private static readonly float[] FinishStarBaseAngles = { 16f, -16f, 10f, -10f, -14f, 14f };
        private static readonly float[] FinishApStreakAngles = { 44f, 44f, 44f, 136f, 136f, 136f };
        private static readonly float[] FinishApStreakLaterals = { 58f, -14f, -92f, 58f, -14f, -92f };
        private static readonly float[] FinishApStreakLengths = { 980f, 900f, 760f, 980f, 900f, 760f };
        private static readonly float[] FinishApStreakWidths = { 16f, 14f, 12f, 16f, 14f, 12f };
        private static readonly float[] FinishApStreakDelays = { 0.00f, 0.05f, 0.10f, 0.02f, 0.07f, 0.12f };

        private Vector2 _bluePos;
        private Vector2 _orangePos;
        private Vector2 _blueSmoothVel;
        private Vector2 _orangeSmoothVel;
        private float _bluePulse;
        private float _orangePulse;

        private int _score;
        private int _scoreMilli;
        private int _totalScoreNotes;
        private int _perfectMilli;
        private int _greatMilli;
        private int _goodMilli;
        private int _allPerfectRemainderMilli;
        private int _combo;
        private int _maxCombo;
        private int _perfectCount;
        private int _greatCount;
        private int _goodCount;
        private int _missCount;

        // Non-jittery combo hop animation state
        private bool _isComboJumping;
        private float _comboJumpElapsed;
        private bool _pendingComboJump;

        public event Action<RhythmResultData> OnFinished;

        public RhythmGameController(
            RectTransform canvasRect,
            GameObject panel,
            Font font,
            AudioSource sfxSource,
            AudioSource musicSource,
            Sprite crosshairSprite,
            Sprite circleSprite,
            AudioClip popClip,
            AudioClip finishClip,
            Font quanticoFont = null,
            bool fontIsPreBold = false)
        {
            _canvasRect = canvasRect;
            _panel = panel;
            _font = font;
            _quanticoFont = quanticoFont ?? font;
            _fontIsPreBold = fontIsPreBold;
            _sfxSource = sfxSource;
            _musicSource = musicSource;
            _crosshairSprite = crosshairSprite;
            _circleSprite = circleSprite;
            _popClip = popClip;
            _finishClip = finishClip;

            _thickRingSprite = ProceduralSprites.CreateThickRingSprite(256, 0.255f, 0.455f);
            _thinRingSprite = ProceduralSprites.CreateThinRingSprite(256);
            _hollowStarSprite = ProceduralSprites.CreateHollowStarSprite(512);
            _thinStarSprite = ProceduralSprites.CreateThinHollowStarSprite(512);
            _triangleSprite = ProceduralSprites.CreateTriangleSprite(192);
            _cornerTriangleSprite = ProceduralSprites.CreateCornerTriangleSprite(256);
            _capsuleSprite = ProceduralSprites.CreateCapsuleSprite(256);
            _critClip = ProceduralSprites.CreateCritSound();
            _hitSfxClip = Resources.Load<AudioClip>("SFX/TapSfx") ?? popClip;

            for (int i = 0; i < _hitSfxPool.Length; i++)
            {
                var voice = sfxSource.gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.loop = false;
                voice.pitch = 1.0f;
                voice.volume = 0.78f;
                _hitSfxPool[i] = voice;
            }

            _judgePerfectSprite = LoadSpriteFromResources("UI/Judge_Perfect");
            _judgeGreatSprite = LoadSpriteFromResources("UI/Judge_Great");
            _judgeGoodSprite = LoadSpriteFromResources("UI/Judge_Good");
            _judgeMissSprite = LoadSpriteFromResources("UI/Judge_Miss");
            _edgeGlowSprite = ProceduralSprites.CreateAllSidesEdgeGlowSprite(480, 270, EdgeGlowWidth / 1860f, EdgeGlowWidth / 1020f);
            _countdownSprites[0] = LoadSpriteFromResources("UI/Countdown_3");
            _countdownSprites[1] = LoadSpriteFromResources("UI/Countdown_2");
            _countdownSprites[2] = LoadSpriteFromResources("UI/Countdown_1");
            _countdownSprites[3] = LoadSpriteFromResources("UI/Countdown_Start");
            _finishAllPerfectSprite = LoadSpriteFromResources("UI/Finish_AllPerfect");
            _finishFullComboSprite = LoadSpriteFromResources("UI/Finish_FullCombo");
            _finishSSprite = LoadSpriteFromResources("UI/Finish_S");
            _finishASprite = LoadSpriteFromResources("UI/Finish_A");
            _finishBSprite = LoadSpriteFromResources("UI/Finish_B");
            _finishCSprite = LoadSpriteFromResources("UI/Finish_C");
            _finishStarRedSprite = LoadSpriteFromResources("UI/FinishStar_Red");
            _finishStarCyanPinkSprite = LoadSpriteFromResources("UI/FinishStar_CyanPink");
            _finishRayRedSprite = ProceduralSprites.CreateGradientRaySprite(256, 32, new Color32(255, 224, 40, 255), new Color32(255, 64, 52, 255));
            _finishRayCyanPinkSprite = ProceduralSprites.CreateGradientRaySprite(256, 32, new Color32(236, 92, 255, 255), new Color32(0, 240, 255, 255));
            _finishApStreakSprite = ProceduralSprites.CreateGradientCapsuleSprite(512, 32, new Color32(0, 240, 255, 255), new Color32(236, 92, 255, 255));

            if (_quanticoFont != null)
            {
                const string warmChars = "0123456789.%:-ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
                _quanticoFont.RequestCharactersInTexture(warmChars, 184, FontStyle.Normal);
                _quanticoFont.RequestCharactersInTexture(warmChars, 100, FontStyle.Normal);
                _quanticoFont.RequestCharactersInTexture(warmChars, 88, FontStyle.Normal);
            }

            BuildPlayfield();
        }

        private void BuildPlayfield()
        {
            var bg = CreateImage("PlayfieldBlack", _panel.transform, null, PlayfieldBlack);
            StretchFull(bg.rectTransform);
            bg.raycastTarget = false;

            _edgeGlowImg = CreateImage("EdgeGlow", _panel.transform, _edgeGlowSprite, new Color(1f, 1f, 1f, 0f));
            _edgeGlowImg.raycastTarget = false;
            StretchFull(_edgeGlowImg.rectTransform);
            _edgeGlowImg.rectTransform.offsetMin = new Vector2(30f, 30f);
            _edgeGlowImg.rectTransform.offsetMax = new Vector2(-30f, -30f);
            _edgeGlowGrad = _edgeGlowImg.gameObject.AddComponent<QuadGradientEffect>();

            _longsLayer = CreateLayer("LongsLayer", _panel.transform);
            _simLinesLayer = CreateLayer("SimLinesLayer", _panel.transform);
            _notesLayer = CreateLayer("NotesLayer", _panel.transform);
            _effectsLayer = CreateLayer("EffectsLayer", _panel.transform);

            // Tether lines & crosshairs
            var blueLineImg = CreateImage("BlueTether", _panel.transform, null, BlueCursorColor);
            blueLineImg.raycastTarget = false;
            _blueLine = blueLineImg.rectTransform;
            _blueLine.pivot = new Vector2(0f, 0.5f);

            var orangeLineImg = CreateImage("OrangeTether", _panel.transform, null, OrangeCursorColor);
            orangeLineImg.raycastTarget = false;
            _orangeLine = orangeLineImg.rectTransform;
            _orangeLine.pivot = new Vector2(0f, 0.5f);

            var blueCrossImg = CreateImage("BlueCrosshair", _panel.transform, _crosshairSprite, BlueCursorColor);
            blueCrossImg.raycastTarget = false;
            _blueCrosshair = blueCrossImg.rectTransform;
            _blueCrosshair.sizeDelta = new Vector2(96f, 96f);

            var orangeCrossImg = CreateImage("OrangeCrosshair", _panel.transform, _crosshairSprite, OrangeCursorColor);
            orangeCrossImg.raycastTarget = false;
            _orangeCrosshair = orangeCrossImg.rectTransform;
            _orangeCrosshair.sizeDelta = new Vector2(96f, 96f);

            // Corner triangles synced with shared rotating border
            _cornerBLImg = CreateImage("CornerBL", _panel.transform, _cornerTriangleSprite, NeonMagenta);
            _cornerBLImg.raycastTarget = false;
            _cornerBLImg.rectTransform.anchorMin = Vector2.zero;
            _cornerBLImg.rectTransform.anchorMax = Vector2.zero;
            _cornerBLImg.rectTransform.pivot = Vector2.zero;
            _cornerBLImg.rectTransform.anchoredPosition = new Vector2(42f, 42f);
            _cornerBLImg.rectTransform.sizeDelta = new Vector2(104f, 104f);

            _cornerTRImg = CreateImage("CornerTR", _panel.transform, _cornerTriangleSprite, NeonMagenta);
            _cornerTRImg.raycastTarget = false;
            _cornerTRImg.rectTransform.anchorMin = Vector2.one;
            _cornerTRImg.rectTransform.anchorMax = Vector2.one;
            _cornerTRImg.rectTransform.pivot = Vector2.zero;
            _cornerTRImg.rectTransform.anchoredPosition = new Vector2(-42f, -42f);
            _cornerTRImg.rectTransform.sizeDelta = new Vector2(104f, 104f);
            _cornerTRImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);

            // Top progress bar under shared 30px border
            var progBg = CreateImage("ProgressBg", _panel.transform, null, new Color(1f, 1f, 1f, 0.14f));
            progBg.raycastTarget = false;
            progBg.rectTransform.anchorMin = new Vector2(0f, 1f);
            progBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            progBg.rectTransform.pivot = new Vector2(0f, 1f);
            progBg.rectTransform.anchoredPosition = new Vector2(30f, -30f);
            progBg.rectTransform.sizeDelta = new Vector2(-60f, 5f);

            var progFill = CreateImage("ProgressFill", progBg.transform, null, CyanNoteColor);
            progFill.raycastTarget = false;
            _progressFill = progFill.rectTransform;
            _progressFill.anchorMin = new Vector2(0f, 0f);
            _progressFill.anchorMax = new Vector2(0f, 1f);
            _progressFill.offsetMin = Vector2.zero;
            _progressFill.offsetMax = Vector2.zero;

            // Top HUD: Left = "SongTitle:Difficulty", Center = Combo number, Right = "0.000%"
            _hudSongTitleText = CreateText("SongHudTitle", _panel.transform, "ティルリア:Stardust", new Vector2(-910f, 474f), new Vector2(760f, 64f), 44, Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);
            _hudSongTitleText.rectTransform.pivot = new Vector2(0f, 0.5f);
            _hudSongTitleText.font = _quanticoFont;

            _comboBasePos = new Vector2(0f, 462f);
            _hudComboText = CreateText("ComboHud", _panel.transform, "0", _comboBasePos, new Vector2(340f, 100f), 92, Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
            _hudComboText.font = _quanticoFont;
            _hudComboRect = _hudComboText.rectTransform;

            _hudScoreText = CreateText("ScoreHud", _panel.transform, "0.000%", new Vector2(520f, 474f), new Vector2(520f, 64f), 50, Color.white, FontStyle.Normal, TextAnchor.MiddleRight);
            _hudScoreText.font = _quanticoFont;

            _countdownDimOverlay = CreateImage("CountdownDimOverlay", _panel.transform, null, new Color(0f, 0f, 0f, 0.5f));
            StretchFull(_countdownDimOverlay.rectTransform);
            _countdownDimOverlay.raycastTarget = false;
            _countdownDimOverlay.gameObject.SetActive(false);

            _finishFxRoot = new GameObject("FinishCelebrationFx");
            _finishFxRoot.transform.SetParent(_panel.transform, false);
            var fxRootRect = _finishFxRoot.AddComponent<RectTransform>();
            StretchFull(fxRootRect);

            for (int i = 0; i < _finishRayImgs.Length; i++)
            {
                var rayImg = CreateImage($"FinishRay_{i}", _finishFxRoot.transform, _finishRayCyanPinkSprite, Color.white);
                rayImg.raycastTarget = false;
                var rayRect = rayImg.rectTransform;
                rayRect.pivot = new Vector2(0f, 0.5f);
                rayRect.anchoredPosition = Vector2.zero;
                _finishRayImgs[i] = rayImg;
                _finishRayRects[i] = rayRect;
            }

            for (int i = 0; i < _finishApStreakImgs.Length; i++)
            {
                var streakImg = CreateImage($"FinishApStreak_{i}", _finishFxRoot.transform, _finishApStreakSprite, Color.white);
                streakImg.raycastTarget = false;
                var streakRect = streakImg.rectTransform;
                streakRect.pivot = new Vector2(0.5f, 0.5f);
                _finishApStreakImgs[i] = streakImg;
                _finishApStreakRects[i] = streakRect;
            }

            for (int i = 0; i < _finishStarImgs.Length; i++)
            {
                var starImg = CreateImage($"FinishStar_{i}", _finishFxRoot.transform, _finishStarCyanPinkSprite, Color.white);
                starImg.preserveAspect = true;
                starImg.raycastTarget = false;
                _finishStarImgs[i] = starImg;
                _finishStarRects[i] = starImg.rectTransform;
            }
            _finishFxRoot.SetActive(false);

            _countdownImage = CreateImage("CountdownImage", _panel.transform, null, Color.white);
            _countdownImage.preserveAspect = true;
            _countdownImage.raycastTarget = false;
            _countdownImageRect = _countdownImage.rectTransform;
            _countdownImage.gameObject.SetActive(false);
        }

        public float GetBaseApproachTime(SongMetadata song, RhythmDifficulty difficulty)
        {
            var chart = ChartDatabase.LoadChart(song, difficulty);
            return chart != null ? Mathf.Max(0.45f, chart.approachTime) : RhythmDifficultyInfo.GetDefaultApproachTime(difficulty);
        }

        public void StartGame(SongMetadata song, RhythmDifficulty difficulty, float approachSpeedMultiplier = 1.0f, bool waitForTransition = false, bool autoPlay = false)
        {
            CleanupLiveObjects();

            _autoPlay = autoPlay;
            _currentSong = song ?? new SongMetadata { id = "pikaMusic", title = "ティルリア", audioFile = "pikaMusic.wav" };
            _currentDifficulty = difficulty;
            _currentChart = ChartDatabase.LoadChart(_currentSong, difficulty);
            _songClip = ChartDatabase.LoadSongAudio(_currentSong);

            float baseApproach = _currentChart != null ? Mathf.Max(0.45f, _currentChart.approachTime) : RhythmDifficultyInfo.GetDefaultApproachTime(difficulty);
            float mult = Mathf.Clamp(approachSpeedMultiplier, 0.5f, 2.5f);
            _effectiveApproachTime = Mathf.Clamp(baseApproach / mult, 0.25f, 2.6f);

            _score = 0;
            _scoreMilli = 0;
            _totalScoreNotes = 0;
            _perfectMilli = 0;
            _greatMilli = 0;
            _goodMilli = 0;
            _allPerfectRemainderMilli = 0;
            _combo = 0;
            _maxCombo = 0;
            _perfectCount = 0;
            _greatCount = 0;
            _goodCount = 0;
            _missCount = 0;

            _isComboJumping = false;
            _comboJumpElapsed = 0f;
            _pendingComboJump = false;
            if (_hudComboRect != null) _hudComboRect.anchoredPosition = _comboBasePos;

            _nextSpawnIdx = 0;
            _waitingForTransition = waitForTransition;
            _countdownElapsed = 0f;
            _songTime = -CountdownTotalToSongStart;
            _songStarted = false;
            _isPlaying = true;
            _lastNoteEndTime = 10f;
            _isFinishBannerActive = false;
            _finishBannerElapsed = 0f;
            _finishBannerSprite = null;
            _songSilentTimeComputed = false;

            if (_countdownDimOverlay != null)
            {
                _countdownDimOverlay.color = new Color(0f, 0f, 0f, 0.5f);
                _countdownDimOverlay.gameObject.SetActive(true);
            }
            if (_finishFxRoot != null)
            {
                _finishFxRoot.SetActive(false);
            }
            if (_countdownImage != null)
            {
                _countdownImageRect.localScale = Vector3.one;
                _countdownImage.gameObject.SetActive(false);
            }

            if (_currentChart != null && _currentChart.notes != null && _currentChart.notes.Count > 0)
            {
                _currentChart.notes.Sort((a, b) => a.time.CompareTo(b.time));
                for (int i = 0; i < _currentChart.notes.Count; i++)
                {
                    var note = _currentChart.notes[i];
                    bool isLegacyLong = ((RhythmNoteType)note.type == RhythmNoteType.Long && note.longId <= 0);
                    _totalScoreNotes += isLegacyLong ? 2 : 1;
                    float endT = Mathf.Max(note.time, note.endTime);
                    if (endT > _lastNoteEndTime) _lastNoteEndTime = endT;
                }
            }
            _songSilentFinishTime = _songClip != null ? Mathf.Max(0f, _songClip.length - 0.05f) : (_lastNoteEndTime + 2.0f);

            if (_totalScoreNotes > 0)
            {
                _perfectMilli = 100000 / _totalScoreNotes;
                _greatMilli = (_perfectMilli * 7) / 8;
                _goodMilli = (_perfectMilli * 9) / 20;
                _allPerfectRemainderMilli = 100000 - _perfectMilli * _totalScoreNotes;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            _bluePos = new Vector2(-360f, -40f);
            _orangePos = new Vector2(360f, -40f);
            _autoBlueLastPos = _bluePos;
            _autoBlueLastTime = -CountdownTotalToSongStart;
            _autoOrangeLastPos = _orangePos;
            _autoOrangeLastTime = -CountdownTotalToSongStart;
            _blueSmoothVel = Vector2.zero;
            _orangeSmoothVel = Vector2.zero;
            _bluePulse = 0f;
            _orangePulse = 0f;
            _edgeGlowTimer = 0f;
            _edgeGlowStrength = 0f;
            ApplyEdgeGlowVisual();
            UpdateCornerTriangleColors();
            UpdateCrosshairVisuals();

            string dispTitle = !string.IsNullOrEmpty(_currentSong.title) ? _currentSong.title : _currentSong.id;
            string diffText = RhythmDifficultyInfo.GetFileKey(difficulty);
            string hudLabel = _autoPlay ? $"{dispTitle}:{diffText} [AUTO]" : $"{dispTitle}:{diffText}";
            _hudSongTitleText.text = hudLabel;
            bool asciiLabel = IsAsciiOnly(hudLabel);
            _hudSongTitleText.font = asciiLabel ? _quanticoFont : _font;
            _hudSongTitleText.fontStyle = (asciiLabel || _fontIsPreBold) ? FontStyle.Normal : FontStyle.Bold;
            UpdateHud();

            _musicSource.Stop();
            _musicSource.clip = _songClip;
            _musicSource.loop = false;
            float songVol = (song != null && song.volume > 0f) ? Mathf.Clamp(song.volume, 0.05f, 1.5f) : 1f;
            _musicSource.volume = songVol * _bgmVolumeScale;
            if (_songClip != null && _songClip.loadState == AudioDataLoadState.Unloaded)
            {
                _songClip.LoadAudioData();
            }
            else if (_songClip != null && _songClip.loadState == AudioDataLoadState.Loaded)
            {
                TryComputeSongSilentFinishTime();
            }
        }

        public void BeginCountdown()
        {
            if (!_isPlaying) return;
            _waitingForTransition = false;
            _countdownElapsed = 0f;
            _songTime = -CountdownTotalToSongStart;
        }

        public void StopGame()
        {
            _isPlaying = false;
            _autoPlay = false;
            _waitingForTransition = false;
            _isFinishBannerActive = false;
            _finishBannerElapsed = 0f;
            _finishBannerSprite = null;
            _songSilentTimeComputed = false;
            _blueSmoothVel = Vector2.zero;
            _orangeSmoothVel = Vector2.zero;
            _edgeGlowTimer = 0f;
            _edgeGlowStrength = 0f;
            ApplyEdgeGlowVisual();
            if (_countdownDimOverlay != null) _countdownDimOverlay.gameObject.SetActive(false);
            if (_finishFxRoot != null) _finishFxRoot.SetActive(false);
            if (_countdownImage != null)
            {
                _countdownImageRect.localScale = Vector3.one;
                _countdownImage.gameObject.SetActive(false);
            }
            _musicSource.Stop();
            CleanupLiveObjects();
        }

        public void Tick(float leftSensitivity, float rightSensitivity, float tapAssistPercent = 0f, float longAssistPercent = 0f, float borderGradAngle = 0f)
        {
            if (!_isPlaying) return;
            _borderGradAngle = borderGradAngle;
            UpdateCornerTriangleColors();

            if (!_songStarted)
            {
                if (!_waitingForTransition)
                {
                    if (!_songSilentTimeComputed && _songClip != null && _songClip.loadState == AudioDataLoadState.Loaded)
                    {
                        TryComputeSongSilentFinishTime();
                    }
                    _countdownElapsed += Time.deltaTime;
                    _songTime = _countdownElapsed - CountdownTotalToSongStart;
                    UpdateCountdownVisuals();
                    if (_songTime >= 0f)
                    {
                        if (_songClip != null && _songClip.loadState == AudioDataLoadState.Loading)
                        {
                            _songTime = 0f;
                        }
                        else
                        {
                            _songStarted = true;
                            if (_countdownDimOverlay != null) _countdownDimOverlay.gameObject.SetActive(false);
                            if (_countdownImage != null) _countdownImage.gameObject.SetActive(false);
                            if (_songClip != null)
                            {
                                _musicSource.Play();
                            }
                            _songTime = 0f;
                        }
                    }
                }
            }
            else if (_songClip != null && _musicSource.isPlaying)
            {
                _songTime = _musicSource.timeSamples / (float)_songClip.frequency;
            }
            else
            {
                _songTime += Time.deltaTime;
            }

            float halfW = _canvasRect.rect.width * 0.5f - 46f;
            float halfH = _canvasRect.rect.height * 0.5f - 46f;

            bool leftHeld = false;
            bool rightHeld = false;

            if (!_autoPlay)
            {
                bool hasLeft = MultiMouseInput.TryGetLeftState(out var leftState);
                bool hasRight = MultiMouseInput.TryGetRightState(out var rightState);
                leftHeld = hasLeft && leftState.RightDown;
                rightHeld = hasRight && rightState.LeftDown;

                if (hasLeft)
                {
                    Vector2 rawLeftDelta = new Vector2(leftState.DeltaX * leftSensitivity, -leftState.DeltaY * leftSensitivity);
                    Vector2 leftDelta = ApplyAimAssist(0, _bluePos, rawLeftDelta, leftState.RightDown, tapAssistPercent, longAssistPercent, ref _blueSmoothVel);
                    _bluePos.x = Mathf.Clamp(_bluePos.x + leftDelta.x, -halfW, halfW);
                    _bluePos.y = Mathf.Clamp(_bluePos.y + leftDelta.y, -halfH, halfH);

                    // Left mouse (Cyan): Right click = Tap/Long, Left click = Critical
                    if (!_isFinishBannerActive)
                    {
                        if (leftState.RightClickedThisFrame)
                        {
                            _bluePulse = 1f;
                            TryHitHand(0, _bluePos, false);
                        }
                        if (leftState.LeftClickedThisFrame)
                        {
                            _bluePulse = 1f;
                            TryHitHand(0, _bluePos, true);
                        }
                    }
                }

                if (hasRight)
                {
                    Vector2 rawRightDelta = new Vector2(rightState.DeltaX * rightSensitivity, -rightState.DeltaY * rightSensitivity);
                    Vector2 rightDelta = ApplyAimAssist(1, _orangePos, rawRightDelta, rightState.LeftDown, tapAssistPercent, longAssistPercent, ref _orangeSmoothVel);
                    _orangePos.x = Mathf.Clamp(_orangePos.x + rightDelta.x, -halfW, halfW);
                    _orangePos.y = Mathf.Clamp(_orangePos.y + rightDelta.y, -halfH, halfH);

                    // Right mouse (Yellow): Left click = Tap/Long, Right click = Critical
                    if (!_isFinishBannerActive)
                    {
                        if (rightState.LeftClickedThisFrame)
                        {
                            _orangePulse = 1f;
                            TryHitHand(1, _orangePos, false);
                        }
                        if (rightState.RightClickedThisFrame)
                        {
                            _orangePulse = 1f;
                            TryHitHand(1, _orangePos, true);
                        }
                    }
                }

                _bluePulse = Mathf.Max(0f, _bluePulse - Time.deltaTime * 7f);
                _orangePulse = Mathf.Max(0f, _orangePulse - Time.deltaTime * 7f);
                UpdateCrosshairVisuals();
            }

            if (!_waitingForTransition && !_isFinishBannerActive && _countdownElapsed >= CountdownDimFadeStart && _currentChart != null && _currentChart.notes != null)
            {
                float approach = _effectiveApproachTime;
                while (_nextSpawnIdx < _currentChart.notes.Count)
                {
                    var n = _currentChart.notes[_nextSpawnIdx];
                    if (_songTime >= n.time - approach)
                    {
                        SpawnLiveNote(n);
                        _nextSpawnIdx++;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            if (_autoPlay)
            {
                _bluePulse = Mathf.Max(0f, _bluePulse - Time.deltaTime * 7f);
                _orangePulse = Mathf.Max(0f, _orangePulse - Time.deltaTime * 7f);
                if (!_isFinishBannerActive)
                {
                    ProcessAutoPlay(halfW, halfH, out leftHeld, out rightHeld);
                }
                UpdateCrosshairVisuals();
            }

            if (!_isFinishBannerActive)
            {
                UpdateLiveNotes(leftHeld, rightHeld);
            }
            UpdateVisualEffects();
            UpdateComboAnimation();
            UpdateHud();

            if (_isFinishBannerActive)
            {
                _finishBannerElapsed += Time.deltaTime;
                UpdateFinishBannerVisuals();
                if (_finishBannerElapsed >= FinishBannerDuration)
                {
                    CompleteFinishSong();
                }
            }
            else if (_songStarted)
            {
                int chartCount = (_currentChart != null && _currentChart.notes != null) ? _currentChart.notes.Count : 0;
                bool allNotesDone = _nextSpawnIdx >= chartCount && _liveNotes.Count == 0 && _liveLongSpans.Count == 0;
                bool finished = _songClip != null
                    ? ((!_musicSource.isPlaying && _songTime > 1.0f)
                       || _songTime >= _songClip.length - 0.05f
                       || (allNotesDone && _songTime >= _songSilentFinishTime))
                    : (_songTime >= _lastNoteEndTime + 2.0f);
                if (finished)
                {
                    if (_autoPlay)
                    {
                        FinishAutoPlaySong();
                    }
                    else
                    {
                        BeginFinishBanner();
                    }
                }
            }
        }

        private void UpdateCountdownVisuals()
        {
            if (_countdownDimOverlay != null)
            {
                if (_countdownElapsed < CountdownDimFadeStart)
                {
                    _countdownDimOverlay.color = new Color(0f, 0f, 0f, 0.5f);
                    if (!_countdownDimOverlay.gameObject.activeSelf) _countdownDimOverlay.gameObject.SetActive(true);
                }
                else
                {
                    float dimT = Mathf.Clamp01((_countdownElapsed - CountdownDimFadeStart) / CountdownDimFadeDuration);
                    float dimAlpha = 0.5f * (1f - dimT);
                    if (dimAlpha <= 0.001f)
                    {
                        if (_countdownDimOverlay.gameObject.activeSelf) _countdownDimOverlay.gameObject.SetActive(false);
                    }
                    else
                    {
                        _countdownDimOverlay.color = new Color(0f, 0f, 0f, dimAlpha);
                    }
                }
            }

            if (_countdownImage == null || _countdownImageRect == null) return;

            float stepTime = _countdownElapsed - CountdownInitialDelay;
            int stepIndex = stepTime >= 0f ? Mathf.FloorToInt(stepTime / CountdownStepDuration) : -1;
            if (stepIndex < 0 || stepIndex >= _countdownSprites.Length)
            {
                if (_countdownImage.gameObject.activeSelf) _countdownImage.gameObject.SetActive(false);
                return;
            }

            Sprite spr = _countdownSprites[stepIndex];
            if (spr == null)
            {
                if (_countdownImage.gameObject.activeSelf) _countdownImage.gameObject.SetActive(false);
                return;
            }

            float localT = (stepTime - stepIndex * CountdownStepDuration) / CountdownStepDuration;
            float alpha;
            float offsetY;
            if (localT < CountdownFadeInFrac)
            {
                float p = Mathf.Clamp01(localT / CountdownFadeInFrac);
                float ease = 1f - Mathf.Pow(1f - p, 3f);
                alpha = ease;
                offsetY = Mathf.Lerp(64f, 0f, ease);
            }
            else if (localT < CountdownFadeOutStartFrac)
            {
                alpha = 1f;
                offsetY = 0f;
            }
            else
            {
                float p = Mathf.Clamp01((localT - CountdownFadeOutStartFrac) / Mathf.Max(0.01f, 1f - CountdownFadeOutStartFrac));
                alpha = 1f - p * p;
                offsetY = 0f;
            }

            if (_countdownImage.sprite != spr)
            {
                _countdownImage.sprite = spr;
            }
            float targetH = stepIndex == 3 ? 165f : 185f;
            float targetW = targetH * (spr.rect.width / Mathf.Max(1f, spr.rect.height));
            _countdownImageRect.sizeDelta = new Vector2(targetW, targetH);
            _countdownImageRect.anchoredPosition = new Vector2(0f, offsetY);
            _countdownImageRect.localScale = Vector3.one;
            _countdownImage.color = new Color(1f, 1f, 1f, alpha);
            if (!_countdownImage.gameObject.activeSelf) _countdownImage.gameObject.SetActive(true);
        }

        private void TriggerComboHop()
        {
            if (!_isComboJumping)
            {
                _isComboJumping = true;
                _comboJumpElapsed = 0f;
                _pendingComboJump = false;
            }
            else
            {
                _pendingComboJump = true;
            }
        }

        private void UpdateComboAnimation()
        {
            if (!_isComboJumping || _hudComboRect == null) return;

            _comboJumpElapsed += Time.deltaTime;
            if (_comboJumpElapsed >= ComboJumpDuration)
            {
                if (_pendingComboJump && _combo > 0)
                {
                    _comboJumpElapsed = 0f;
                    _pendingComboJump = false;
                }
                else
                {
                    _isComboJumping = false;
                    _comboJumpElapsed = 0f;
                    _pendingComboJump = false;
                    _hudComboRect.anchoredPosition = _comboBasePos;
                    return;
                }
            }

            float t = Mathf.Clamp01(_comboJumpElapsed / ComboJumpDuration);
            float offsetY = Mathf.Sin(t * Mathf.PI) * ComboJumpHeight;
            _hudComboRect.anchoredPosition = _comboBasePos + new Vector2(0f, offsetY);
        }

        private Vector2 ComputeAutoCursorForHand(int hand, Vector2 lastPos, float lastTime, float halfW, float halfH, out bool held)
        {
            held = false;

            for (int s = 0; s < _liveLongSpans.Count; s++)
            {
                var span = _liveLongSpans[s];
                if (span.Hand == hand && _songTime >= span.StartTime && _songTime <= span.EndTime)
                {
                    held = true;
                    Vector2 p = SampleSpanPosition(span.Nodes, _songTime);
                    return new Vector2(Mathf.Clamp(p.x, -halfW, halfW), Mathf.Clamp(p.y, -halfH, halfH));
                }
            }

            for (int i = 0; i < _liveNotes.Count; i++)
            {
                var ln = _liveNotes[i];
                if (ln.Data.hand == hand && ln.Holding && (RhythmNoteType)ln.Data.type == RhythmNoteType.Long && ln.Data.longId <= 0)
                {
                    held = true;
                    float totalDur = Mathf.Max(0.1f, ln.Data.endTime - ln.Data.time);
                    float progress = Mathf.Clamp01((_songTime - ln.Data.time) / totalDur);
                    Vector2 p = SampleLongPath(ln.Data, progress);
                    return new Vector2(Mathf.Clamp(p.x, -halfW, halfW), Mathf.Clamp(p.y, -halfH, halfH));
                }
            }

            bool hasTarget = false;
            Vector2 targetPos = lastPos;
            float targetTime = float.MaxValue;

            for (int i = 0; i < _liveNotes.Count; i++)
            {
                var ln = _liveNotes[i];
                if (ln.JudgedStart || ln.Finished || ln.Data.hand != hand) continue;
                if (ln.Data.time < targetTime)
                {
                    targetTime = ln.Data.time;
                    targetPos = new Vector2(ln.Data.x, ln.Data.y);
                    hasTarget = true;
                }
            }

            if (!hasTarget && _currentChart != null && _currentChart.notes != null)
            {
                for (int i = _nextSpawnIdx; i < _currentChart.notes.Count; i++)
                {
                    var n = _currentChart.notes[i];
                    if (n.hand == hand)
                    {
                        targetTime = n.time;
                        targetPos = new Vector2(n.x, n.y);
                        hasTarget = true;
                        break;
                    }
                }
            }

            if (hasTarget)
            {
                float moveStart = Mathf.Max(lastTime, targetTime - 0.35f);
                if (_songTime <= moveStart)
                {
                    return lastPos;
                }
                float frac = Mathf.Clamp01((_songTime - moveStart) / Mathf.Max(0.01f, targetTime - moveStart));
                Vector2 p = Vector2.Lerp(lastPos, targetPos, Mathf.SmoothStep(0f, 1f, frac));
                return new Vector2(Mathf.Clamp(p.x, -halfW, halfW), Mathf.Clamp(p.y, -halfH, halfH));
            }

            return lastPos;
        }

        private void ProcessAutoPlay(float halfW, float halfH, out bool leftHeld, out bool rightHeld)
        {
            _bluePos = ComputeAutoCursorForHand(0, _autoBlueLastPos, _autoBlueLastTime, halfW, halfH, out leftHeld);
            _orangePos = ComputeAutoCursorForHand(1, _autoOrangeLastPos, _autoOrangeLastTime, halfW, halfH, out rightHeld);

            if (leftHeld)
            {
                _autoBlueLastPos = _bluePos;
                _autoBlueLastTime = _songTime;
            }
            if (rightHeld)
            {
                _autoOrangeLastPos = _orangePos;
                _autoOrangeLastTime = _songTime;
            }

            for (int i = 0; i < _liveNotes.Count; i++)
            {
                var ln = _liveNotes[i];
                if (ln.JudgedStart || ln.Finished || _songTime < ln.Data.time) continue;

                var n = ln.Data;
                var ntype = (RhythmNoteType)n.type;
                bool isCritType = (ntype == RhythmNoteType.Critical || ntype == RhythmNoteType.LongEndCritical);
                bool isLegacyLong = (ntype == RhythmNoteType.Long && n.longId <= 0);
                Color noteColor = n.hand == 0 ? CyanNoteColor : YellowNoteColor;
                Vector2 hitPos = new Vector2(n.x, n.y);

                if (n.hand == 0)
                {
                    _bluePos = hitPos;
                    _autoBlueLastPos = hitPos;
                    _autoBlueLastTime = n.time;
                    _bluePulse = 1f;
                }
                else
                {
                    _orangePos = hitPos;
                    _autoOrangeLastPos = hitPos;
                    _autoOrangeLastTime = n.time;
                    _orangePulse = 1f;
                }

                ln.JudgedStart = true;
                if (ntype == RhythmNoteType.LongStart && n.longId > 0)
                {
                    for (int s = 0; s < _liveLongSpans.Count; s++)
                    {
                        if (_liveLongSpans[s].LongId == n.longId)
                        {
                            _liveLongSpans[s].StartJudged = true;
                            break;
                        }
                    }
                    if (n.hand == 0) leftHeld = true;
                    else rightHeld = true;
                }

                RegisterJudge(hitPos, _judgePerfectSprite, _perfectMilli, ref _perfectCount, isCritType);
                SpawnBurst(hitPos, noteColor, 91f, 0.24f, isCritType);

                if (isLegacyLong)
                {
                    ln.Holding = true;
                    if (ln.HeadRect != null) ln.HeadRect.gameObject.SetActive(false);
                    if (ln.ApproachRect != null) ln.ApproachRect.gameObject.SetActive(false);
                    if (ln.TrackOrbImage != null) ln.TrackOrbImage.gameObject.SetActive(true);
                    SetSegmentsBrightness(ln.Segments, n.hand, 1.0f);
                    if (n.hand == 0) leftHeld = true;
                    else rightHeld = true;
                }
                else
                {
                    ln.Finished = true;
                }
            }
        }

        private void FinishAutoPlaySong()
        {
            int finalMilli = GetCurrentScoreMilli();
            float achPercent = finalMilli / 1000f;
            int denom = Mathf.Max(1, _totalScoreNotes);

            _pendingFinishResult = new RhythmResultData
            {
                SongId = _currentSong != null ? _currentSong.id : "pikaMusic",
                SongTitle = _currentSong != null && !string.IsNullOrEmpty(_currentSong.title) ? _currentSong.title : "ティルリア",
                Difficulty = _currentDifficulty,
                Score = finalMilli,
                MaxCombo = _maxCombo,
                PerfectCount = _perfectCount,
                CriticalPerfectCount = 0,
                GreatCount = _greatCount,
                GoodCount = _goodCount,
                MissCount = _missCount,
                TotalNotes = denom,
                AchievementPercent = achPercent
            };

            CompleteFinishSong();
        }

        private void TryHitHand(int hand, Vector2 cursorPos, bool isOppositeCritClick)
        {
            LiveNote best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < _liveNotes.Count; i++)
            {
                var ln = _liveNotes[i];
                if (ln.JudgedStart || ln.Finished || ln.Data.hand != hand) continue;

                var ntype = (RhythmNoteType)ln.Data.type;
                bool noteIsCrit = (ntype == RhythmNoteType.Critical || ntype == RhythmNoteType.LongEndCritical);
                if (noteIsCrit != isOppositeCritClick) continue;

                float dt = Mathf.Abs(ln.Data.time - _songTime);
                if (dt > GoodWindow) continue;

                Vector2 notePos = new Vector2(ln.Data.x, ln.Data.y);
                float dist = (cursorPos - notePos).magnitude;
                if (dist > HitRadius) continue;

                float rank = ln.Data.time + dist * 0.0001f;
                if (rank < bestScore)
                {
                    bestScore = rank;
                    best = ln;
                }
            }

            if (best == null)
            {
                Color c = hand == 0 ? BlueCursorColor : OrangeCursorColor;
                SpawnBurst(cursorPos, new Color(c.r, c.g, c.b, 0.45f), 31f, 0.16f, isOppositeCritClick);
                return;
            }

            float absDt = Mathf.Abs(best.Data.time - _songTime);
            Color noteColor = hand == 0 ? CyanNoteColor : YellowNoteColor;
            var hitType = (RhythmNoteType)best.Data.type;
            bool isCritType = (hitType == RhythmNoteType.Critical || hitType == RhythmNoteType.LongEndCritical);
            bool isLegacyLong = (hitType == RhythmNoteType.Long && best.Data.longId <= 0);
            Vector2 hitPos = new Vector2(best.Data.x, best.Data.y);

            best.JudgedStart = true;
            if (hitType == RhythmNoteType.LongStart && best.Data.longId > 0)
            {
                for (int s = 0; s < _liveLongSpans.Count; s++)
                {
                    if (_liveLongSpans[s].LongId == best.Data.longId)
                    {
                        _liveLongSpans[s].StartJudged = true;
                        break;
                    }
                }
            }

            if (absDt <= PerfectWindow)
            {
                RegisterJudge(hitPos, _judgePerfectSprite, _perfectMilli, ref _perfectCount, isCritType);
            }
            else if (absDt <= GreatWindow)
            {
                RegisterJudge(hitPos, _judgeGreatSprite, _greatMilli, ref _greatCount, isCritType);
            }
            else
            {
                RegisterJudge(hitPos, _judgeGoodSprite, _goodMilli, ref _goodCount, isCritType);
            }

            SpawnBurst(hitPos, noteColor, 91f, 0.24f, isCritType);

            if (isLegacyLong)
            {
                best.Holding = true;
                if (best.HeadRect != null) best.HeadRect.gameObject.SetActive(false);
                if (best.ApproachRect != null) best.ApproachRect.gameObject.SetActive(false);
                if (best.TrackOrbImage != null) best.TrackOrbImage.gameObject.SetActive(true);
                SetSegmentsBrightness(best.Segments, best.Data.hand, 1.0f);
            }
            else
            {
                best.Finished = true;
            }
        }

        private void UpdateLiveNotes(bool leftPrimaryHeld, bool rightPrimaryHeld)
        {
            float approach = _effectiveApproachTime;

            for (int i = _liveNotes.Count - 1; i >= 0; i--)
            {
                var ln = _liveNotes[i];
                if (ln.Finished)
                {
                    DestroyLiveNote(ln);
                    _liveNotes.RemoveAt(i);
                    continue;
                }

                var n = ln.Data;
                var ntype = (RhythmNoteType)n.type;
                bool isLegacyLong = (ntype == RhythmNoteType.Long && n.longId <= 0);
                Color noteColor = n.hand == 0 ? CyanNoteColor : YellowNoteColor;

                if (isLegacyLong)
                {
                    // Trim already-traversed segments of legacy long note dynamically
                    UpdateLongSegmentsTrim(ln.Segments, _songTime);
                }

                if (!ln.JudgedStart)
                {
                    if (!_autoPlay && (ntype == RhythmNoteType.LongMid || ntype == RhythmNoteType.LongEnd))
                    {
                        bool held = n.hand == 0 ? leftPrimaryHeld : rightPrimaryHeld;
                        Vector2 cursorPos = n.hand == 0 ? _bluePos : _orangePos;
                        Vector2 notePos = new Vector2(n.x, n.y);
                        if (held && Mathf.Abs(n.time - _songTime) <= 0.065f && (cursorPos - notePos).magnitude <= HitRadius)
                        {
                            ln.JudgedStart = true;
                            ln.Finished = true;
                            RegisterJudge(notePos, _judgePerfectSprite, _perfectMilli, ref _perfectCount, false);
                            SpawnBurst(notePos, noteColor, 91f, 0.24f);
                            DestroyLiveNote(ln);
                            _liveNotes.RemoveAt(i);
                            continue;
                        }
                    }

                    float remain = n.time - _songTime;
                    if (remain < -GoodWindow)
                    {
                        ln.JudgedStart = true;
                        ln.Finished = true;
                        RegisterMiss(new Vector2(n.x, n.y));
                        DestroyLiveNote(ln);
                        _liveNotes.RemoveAt(i);
                        continue;
                    }

                    if (ln.ApproachRect != null)
                    {
                        float t = Mathf.Clamp01(1f - remain / approach);
                        float scale = Mathf.Lerp(2.35f, 1.0f, t);
                        ln.ApproachRect.localScale = Vector3.one * scale;
                        var ac = noteColor;
                        ac.a = Mathf.Lerp(0.25f, 0.95f, t);
                        ln.ApproachImage.color = ac;
                    }
                    if (isLegacyLong)
                    {
                        UpdateLegacyLongMidMarkers(ln, noteColor, approach);
                    }
                }
                else if (isLegacyLong && ln.Holding)
                {
                    UpdateLegacyLongMidMarkers(ln, noteColor, approach);
                    float totalDur = Mathf.Max(0.1f, n.endTime - n.time);
                    float progress = Mathf.Clamp01((_songTime - n.time) / totalDur);
                    Vector2 orbPos = SampleLongPath(n, progress);

                    if (ln.TrackOrbRect != null)
                    {
                        ln.TrackOrbRect.anchoredPosition = orbPos;
                    }

                    bool buttonHeld = n.hand == 0 ? leftPrimaryHeld : rightPrimaryHeld;
                    Vector2 cursorPos = n.hand == 0 ? _bluePos : _orangePos;
                    bool inRange = (cursorPos - orbPos).magnitude <= LongFollowRadius;

                    if (buttonHeld && inRange)
                    {
                        ln.HoldBreakTimer = 0f;
                        ln.HoldTickAccum += Time.deltaTime;
                        if (ln.HoldTickAccum >= 0.12f)
                        {
                            ln.HoldTickAccum -= 0.12f;
                        }
                        SetSegmentsBrightness(ln.Segments, n.hand, 1.0f);
                    }
                    else
                    {
                        ln.HoldBreakTimer += Time.deltaTime;
                        SetSegmentsBrightness(ln.Segments, n.hand, 0.45f);
                        if (ln.HoldBreakTimer > 0.24f)
                        {
                            ln.Holding = false;
                            ln.Finished = true;
                            RegisterMiss(orbPos);
                            DestroyLiveNote(ln);
                            _liveNotes.RemoveAt(i);
                            continue;
                        }
                    }

                    if (_songTime >= n.endTime)
                    {
                        ln.Holding = false;
                        ln.Finished = true;
                        GetLongPoints(n, _tmpPathPoints);
                        Vector2 endPos = _tmpPathPoints[_tmpPathPoints.Count - 1];
                        RegisterJudge(endPos, _judgePerfectSprite, _perfectMilli, ref _perfectCount, false);
                        SpawnBurst(endPos, noteColor, 112f, 0.26f);
                        DestroyLiveNote(ln);
                        _liveNotes.RemoveAt(i);
                    }
                }
            }

            UpdateLiveLongSpans(leftPrimaryHeld, rightPrimaryHeld);
            UpdateSimLines(approach);
        }

        private void UpdateLiveLongSpans(bool leftPrimaryHeld, bool rightPrimaryHeld)
        {
            for (int i = _liveLongSpans.Count - 1; i >= 0; i--)
            {
                var span = _liveLongSpans[i];

                // Disappear immediately once the long note reaches its end time
                if (_songTime >= span.EndTime)
                {
                    DestroyLongSpan(span);
                    _liveLongSpans.RemoveAt(i);
                    continue;
                }

                // Dynamically trim traversed parts of the long note & chevrons
                UpdateLongSegmentsTrim(span.Segments, _songTime);

                bool activeHold = (_songTime >= span.StartTime - 0.05f && _songTime <= span.EndTime + 0.05f)
                    && (span.Hand == 0 ? leftPrimaryHeld : rightPrimaryHeld);
                float factor = activeHold ? 1.0f : 0.76f;
                SetSegmentsBrightness(span.Segments, span.Hand, factor);

                if (span.TrackOrbImage != null)
                {
                    bool showOrb = _songTime >= span.StartTime && _songTime < span.EndTime;
                    span.TrackOrbImage.gameObject.SetActive(showOrb);
                    if (showOrb)
                    {
                        span.TrackOrbRect.anchoredPosition = SampleSpanPosition(span.Nodes, _songTime);
                    }
                }
            }
        }

        private void UpdateLongSegmentsTrim(List<LongSegmentVisual> segments, float currentTime)
        {
            for (int i = 0; i < segments.Count; i++)
            {
                var seg = segments[i];
                if (currentTime >= seg.TimeB - 0.0005f)
                {
                    if (seg.SegRoot != null && seg.SegRoot.activeSelf) seg.SegRoot.SetActive(false);
                }
                else if (currentTime <= seg.TimeA)
                {
                    if (seg.SegRoot != null && !seg.SegRoot.activeSelf) seg.SegRoot.SetActive(true);
                    if (!seg.OuterImg.gameObject.activeSelf) seg.OuterImg.gameObject.SetActive(true);
                    if (!seg.InnerImg.gameObject.activeSelf) seg.InnerImg.gameObject.SetActive(true);
                    if (seg.JointBridgeImg != null && !seg.JointBridgeImg.gameObject.activeSelf) seg.JointBridgeImg.gameObject.SetActive(true);
                    UpdateCapsuleTransform(seg.OuterImg.rectTransform, seg.PosA, seg.PosB, LongOuterWidth);
                    UpdateCapsuleTransform(seg.InnerImg.rectTransform, seg.PosA, seg.PosB, LongInnerWidth);
                    for (int c = 0; c < seg.Chevrons.Count; c++)
                    {
                        if (!seg.Chevrons[c].Image.gameObject.activeSelf) seg.Chevrons[c].Image.gameObject.SetActive(true);
                    }
                }
                else
                {
                    float frac = Mathf.Clamp01((currentTime - seg.TimeA) / Mathf.Max(0.001f, seg.TimeB - seg.TimeA));
                    Vector2 curStart = Vector2.Lerp(seg.PosA, seg.PosB, frac);
                    if (seg.SegRoot != null && !seg.SegRoot.activeSelf) seg.SegRoot.SetActive(true);
                    if (!seg.OuterImg.gameObject.activeSelf) seg.OuterImg.gameObject.SetActive(true);
                    if (!seg.InnerImg.gameObject.activeSelf) seg.InnerImg.gameObject.SetActive(true);
                    if (seg.JointBridgeImg != null && !seg.JointBridgeImg.gameObject.activeSelf) seg.JointBridgeImg.gameObject.SetActive(true);
                    UpdateCapsuleTransform(seg.OuterImg.rectTransform, curStart, seg.PosB, LongOuterWidth);
                    UpdateCapsuleTransform(seg.InnerImg.rectTransform, curStart, seg.PosB, LongInnerWidth);

                    for (int c = 0; c < seg.Chevrons.Count; c++)
                    {
                        bool show = seg.Chevrons[c].T > frac + 0.02f;
                        if (seg.Chevrons[c].Image.gameObject.activeSelf != show)
                        {
                            seg.Chevrons[c].Image.gameObject.SetActive(show);
                        }
                    }
                }
            }
        }

        private static void SetSegmentsBrightness(List<LongSegmentVisual> segments, int hand, float factor)
        {
            Color baseCol = hand == 0 ? CyanNoteColor : YellowNoteColor;
            Color outerCol = new Color(baseCol.r * factor, baseCol.g * factor, baseCol.b * factor, 1f);
            float chevFactor = Mathf.Min(1f, factor * 1.05f);
            Color chevCol = new Color(baseCol.r * chevFactor, baseCol.g * chevFactor, baseCol.b * chevFactor, 0.96f);

            for (int i = 0; i < segments.Count; i++)
            {
                segments[i].OuterImg.color = outerCol;
                for (int c = 0; c < segments[i].Chevrons.Count; c++)
                {
                    segments[i].Chevrons[c].Image.color = chevCol;
                }
            }
        }

        private void UpdateSimLines(float approach)
        {
            for (int i = _simLines.Count - 1; i >= 0; i--)
            {
                var sl = _simLines[i];
                bool invalid = sl.NoteB == null || sl.NoteB.JudgedStart || sl.NoteB.Finished;
                if (!invalid && sl.NoteA != null)
                {
                    invalid = sl.AllowWhileNoteAHolding ? sl.NoteA.Finished : (sl.NoteA.JudgedStart || sl.NoteA.Finished);
                }

                if (invalid)
                {
                    if (sl.LineRect != null) UnityEngine.Object.Destroy(sl.LineRect.gameObject);
                    _simLines.RemoveAt(i);
                    continue;
                }

                float refTime = sl.NoteA != null && !sl.AllowWhileNoteAHolding
                    ? Mathf.Min(sl.NoteA.Data.time, sl.NoteB.Data.time)
                    : sl.NoteB.Data.time;
                float remain = refTime - _songTime;
                float t = Mathf.Clamp01(1f - remain / approach);
                sl.LineImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.30f, 0.92f, t));
            }
        }

        private void SpawnLiveNote(RhythmNoteData n)
        {
            Color noteColor = n.hand == 0 ? CyanNoteColor : YellowNoteColor;
            var ntype = (RhythmNoteType)n.type;
            bool isLegacyLong = (ntype == RhythmNoteType.Long && n.longId <= 0);

            var ln = new LiveNote
            {
                Data = n
            };

            if (isLegacyLong)
            {
                BuildLongNoteVisual(ln, n, noteColor);
            }
            else
            {
                if (n.longId > 0)
                {
                    EnsureLongSpanVisual(n.longId, n.hand, noteColor);
                    if (ntype == RhythmNoteType.LongEndCritical)
                    {
                        for (int s = 0; s < _liveLongSpans.Count; s++)
                        {
                            var span = _liveLongSpans[s];
                            if (span.LongId == n.longId && span.EndCriticalStarImage != null)
                            {
                                UnityEngine.Object.Destroy(span.EndCriticalStarImage.gameObject);
                                span.EndCriticalStarImage = null;
                                break;
                            }
                        }
                    }
                }

                var root = new GameObject($"Note_{ntype}");
                root.transform.SetParent(_notesLayer, false);
                var rootRect = root.AddComponent<RectTransform>();
                rootRect.anchoredPosition = new Vector2(n.x, n.y);
                rootRect.sizeDelta = Vector2.zero;
                ln.Root = root;

                bool isStar = (ntype == RhythmNoteType.Critical || ntype == RhythmNoteType.LongEndCritical);
                Sprite headSprite = isStar ? _hollowStarSprite : _thickRingSprite;
                float headSize = isStar ? 141f : 124f;

                var headImg = CreateImage("Head", root.transform, headSprite, noteColor);
                headImg.raycastTarget = false;
                headImg.rectTransform.sizeDelta = new Vector2(headSize, headSize);
                ln.HeadRect = headImg.rectTransform;
                ln.HeadImage = headImg;

                if (ntype == RhythmNoteType.LongStart)
                {
                    var dot = CreateImage("CenterDot", root.transform, _circleSprite, noteColor);
                    dot.raycastTarget = false;
                    dot.rectTransform.sizeDelta = new Vector2(32f, 32f);
                }
                else if (ntype == RhythmNoteType.LongEnd)
                {
                    var innerRing = CreateImage("EndInnerRing", root.transform, _thinRingSprite, noteColor);
                    innerRing.raycastTarget = false;
                    innerRing.rectTransform.sizeDelta = new Vector2(72f, 72f);
                }

                Sprite appSprite = isStar ? _thinStarSprite : _thinRingSprite;
                float appSize = isStar ? 148f : 126f;
                var appImg = CreateImage("Approach", root.transform, appSprite, noteColor);
                appImg.raycastTarget = false;
                appImg.rectTransform.sizeDelta = new Vector2(appSize, appSize);
                ln.ApproachRect = appImg.rectTransform;
                ln.ApproachImage = appImg;
            }

            // Connect simultaneous notes with white guide lines
            for (int i = 0; i < _liveNotes.Count; i++)
            {
                var other = _liveNotes[i];
                if (other.Data.hand == n.hand || other.Finished) continue;

                if (!other.JudgedStart && Mathf.Abs(other.Data.time - n.time) <= 0.02f)
                {
                    AddSimLine(other, ln, false, new Vector2(other.Data.x, other.Data.y), new Vector2(n.x, n.y));
                }
                else if ((ntype == RhythmNoteType.Tap || ntype == RhythmNoteType.Critical)
                    && other.Data.type == (int)RhythmNoteType.Long && other.Data.longId <= 0
                    && n.time > other.Data.time + 0.02f && n.time <= other.Data.endTime + 0.02f)
                {
                    float frac = Mathf.Clamp01((n.time - other.Data.time) / Mathf.Max(0.01f, other.Data.endTime - other.Data.time));
                    Vector2 lPos = SampleLongPath(other.Data, frac);
                    AddSimLine(other, ln, true, lPos, new Vector2(n.x, n.y));
                }
            }

            if (ntype == RhythmNoteType.Tap || ntype == RhythmNoteType.Critical)
            {
                for (int s = 0; s < _liveLongSpans.Count; s++)
                {
                    var span = _liveLongSpans[s];
                    if (span.Hand == n.hand) continue;
                    if (n.time > span.StartTime + 0.02f && n.time <= span.EndTime + 0.02f)
                    {
                        Vector2 lPos = SampleSpanPosition(span.Nodes, n.time);
                        AddSimLine(null, ln, false, lPos, new Vector2(n.x, n.y));
                    }
                }
            }

            _liveNotes.Add(ln);
            SortLongsLayerOrder();
            SortNotesLayerOrder();
        }

        private static int CompareLayerSortItem(LayerSortItem a, LayerSortItem b)
        {
            if (a.SortTime > b.SortTime + 0.005f) return -1;
            if (b.SortTime > a.SortTime + 0.005f) return 1;

            int handCmp = a.Hand.CompareTo(b.Hand);
            if (handCmp != 0) return handCmp;

            if (a.EndTime > b.EndTime + 0.005f) return -1;
            if (b.EndTime > a.EndTime + 0.005f) return 1;

            return a.TieId.CompareTo(b.TieId);
        }

        private void SortLongsLayerOrder()
        {
            _layerSortTmp.Clear();
            for (int i = 0; i < _liveLongSpans.Count; i++)
            {
                var span = _liveLongSpans[i];
                for (int s = 0; s < span.Segments.Count; s++)
                {
                    var seg = span.Segments[s];
                    if (seg.SegRoot == null) continue;
                    _layerSortTmp.Add(new LayerSortItem
                    {
                        Transform = seg.SegRoot.transform,
                        SortTime = seg.TimeA,
                        Hand = seg.Hand,
                        EndTime = seg.TimeB,
                        TieId = span.LongId * 1000 + s
                    });
                }
            }

            for (int i = 0; i < _liveNotes.Count; i++)
            {
                var ln = _liveNotes[i];
                for (int s = 0; s < ln.Segments.Count; s++)
                {
                    var seg = ln.Segments[s];
                    if (seg.SegRoot == null) continue;
                    _layerSortTmp.Add(new LayerSortItem
                    {
                        Transform = seg.SegRoot.transform,
                        SortTime = seg.TimeA,
                        Hand = seg.Hand,
                        EndTime = seg.TimeB,
                        TieId = (-1 - i) * 1000 - s
                    });
                }
            }

            _layerSortTmp.Sort(CompareLayerSortItem);
            for (int i = 0; i < _layerSortTmp.Count; i++)
            {
                _layerSortTmp[i].Transform.SetSiblingIndex(i);
            }
        }

        private void SortNotesLayerOrder()
        {
            _layerSortTmp.Clear();
            for (int i = 0; i < _liveNotes.Count; i++)
            {
                var ln = _liveNotes[i];
                if (ln.Root == null) continue;
                _layerSortTmp.Add(new LayerSortItem
                {
                    Transform = ln.Root.transform,
                    SortTime = ln.Data.time,
                    Hand = ln.Data.hand,
                    EndTime = ln.Data.endTime,
                    TieId = i
                });
            }

            for (int i = 0; i < _liveLongSpans.Count; i++)
            {
                var span = _liveLongSpans[i];
                if (span.EndCriticalStarImage == null) continue;
                _layerSortTmp.Add(new LayerSortItem
                {
                    Transform = span.EndCriticalStarImage.transform,
                    SortTime = span.EndTime,
                    Hand = span.Hand,
                    EndTime = span.EndTime,
                    TieId = 100000 + span.LongId
                });
            }

            _layerSortTmp.Sort(CompareLayerSortItem);
            for (int i = 0; i < _layerSortTmp.Count; i++)
            {
                _layerSortTmp[i].Transform.SetSiblingIndex(i);
            }
        }

        private void AddSimLine(LiveNote noteA, LiveNote noteB, bool allowHolding, Vector2 posA, Vector2 posB)
        {
            var lineImg = CreateImage("SimLine", _simLinesLayer, null, new Color(1f, 1f, 1f, 0.7f));
            lineImg.raycastTarget = false;
            var lineRect = lineImg.rectTransform;
            lineRect.pivot = new Vector2(0f, 0.5f);
            UpdateLine(lineRect, posA, posB, 6f);
            _simLines.Add(new SimPairLine
            {
                NoteA = noteA,
                NoteB = noteB,
                AllowWhileNoteAHolding = allowHolding,
                LineRect = lineRect,
                LineImage = lineImg
            });
        }

        private void EnsureLongSpanVisual(int longId, int hand, Color noteColor)
        {
            for (int i = 0; i < _liveLongSpans.Count; i++)
            {
                if (_liveLongSpans[i].LongId == longId) return;
            }
            if (_currentChart == null || _currentChart.notes == null) return;

            var span = new LiveLongSpan
            {
                LongId = longId,
                Hand = hand
            };

            for (int i = 0; i < _currentChart.notes.Count; i++)
            {
                var item = _currentChart.notes[i];
                if (item.longId == longId)
                {
                    span.Nodes.Add(item);
                }
            }
            if (span.Nodes.Count < 2) return;

            span.Nodes.Sort((a, b) => a.time.CompareTo(b.time));
            span.StartTime = span.Nodes[0].time;
            span.EndTime = span.Nodes[span.Nodes.Count - 1].time;
            if (_songTime >= span.EndTime) return;

            Color mutedCol = new Color(noteColor.r * 0.76f, noteColor.g * 0.76f, noteColor.b * 0.76f, 1f);
            Color chevronCol = new Color(noteColor.r * 0.82f, noteColor.g * 0.82f, noteColor.b * 0.82f, 0.96f);

            int segCount = span.Nodes.Count - 1;
            for (int i = 0; i < segCount; i++)
            {
                Vector2 a = new Vector2(span.Nodes[i].x, span.Nodes[i].y);
                Vector2 b = new Vector2(span.Nodes[i + 1].x, span.Nodes[i + 1].y);
                bool hasNext = i < segCount - 1;
                Vector2 nextPosB = hasNext ? new Vector2(span.Nodes[i + 2].x, span.Nodes[i + 2].y) : b;
                var seg = CreateSegmentVisual(
                    _longsLayer,
                    $"LongSpanSeg_{longId}_{i}",
                    hand,
                    i,
                    hasNext,
                    nextPosB,
                    a, b,
                    span.Nodes[i].time,
                    span.Nodes[i + 1].time,
                    mutedCol,
                    chevronCol
                );
                span.Segments.Add(seg);
            }

            var orbImg = CreateImage($"LongSpanOrb_{longId}", _effectsLayer, _circleSprite, Color.white);
            orbImg.raycastTarget = false;
            orbImg.rectTransform.sizeDelta = new Vector2(60f, 60f);
            orbImg.rectTransform.anchoredPosition = new Vector2(span.Nodes[0].x, span.Nodes[0].y);
            orbImg.gameObject.SetActive(false);
            span.TrackOrbRect = orbImg.rectTransform;
            span.TrackOrbImage = orbImg;

            var lastNode = span.Nodes[span.Nodes.Count - 1];
            if ((RhythmNoteType)lastNode.type == RhythmNoteType.LongEndCritical)
            {
                var endStarImg = CreateImage($"LongSpanEndCritStar_{longId}", _notesLayer, _hollowStarSprite, noteColor);
                endStarImg.raycastTarget = false;
                endStarImg.rectTransform.anchoredPosition = new Vector2(lastNode.x, lastNode.y);
                endStarImg.rectTransform.sizeDelta = new Vector2(141f, 141f);
                span.EndCriticalStarImage = endStarImg;
            }

            _liveLongSpans.Add(span);
        }

        private LongSegmentVisual CreateSegmentVisual(
            Transform layerParent,
            string segName,
            int hand,
            int segIndex,
            bool hasNext,
            Vector2 nextPosB,
            Vector2 a,
            Vector2 b,
            float timeA,
            float timeB,
            Color outerCol,
            Color chevronCol)
        {
            var segRoot = new GameObject(segName);
            segRoot.transform.SetParent(layerParent, false);
            StretchFull(segRoot.AddComponent<RectTransform>());

            var outerImg = CreateCapsuleImage(segRoot.transform, a, b, LongOuterWidth, outerCol);
            var innerImg = CreateCapsuleImage(segRoot.transform, a, b, LongInnerWidth, PlayfieldBlack);

            Image jointBridgeImg = null;
            if (hasNext)
            {
                Vector2 nextDelta = nextPosB - b;
                float nextLen = nextDelta.magnitude;
                if (nextLen > 0.5f)
                {
                    jointBridgeImg = CreateImage("JointBridge", segRoot.transform, null, PlayfieldBlack);
                    jointBridgeImg.raycastTarget = false;
                    var jRect = jointBridgeImg.rectTransform;
                    jRect.pivot = new Vector2(0f, 0.5f);
                    jRect.anchoredPosition = b;
                    jRect.sizeDelta = new Vector2(Mathf.Min(nextLen, LongOuterWidth * 0.5f), LongInnerWidth);
                    jRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(nextDelta.y, nextDelta.x) * Mathf.Rad2Deg);
                }
            }

            var seg = new LongSegmentVisual
            {
                SegRoot = segRoot,
                Hand = hand,
                PosA = a,
                PosB = b,
                TimeA = timeA,
                TimeB = timeB,
                OuterImg = outerImg,
                InnerImg = innerImg,
                JointBridgeImg = jointBridgeImg
            };

            Vector2 delta = b - a;
            float len = delta.magnitude;
            if (len >= 34f)
            {
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                if (segIndex > 0 && len > 74f)
                {
                    float startPad = 40f;
                    float usableLen = len - startPad;
                    int count = Mathf.Max(1, Mathf.FloorToInt(usableLen / ChevronSpacing));
                    for (int i = 1; i <= count; i++)
                    {
                        float dist = startPad + usableLen * (i / (float)(count + 1));
                        float t = dist / len;
                        Vector2 pos = Vector2.Lerp(a, b, t);
                        var tri = CreateImage("Chevron", segRoot.transform, _triangleSprite, chevronCol);
                        tri.raycastTarget = false;
                        tri.rectTransform.anchoredPosition = pos;
                        tri.rectTransform.sizeDelta = new Vector2(ChevronSize, ChevronSize);
                        tri.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                        seg.Chevrons.Add(new LongChevronItem { Image = tri, T = t });
                    }
                }
                else
                {
                    int count = Mathf.Max(1, Mathf.FloorToInt(len / ChevronSpacing));
                    for (int i = 1; i <= count; i++)
                    {
                        float t = i / (float)(count + 1);
                        Vector2 pos = Vector2.Lerp(a, b, t);
                        var tri = CreateImage("Chevron", segRoot.transform, _triangleSprite, chevronCol);
                        tri.raycastTarget = false;
                        tri.rectTransform.anchoredPosition = pos;
                        tri.rectTransform.sizeDelta = new Vector2(ChevronSize, ChevronSize);
                        tri.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                        seg.Chevrons.Add(new LongChevronItem { Image = tri, T = t });
                    }
                }
            }

            return seg;
        }

        private Image CreateCapsuleImage(Transform parent, Vector2 a, Vector2 b, float thickness, Color color)
        {
            var img = CreateImage("Seg", parent, _capsuleSprite, color);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = _capsuleSprite != null ? (_capsuleSprite.rect.height / Mathf.Max(1f, thickness)) : 1f;
            img.raycastTarget = false;
            UpdateCapsuleTransform(img.rectTransform, a, b, thickness);
            return img;
        }

        private static void UpdateCapsuleTransform(RectTransform rect, Vector2 a, Vector2 b, float thickness)
        {
            Vector2 delta = b - a;
            float len = delta.magnitude;
            Vector2 mid = (a + b) * 0.5f;
            float angle = len > 0.001f ? Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg : 0f;
            rect.anchoredPosition = mid;
            rect.sizeDelta = new Vector2(len + thickness, thickness);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private static Vector2 SampleSpanPosition(List<RhythmNoteData> nodes, float targetTime)
        {
            if (nodes.Count == 0) return Vector2.zero;
            if (targetTime <= nodes[0].time) return new Vector2(nodes[0].x, nodes[0].y);
            for (int i = 0; i < nodes.Count - 1; i++)
            {
                var a = nodes[i];
                var b = nodes[i + 1];
                if (targetTime <= b.time + 1e-4f)
                {
                    float t = Mathf.Clamp01((targetTime - a.time) / Mathf.Max(0.001f, b.time - a.time));
                    return Vector2.Lerp(new Vector2(a.x, a.y), new Vector2(b.x, b.y), t);
                }
            }
            var last = nodes[nodes.Count - 1];
            return new Vector2(last.x, last.y);
        }

        private void BuildLongNoteVisual(LiveNote ln, RhythmNoteData n, Color noteColor)
        {
            GetLongPoints(n, _tmpPathPoints);
            Vector2 p0 = _tmpPathPoints[0];

            Color mutedCol = new Color(noteColor.r * 0.76f, noteColor.g * 0.76f, noteColor.b * 0.76f, 1f);
            Color chevronCol = new Color(noteColor.r * 0.82f, noteColor.g * 0.82f, noteColor.b * 0.82f, 0.96f);

            float totalLen = 0f;
            for (int s = 0; s < _tmpPathPoints.Count - 1; s++)
            {
                totalLen += (_tmpPathPoints[s + 1] - _tmpPathPoints[s]).magnitude;
            }

            float accumLen = 0f;
            int segCount = _tmpPathPoints.Count - 1;
            for (int s = 0; s < segCount; s++)
            {
                Vector2 a = _tmpPathPoints[s];
                Vector2 b = _tmpPathPoints[s + 1];
                float segLen = (b - a).magnitude;
                float fracA = totalLen > 0.01f ? Mathf.Clamp01(accumLen / totalLen) : (s / (float)segCount);
                accumLen += segLen;
                float fracB = totalLen > 0.01f ? Mathf.Clamp01(accumLen / totalLen) : ((s + 1) / (float)segCount);
                float tA = Mathf.Lerp(n.time, n.endTime, fracA);
                float tB = Mathf.Lerp(n.time, n.endTime, fracB);
                bool hasNext = s < segCount - 1;
                Vector2 nextPosB = hasNext ? _tmpPathPoints[s + 2] : b;

                ln.Segments.Add(CreateSegmentVisual(_longsLayer, $"LegacyLongSeg_{s}", n.hand, s, hasNext, nextPosB, a, b, tA, tB, mutedCol, chevronCol));
            }

            var root = new GameObject("LongHead");
            root.transform.SetParent(_notesLayer, false);
            var rootRect = root.AddComponent<RectTransform>();
            rootRect.anchoredPosition = Vector2.zero;
            rootRect.sizeDelta = Vector2.zero;
            ln.Root = root;

            var startRing = CreateImage("StartRing", root.transform, _thickRingSprite, noteColor);
            startRing.raycastTarget = false;
            startRing.rectTransform.anchoredPosition = p0;
            startRing.rectTransform.sizeDelta = new Vector2(115f, 115f);
            ln.HeadRect = startRing.rectTransform;
            ln.HeadImage = startRing;

            var appImg = CreateImage("Approach", root.transform, _thinRingSprite, noteColor);
            appImg.raycastTarget = false;
            appImg.rectTransform.anchoredPosition = p0;
            appImg.rectTransform.sizeDelta = new Vector2(117f, 117f);
            ln.ApproachRect = appImg.rectTransform;
            ln.ApproachImage = appImg;

            if (_tmpPathPoints.Count >= 3)
            {
                float accum = 0f;
                for (int m = 1; m < _tmpPathPoints.Count - 1; m++)
                {
                    accum += (_tmpPathPoints[m] - _tmpPathPoints[m - 1]).magnitude;
                    float frac = totalLen > 0.01f ? Mathf.Clamp01(accum / totalLen) : (m / (float)(_tmpPathPoints.Count - 1));
                    float midTime = Mathf.Lerp(n.time, n.endTime, frac);
                    AddLegacyMidMarker(ln, root.transform, _tmpPathPoints[m], midTime, noteColor);
                }
            }
            else if (_tmpPathPoints.Count == 2)
            {
                Vector2 midPos = Vector2.Lerp(_tmpPathPoints[0], _tmpPathPoints[1], 0.5f);
                float midTime = (n.time + n.endTime) * 0.5f;
                AddLegacyMidMarker(ln, root.transform, midPos, midTime, noteColor);
            }
            if (_tmpPathPoints.Count >= 2)
            {
                AddLegacyMidMarker(ln, root.transform, _tmpPathPoints[_tmpPathPoints.Count - 1], n.endTime, noteColor);
            }

            var orbImg = CreateImage("TrackOrb", root.transform, _circleSprite, Color.white);
            orbImg.raycastTarget = false;
            orbImg.rectTransform.anchoredPosition = p0;
            orbImg.rectTransform.sizeDelta = new Vector2(60f, 60f);
            orbImg.gameObject.SetActive(false);
            ln.TrackOrbRect = orbImg.rectTransform;
            ln.TrackOrbImage = orbImg;
        }

        private void AddLegacyMidMarker(LiveNote ln, Transform parent, Vector2 pos, float midTime, Color noteColor)
        {
            var midRoot = new GameObject("LongMidMarker");
            midRoot.transform.SetParent(parent, false);
            var midRootRect = midRoot.AddComponent<RectTransform>();
            midRootRect.anchoredPosition = pos;
            midRootRect.sizeDelta = Vector2.zero;

            var midHead = CreateImage("MidRing", midRoot.transform, _thickRingSprite, noteColor);
            midHead.raycastTarget = false;
            midHead.rectTransform.sizeDelta = new Vector2(124f, 124f);

            var midApp = CreateImage("MidApproach", midRoot.transform, _thinRingSprite, noteColor);
            midApp.raycastTarget = false;
            midApp.rectTransform.sizeDelta = new Vector2(126f, 126f);
            midApp.gameObject.SetActive(false);

            ln.MidMarkers.Add(new LongMidMarker
            {
                Time = midTime,
                RootObj = midRoot,
                ApproachRect = midApp.rectTransform,
                ApproachImage = midApp
            });
        }

        private void UpdateLegacyLongMidMarkers(LiveNote ln, Color noteColor, float approach)
        {
            for (int m = 0; m < ln.MidMarkers.Count; m++)
            {
                var marker = ln.MidMarkers[m];
                if (marker.RootObj == null) continue;
                float remain = marker.Time - _songTime;
                if (remain < -0.02f)
                {
                    marker.RootObj.SetActive(false);
                    continue;
                }
                marker.RootObj.SetActive(true);
                if (remain <= approach)
                {
                    marker.ApproachRect.gameObject.SetActive(true);
                    float t = Mathf.Clamp01(1f - remain / approach);
                    marker.ApproachRect.localScale = Vector3.one * Mathf.Lerp(2.35f, 1.0f, t);
                    var ac = noteColor;
                    ac.a = Mathf.Lerp(0.25f, 0.95f, t);
                    marker.ApproachImage.color = ac;
                }
                else
                {
                    marker.ApproachRect.gameObject.SetActive(false);
                }
            }
        }

        private static void GetLongPoints(RhythmNoteData n, List<Vector2> outPoints)
        {
            outPoints.Clear();
            if (n.pathX != null && n.pathY != null && n.pathX.Length >= 2 && n.pathX.Length == n.pathY.Length)
            {
                for (int i = 0; i < n.pathX.Length; i++)
                {
                    outPoints.Add(new Vector2(n.pathX[i], n.pathY[i]));
                }
                return;
            }
            outPoints.Add(new Vector2(n.x, n.y));
            outPoints.Add(new Vector2(n.midX, n.midY));
            outPoints.Add(new Vector2(n.endX, n.endY));
        }

        private Vector2 SampleLongPath(RhythmNoteData n, float t)
        {
            GetLongPoints(n, _tmpPathPoints);
            if (_tmpPathPoints.Count == 0) return Vector2.zero;
            if (_tmpPathPoints.Count == 1) return _tmpPathPoints[0];

            float total = 0f;
            for (int i = 0; i < _tmpPathPoints.Count - 1; i++)
            {
                total += (_tmpPathPoints[i + 1] - _tmpPathPoints[i]).magnitude;
            }
            if (total < 1f) return _tmpPathPoints[0];

            float targetDist = Mathf.Clamp01(t) * total;
            float accum = 0f;
            for (int i = 0; i < _tmpPathPoints.Count - 1; i++)
            {
                Vector2 a = _tmpPathPoints[i];
                Vector2 b = _tmpPathPoints[i + 1];
                float segLen = (b - a).magnitude;
                if (accum + segLen >= targetDist && segLen > 0.01f)
                {
                    return Vector2.Lerp(a, b, (targetDist - accum) / segLen);
                }
                accum += segLen;
            }
            return _tmpPathPoints[_tmpPathPoints.Count - 1];
        }

        public void SetVolumeScales(float bgmScale, float seScale)
        {
            _bgmVolumeScale = Mathf.Clamp01(bgmScale);
            _seVolumeScale = Mathf.Clamp01(seScale);
            for (int i = 0; i < _hitSfxPool.Length; i++)
            {
                if (_hitSfxPool[i] != null)
                {
                    _hitSfxPool[i].volume = 0.78f * _seVolumeScale;
                }
            }
        }

        private void PlayHitSfx()
        {
            if (_hitSfxClip == null) return;
            float now = Time.unscaledTime;
            if (now - _lastHitSfxTime < HitSfxMinInterval) return;
            _lastHitSfxTime = now;

            var src = _hitSfxPool[_hitSfxVoiceIdx];
            _hitSfxVoiceIdx = (_hitSfxVoiceIdx + 1) % _hitSfxPool.Length;
            if (src == null) return;
            src.Stop();
            src.clip = _hitSfxClip;
            src.pitch = 1.0f;
            src.volume = 0.78f * _seVolumeScale;
            src.Play();
        }

        private void RegisterJudge(Vector2 pos, Sprite judgeSprite, int scoreMilliDelta, ref int counter, bool playCritSfx)
        {
            counter++;
            _combo++;
            if (_combo > _maxCombo) _maxCombo = _combo;
            TriggerComboHop();

            _scoreMilli += scoreMilliDelta;
            _score = GetCurrentScoreMilli();

            SpawnJudgeImage(pos + new Vector2(0f, 44f), judgeSprite);
            if (judgeSprite == _judgePerfectSprite || judgeSprite == _judgeGreatSprite)
            {
                TriggerEdgeGlow(judgeSprite == _judgePerfectSprite ? 1.0f : 0.85f);
            }
            PlayHitSfx();
        }

        private static Color SampleBorderGradientColor(float x, float y, float angleDeg)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            float localX = x * Mathf.Cos(rad) - y * Mathf.Sin(rad);
            float t = Mathf.Clamp01(0.5f + localX / BorderGradSpan);
            return Color.Lerp(BorderGradCyan, BorderGradPink, t);
        }

        private void UpdateCornerTriangleColors()
        {
            if (_cornerBLImg != null)
            {
                Color c = SampleBorderGradientColor(-870f, -450f, _borderGradAngle);
                c.a = 0.80f;
                _cornerBLImg.color = c;
            }
            if (_cornerTRImg != null)
            {
                Color c = SampleBorderGradientColor(870f, 450f, _borderGradAngle);
                c.a = 0.80f;
                _cornerTRImg.color = c;
            }
        }

        private void TriggerEdgeGlow(float strength)
        {
            _edgeGlowTimer = EdgeGlowDuration;
            _edgeGlowStrength = Mathf.Max(_edgeGlowStrength, strength);
            ApplyEdgeGlowVisual();
        }

        private void ApplyEdgeGlowVisual()
        {
            if (_edgeGlowImg == null) return;
            if (_edgeGlowTimer <= 0f)
            {
                _edgeGlowImg.color = new Color(1f, 1f, 1f, 0f);
                return;
            }

            float norm = Mathf.Clamp01(_edgeGlowTimer / EdgeGlowDuration);
            float alpha = EdgeGlowPeakAlpha * _edgeGlowStrength * Mathf.Pow(norm, 1.5f);
            _edgeGlowImg.color = new Color(1f, 1f, 1f, alpha);

            if (_edgeGlowGrad != null)
            {
                _edgeGlowGrad.SetCorners(
                    SampleBorderGradientColor(-930f, -510f, _borderGradAngle),
                    SampleBorderGradientColor(-930f, 510f, _borderGradAngle),
                    SampleBorderGradientColor(930f, 510f, _borderGradAngle),
                    SampleBorderGradientColor(930f, -510f, _borderGradAngle)
                );
            }
        }

        private int GetCurrentScoreMilli()
        {
            int total = _scoreMilli;
            if (_totalScoreNotes > 0 && _perfectCount >= _totalScoreNotes && _greatCount == 0 && _goodCount == 0 && _missCount == 0)
            {
                total += _allPerfectRemainderMilli;
            }
            return Mathf.Clamp(total, 0, 100000);
        }

        private void RegisterMiss(Vector2 pos)
        {
            _missCount++;
            _combo = 0;
            _pendingComboJump = false;
            SpawnJudgeImage(pos + new Vector2(0f, 36f), _judgeMissSprite);
        }

        private void SpawnJudgeImage(Vector2 pos, Sprite sprite)
        {
            if (sprite == null) return;

            var img = CreateImage("Judge", _effectsLayer, sprite, Color.white);
            img.raycastTarget = false;
            img.preserveAspect = true;

            float height = 36f;
            float width = height * (sprite.rect.width / Mathf.Max(1f, sprite.rect.height));
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = new Vector2(width, height);

            _judges.Add(new FloatingJudge
            {
                Rect = img.rectTransform,
                Image = img,
                Elapsed = 0f,
                Duration = 0.48f,
                StartPos = pos
            });
        }

        private void SpawnBurst(Vector2 pos, Color color, float size, float duration, bool isStar = false)
        {
            Sprite burstSprite = isStar ? _thinStarSprite : _thinRingSprite;
            float burstSize = isStar ? size * 1.16f : size;
            var ring = CreateImage("Burst", _effectsLayer, burstSprite, color);
            ring.raycastTarget = false;
            ring.rectTransform.anchoredPosition = pos;
            ring.rectTransform.sizeDelta = new Vector2(burstSize, burstSize);
            ring.rectTransform.localScale = Vector3.one * 0.5f;
            _bursts.Add(new BurstRing
            {
                Rect = ring.rectTransform,
                Image = ring,
                Elapsed = 0f,
                Duration = duration,
                BaseColor = color
            });
        }

        private void UpdateVisualEffects()
        {
            if (_edgeGlowTimer > 0f)
            {
                _edgeGlowTimer = Mathf.Max(0f, _edgeGlowTimer - Time.deltaTime);
                if (_edgeGlowTimer <= 0f)
                {
                    _edgeGlowStrength = 0f;
                }
                ApplyEdgeGlowVisual();
            }

            for (int i = _judges.Count - 1; i >= 0; i--)
            {
                var j = _judges[i];
                j.Elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(j.Elapsed / j.Duration);
                if (t >= 1f)
                {
                    UnityEngine.Object.Destroy(j.Rect.gameObject);
                    _judges.RemoveAt(i);
                    continue;
                }
                j.Rect.anchoredPosition = j.StartPos + new Vector2(0f, t * 38f);
                var c = j.Image.color;
                c.a = 1f - t * t;
                j.Image.color = c;
            }

            for (int i = _bursts.Count - 1; i >= 0; i--)
            {
                var b = _bursts[i];
                b.Elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(b.Elapsed / b.Duration);
                if (t >= 1f)
                {
                    UnityEngine.Object.Destroy(b.Rect.gameObject);
                    _bursts.RemoveAt(i);
                    continue;
                }
                b.Rect.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.55f, 1f - (1f - t) * (1f - t));
                var c = b.BaseColor;
                c.a *= (1f - t);
                b.Image.color = c;
            }
        }

        private void UpdateCrosshairVisuals()
        {
            _blueCrosshair.anchoredPosition = _bluePos;
            _orangeCrosshair.anchoredPosition = _orangePos;

            _blueCrosshair.localScale = Vector3.one * (1f + _bluePulse * 0.30f);
            _orangeCrosshair.localScale = Vector3.one * (1f + _orangePulse * 0.30f);

            float w = _canvasRect.rect.width;
            float h = _canvasRect.rect.height;

            UpdateLine(_blueLine, new Vector2(-w * 0.25f, -h * 0.5f), _bluePos, 4f);
            UpdateLine(_orangeLine, new Vector2(w * 0.25f, -h * 0.5f), _orangePos, 4f);
        }

        private void UpdateHud()
        {
            int currentMilli = GetCurrentScoreMilli();
            _hudScoreText.text = $"{currentMilli / 1000}.{currentMilli % 1000:000}%";
            _hudComboText.text = _combo.ToString();

            float totalLen = _songClip != null ? _songClip.length : _lastNoteEndTime;
            float frac = totalLen > 0.1f ? Mathf.Clamp01(_songTime / totalLen) : 0f;
            _progressFill.anchorMax = new Vector2(frac, 1f);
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

        private void TryComputeSongSilentFinishTime()
        {
            if (_songSilentTimeComputed || _songClip == null) return;
            _songSilentTimeComputed = true;

            float fallbackTime = Mathf.Max(0f, _songClip.length - 0.05f);
            _songSilentFinishTime = fallbackTime;

            try
            {
                int totalFrames = _songClip.samples;
                int channels = _songClip.channels;
                int sampleRate = _songClip.frequency;
                if (totalFrames <= 0 || channels <= 0 || sampleRate <= 0) return;

                int chunkFrames = Mathf.Min(totalFrames, sampleRate);
                int maxChunks = 6;
                var buf = new float[chunkFrames * channels];
                int lastAudibleFrame = -1;

                for (int c = 0; c < maxChunks; c++)
                {
                    int endFrame = totalFrames - c * chunkFrames;
                    if (endFrame <= 0) break;
                    int startFrame = Mathf.Max(0, endFrame - chunkFrames);
                    int frames = endFrame - startFrame;
                    if (frames <= 0) break;

                    if (frames != chunkFrames)
                    {
                        buf = new float[frames * channels];
                    }

                    if (!_songClip.GetData(buf, startFrame))
                    {
                        return;
                    }

                    for (int f = frames - 1; f >= 0; f--)
                    {
                        int baseIdx = f * channels;
                        bool audible = false;
                        for (int ch = 0; ch < channels; ch++)
                        {
                            if (Mathf.Abs(buf[baseIdx + ch]) > SongSilenceThreshold)
                            {
                                audible = true;
                                break;
                            }
                        }
                        if (audible)
                        {
                            lastAudibleFrame = startFrame + f;
                            break;
                        }
                    }

                    if (lastAudibleFrame >= 0) break;
                }

                if (lastAudibleFrame >= 0)
                {
                    _songSilentFinishTime = Mathf.Clamp((lastAudibleFrame / (float)sampleRate) + SongSilencePostDelay, 0f, fallbackTime);
                }
                else
                {
                    _songSilentFinishTime = Mathf.Max(0f, _songClip.length - maxChunks);
                }
            }
            catch
            {
                _songSilentFinishTime = fallbackTime;
            }
        }

        private Sprite SelectFinishBannerSprite(RhythmResultData res)
        {
            if (_totalScoreNotes > 0 && _perfectCount >= _totalScoreNotes && _greatCount == 0 && _goodCount == 0 && _missCount == 0)
            {
                return _finishAllPerfectSprite ?? _finishSSprite;
            }

            if (_totalScoreNotes > 0 && _missCount == 0 && (_perfectCount + _greatCount + _goodCount) >= _totalScoreNotes)
            {
                return _finishFullComboSprite ?? _finishSSprite;
            }

            string rank = res.GetRank();
            if (rank == "X" || rank.StartsWith("S")) return _finishSSprite;
            if (rank.StartsWith("A")) return _finishASprite;
            if (rank.StartsWith("B")) return _finishBSprite;
            return _finishCSprite;
        }

        private void BeginFinishBanner()
        {
            _isFinishBannerActive = true;
            _finishBannerElapsed = 0f;
            CleanupActiveNotes();

            if (_finishClip != null)
            {
                _sfxSource.pitch = 1f;
                _sfxSource.PlayOneShot(_finishClip, _seVolumeScale);
            }

            int finalMilli = GetCurrentScoreMilli();
            float achPercent = finalMilli / 1000f;
            int denom = Mathf.Max(1, _totalScoreNotes);

            _pendingFinishResult = new RhythmResultData
            {
                SongId = _currentSong != null ? _currentSong.id : "pikaMusic",
                SongTitle = _currentSong != null && !string.IsNullOrEmpty(_currentSong.title) ? _currentSong.title : "ティルリア",
                Difficulty = _currentDifficulty,
                Score = finalMilli,
                MaxCombo = _maxCombo,
                PerfectCount = _perfectCount,
                CriticalPerfectCount = 0,
                GreatCount = _greatCount,
                GoodCount = _goodCount,
                MissCount = _missCount,
                TotalNotes = denom,
                AchievementPercent = achPercent
            };

            _finishBannerSprite = SelectFinishBannerSprite(_pendingFinishResult);

            bool isAp = _totalScoreNotes > 0 && _perfectCount >= _totalScoreNotes && _greatCount == 0 && _goodCount == 0 && _missCount == 0;
            bool isFc = !isAp && _totalScoreNotes > 0 && _missCount == 0 && (_perfectCount + _greatCount + _goodCount) >= _totalScoreNotes;
            string rank = _pendingFinishResult.GetRank();
            bool isRankSOrX = rank == "X" || rank.StartsWith("S");
            bool isRankAOrAbove = isRankSOrX || rank.StartsWith("A");

            _finishShowStars = isAp || isFc || isRankAOrAbove;
            _finishShowFcRays = isAp || isFc;
            _finishShowApStreaks = isAp;
            _finishUseCyanPinkFx = isAp || isRankSOrX;

            if (_finishFxRoot != null)
            {
                bool anyFx = _finishShowStars || _finishShowFcRays || _finishShowApStreaks;
                _finishFxRoot.SetActive(anyFx);

                Sprite starSpr = _finishUseCyanPinkFx ? _finishStarCyanPinkSprite : _finishStarRedSprite;
                for (int i = 0; i < _finishStarImgs.Length; i++)
                {
                    if (_finishStarImgs[i] == null) continue;
                    _finishStarImgs[i].sprite = starSpr;
                    _finishStarImgs[i].gameObject.SetActive(_finishShowStars && starSpr != null);
                }

                Sprite raySpr = _finishUseCyanPinkFx ? _finishRayCyanPinkSprite : _finishRayRedSprite;
                for (int i = 0; i < _finishRayImgs.Length; i++)
                {
                    if (_finishRayImgs[i] == null) continue;
                    _finishRayImgs[i].sprite = raySpr;
                    _finishRayImgs[i].gameObject.SetActive(_finishShowFcRays && raySpr != null);
                }

                for (int i = 0; i < _finishApStreakImgs.Length; i++)
                {
                    if (_finishApStreakImgs[i] == null) continue;
                    _finishApStreakImgs[i].sprite = _finishApStreakSprite;
                    _finishApStreakImgs[i].gameObject.SetActive(_finishShowApStreaks && _finishApStreakSprite != null);
                }
            }

            UpdateFinishBannerVisuals();
        }

        private void UpdateFinishBannerVisuals()
        {
            float localT = Mathf.Clamp01(_finishBannerElapsed / FinishBannerDuration);
            float alpha;
            float scale;

            if (localT < FinishBannerFadeInFrac)
            {
                float p = Mathf.Clamp01(localT / FinishBannerFadeInFrac);
                float ease = 1f - Mathf.Pow(1f - p, 3f);
                alpha = ease;
                scale = Mathf.Lerp(0.55f, 1.0f, ease);
            }
            else if (localT < FinishBannerFadeOutStartFrac)
            {
                alpha = 1f;
                scale = 1.0f;
            }
            else
            {
                float p = Mathf.Clamp01((localT - FinishBannerFadeOutStartFrac) / Mathf.Max(0.01f, 1f - FinishBannerFadeOutStartFrac));
                alpha = 1f - p * p;
                scale = Mathf.Lerp(1.0f, 1.05f, p * p);
            }

            if (_countdownDimOverlay != null)
            {
                if (alpha <= 0.001f)
                {
                    if (_countdownDimOverlay.gameObject.activeSelf) _countdownDimOverlay.gameObject.SetActive(false);
                }
                else
                {
                    _countdownDimOverlay.color = new Color(0f, 0f, 0f, 0.5f * alpha);
                    if (!_countdownDimOverlay.gameObject.activeSelf) _countdownDimOverlay.gameObject.SetActive(true);
                }
            }

            UpdateFinishCelebrationEffects(localT, alpha);

            if (_countdownImage == null || _countdownImageRect == null) return;

            Sprite spr = _finishBannerSprite;
            if (spr == null || alpha <= 0.001f)
            {
                if (_countdownImage.gameObject.activeSelf) _countdownImage.gameObject.SetActive(false);
                return;
            }

            if (_countdownImage.sprite != spr)
            {
                _countdownImage.sprite = spr;
            }

            float aspect = spr.rect.width / Mathf.Max(1f, spr.rect.height);
            float targetH = FinishBannerTargetHeight;
            float targetW = targetH * aspect;
            if (targetW > FinishBannerMaxWidth)
            {
                targetW = FinishBannerMaxWidth;
                targetH = targetW / Mathf.Max(0.01f, aspect);
            }

            _countdownImageRect.sizeDelta = new Vector2(targetW, targetH);
            _countdownImageRect.anchoredPosition = Vector2.zero;
            _countdownImageRect.localScale = Vector3.one * scale;
            _countdownImage.color = new Color(1f, 1f, 1f, alpha);
            if (!_countdownImage.gameObject.activeSelf) _countdownImage.gameObject.SetActive(true);
        }

        private void UpdateFinishCelebrationEffects(float localT, float bannerAlpha)
        {
            if (_finishFxRoot == null || !_finishFxRoot.activeSelf) return;

            if (_finishShowStars)
            {
                float posT = Mathf.Pow(localT, 0.78f);
                float scaleP = Mathf.Clamp01(localT / 0.18f);
                float starScale = Mathf.Lerp(0.30f, 1.0f, 1f - Mathf.Pow(1f - scaleP, 3f));
                float starAlpha;
                if (localT < 0.08f)
                {
                    starAlpha = Mathf.Lerp(0f, 1f, localT / 0.08f);
                }
                else if (localT < 0.88f)
                {
                    starAlpha = 1f;
                }
                else
                {
                    starAlpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01((localT - 0.88f) / 0.12f));
                }

                for (int i = 0; i < _finishStarImgs.Length; i++)
                {
                    var img = _finishStarImgs[i];
                    var rect = _finishStarRects[i];
                    if (img == null || rect == null || img.sprite == null) continue;

                    rect.anchoredPosition = FinishStarTargets[i] * posT;
                    rect.sizeDelta = new Vector2(160f, 168f);
                    rect.localScale = Vector3.one * starScale;
                    float spinSign = (i % 2 == 0) ? 1f : -1f;
                    rect.localRotation = Quaternion.Euler(0f, 0f, FinishStarBaseAngles[i] + spinSign * 140f * localT);
                    img.color = new Color(1f, 1f, 1f, starAlpha);
                }
            }

            if (_finishShowFcRays)
            {
                float rayT = Mathf.Clamp01(localT / 0.72f);
                float wInP = Mathf.Clamp01(rayT / 0.24f);
                float widthIn = Mathf.Lerp(4f, 96f, 1f - Mathf.Pow(1f - wInP, 3f));
                float width = rayT < 0.45f
                    ? widthIn
                    : Mathf.Lerp(96f, 56f, Mathf.Clamp01((rayT - 0.45f) / 0.55f));

                float spinT = Mathf.SmoothStep(0f, 1f, Mathf.Pow(rayT, 0.68f));
                float baseAngle = -140f - 270f * spinT;

                float rayAlpha;
                if (rayT < 0.08f)
                {
                    rayAlpha = Mathf.Lerp(0f, 0.63f, rayT / 0.08f);
                }
                else if (rayT < 0.25f)
                {
                    rayAlpha = 0.63f;
                }
                else
                {
                    float outP = Mathf.Clamp01((rayT - 0.25f) / 0.75f);
                    rayAlpha = 0.63f * Mathf.Pow(1f - outP, 1.4f);
                }

                for (int i = 0; i < _finishRayImgs.Length; i++)
                {
                    var img = _finishRayImgs[i];
                    var rect = _finishRayRects[i];
                    if (img == null || rect == null) continue;

                    rect.anchoredPosition = Vector2.zero;
                    rect.sizeDelta = new Vector2(1300f, width);
                    rect.localRotation = Quaternion.Euler(0f, 0f, baseAngle + i * 120f);
                    img.color = new Color(1f, 1f, 1f, rayAlpha);
                }
            }

            if (_finishShowApStreaks)
            {
                const float streakDur = 0.72f;
                for (int i = 0; i < _finishApStreakImgs.Length; i++)
                {
                    var img = _finishApStreakImgs[i];
                    var rect = _finishApStreakRects[i];
                    if (img == null || rect == null) continue;

                    float p = (_finishBannerElapsed - FinishApStreakDelays[i]) / streakDur;
                    if (p <= 0f || p >= 1f)
                    {
                        img.color = new Color(1f, 1f, 1f, 0f);
                        continue;
                    }

                    float deg = FinishApStreakAngles[i];
                    float rad = deg * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    Vector2 normal = new Vector2(-dir.y, dir.x);
                    float s = Mathf.Lerp(-1200f, 2250f, p);

                    rect.anchoredPosition = new Vector2(0f, -120f) + normal * FinishApStreakLaterals[i] + dir * s;
                    rect.sizeDelta = new Vector2(FinishApStreakLengths[i], FinishApStreakWidths[i]);
                    rect.localRotation = Quaternion.Euler(0f, 0f, deg);

                    float streakAlpha = p < 0.05f ? Mathf.Lerp(0f, 0.95f, p / 0.05f) : 0.95f;
                    img.color = new Color(1f, 1f, 1f, streakAlpha);
                }
            }
        }

        private void CompleteFinishSong()
        {
            _isFinishBannerActive = false;
            _isPlaying = false;
            _autoPlay = false;
            if (_countdownDimOverlay != null) _countdownDimOverlay.gameObject.SetActive(false);
            if (_finishFxRoot != null) _finishFxRoot.SetActive(false);
            if (_countdownImage != null)
            {
                _countdownImageRect.localScale = Vector3.one;
                _countdownImage.gameObject.SetActive(false);
            }
            _musicSource.Stop();
            CleanupLiveObjects();

            OnFinished?.Invoke(_pendingFinishResult);
        }

        private static void DestroyLiveNote(LiveNote ln)
        {
            if (ln.Root != null) UnityEngine.Object.Destroy(ln.Root);
            for (int i = 0; i < ln.Segments.Count; i++)
            {
                if (ln.Segments[i].SegRoot != null) UnityEngine.Object.Destroy(ln.Segments[i].SegRoot);
            }
        }

        private static void DestroyLongSpan(LiveLongSpan span)
        {
            for (int i = 0; i < span.Segments.Count; i++)
            {
                if (span.Segments[i].SegRoot != null) UnityEngine.Object.Destroy(span.Segments[i].SegRoot);
            }
            if (span.TrackOrbImage != null) UnityEngine.Object.Destroy(span.TrackOrbImage.gameObject);
            if (span.EndCriticalStarImage != null) UnityEngine.Object.Destroy(span.EndCriticalStarImage.gameObject);
        }

        private void CleanupActiveNotes()
        {
            for (int i = 0; i < _liveNotes.Count; i++)
            {
                DestroyLiveNote(_liveNotes[i]);
            }
            _liveNotes.Clear();

            for (int i = 0; i < _liveLongSpans.Count; i++)
            {
                DestroyLongSpan(_liveLongSpans[i]);
            }
            _liveLongSpans.Clear();

            for (int i = 0; i < _simLines.Count; i++)
            {
                if (_simLines[i].LineRect != null) UnityEngine.Object.Destroy(_simLines[i].LineRect.gameObject);
            }
            _simLines.Clear();
        }

        private void CleanupLiveObjects()
        {
            CleanupActiveNotes();

            for (int i = 0; i < _judges.Count; i++)
            {
                if (_judges[i].Rect != null) UnityEngine.Object.Destroy(_judges[i].Rect.gameObject);
            }
            _judges.Clear();

            for (int i = 0; i < _bursts.Count; i++)
            {
                if (_bursts[i].Rect != null) UnityEngine.Object.Destroy(_bursts[i].Rect.gameObject);
            }
            _bursts.Clear();
        }

        private static RectTransform CreateLayer(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            StretchFull(rect);
            return rect;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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
            int ss = fontSize <= 120 ? 2 : 1;
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size * ss;
            rect.localScale = Vector3.one / ss;

            if (_fontIsPreBold)
            {
                if (style == FontStyle.Bold) style = FontStyle.Normal;
                else if (style == FontStyle.BoldAndItalic) style = FontStyle.Italic;
            }

            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = fontSize * ss;
            txt.color = color;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private Vector2 ApplyAimAssist(
            int hand,
            Vector2 cursorPos,
            Vector2 rawDelta,
            bool primaryHeld,
            float tapAssistPercent,
            float longAssistPercent,
            ref Vector2 smoothVel)
        {
            float decay = Mathf.Exp(-Time.deltaTime / SmoothVelTau);
            smoothVel = smoothVel * decay + rawDelta;

            Vector2 delta = rawDelta;

            if (longAssistPercent > 0f && primaryHeld && delta.sqrMagnitude > 1e-6f)
            {
                if (TryGetActiveLongAssistDirection(hand, cursorPos, out Vector2 laneDir))
                {
                    float maxAngleDeg = LongAssistMaxAngleDeg * Mathf.Clamp01(longAssistPercent / 100f);
                    Vector2 dirVec = smoothVel.sqrMagnitude > 4f ? smoothVel : delta;
                    if (Vector2.Angle(dirVec, laneDir) <= maxAngleDeg)
                    {
                        float proj = Mathf.Max(0f, Vector2.Dot(delta, laneDir));
                        delta = laneDir * proj;
                    }
                }
            }

            if (tapAssistPercent > 0f && delta.sqrMagnitude > 1e-6f)
            {
                if (IsInTapAssistZone(hand, cursorPos))
                {
                    float strength = Mathf.Clamp01(tapAssistPercent / 100f);
                    float speedMult = Mathf.Lerp(1.0f, TapAssistMaxSlowFactor, strength);
                    delta *= speedMult;
                }
            }

            return delta;
        }

        private static bool IsTapAssistNoteType(RhythmNoteType ntype, int longId)
        {
            if (ntype == RhythmNoteType.Tap ||
                ntype == RhythmNoteType.Critical ||
                ntype == RhythmNoteType.LongStart ||
                ntype == RhythmNoteType.LongEndCritical)
            {
                return true;
            }
            return ntype == RhythmNoteType.Long && longId <= 0;
        }

        private bool IsInTapAssistZone(int hand, Vector2 cursorPos)
        {
            float leadWindow = Mathf.Max(GoodWindow, Mathf.Min(TapAssistMaxLeadTime, _effectiveApproachTime * 0.65f));
            float earliestTime = float.MaxValue;
            bool hasCandidate = false;

            for (int i = 0; i < _liveNotes.Count; i++)
            {
                var ln = _liveNotes[i];
                if (ln.JudgedStart || ln.Finished || ln.Data.hand != hand) continue;
                if (!IsTapAssistNoteType((RhythmNoteType)ln.Data.type, ln.Data.longId)) continue;

                float remain = ln.Data.time - _songTime;
                if (remain < -GoodWindow || remain > leadWindow) continue;

                if (ln.Data.time < earliestTime)
                {
                    earliestTime = ln.Data.time;
                    hasCandidate = true;
                }
            }

            if (!hasCandidate) return false;

            float cutoffTime = earliestTime + TapAssistChordSlack;
            for (int i = 0; i < _liveNotes.Count; i++)
            {
                var ln = _liveNotes[i];
                if (ln.JudgedStart || ln.Finished || ln.Data.hand != hand) continue;
                var ntype = (RhythmNoteType)ln.Data.type;
                if (!IsTapAssistNoteType(ntype, ln.Data.longId)) continue;

                float remain = ln.Data.time - _songTime;
                if (remain < -GoodWindow || ln.Data.time > cutoffTime) continue;

                bool isStar = (ntype == RhythmNoteType.Critical || ntype == RhythmNoteType.LongEndCritical);
                float visualRadius = isStar ? TapAssistStarVisualRadius : TapAssistRingVisualRadius;
                Vector2 notePos = new Vector2(ln.Data.x, ln.Data.y);
                if ((cursorPos - notePos).sqrMagnitude <= visualRadius * visualRadius)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryGetActiveLongAssistDirection(int hand, Vector2 cursorPos, out Vector2 laneDir)
        {
            float followRadiusSq = LongFollowRadius * LongFollowRadius;

            for (int i = 0; i < _liveLongSpans.Count; i++)
            {
                var span = _liveLongSpans[i];
                if (span.Hand != hand || span.Nodes.Count < 2) continue;
                if (_songTime > span.EndTime + 0.05f) continue;
                if (!span.StartJudged && _songTime < span.StartTime) continue;

                int segIdx = 0;
                if (_songTime > span.Nodes[0].time)
                {
                    segIdx = span.Nodes.Count - 2;
                    for (int n = 0; n < span.Nodes.Count - 1; n++)
                    {
                        if (_songTime <= span.Nodes[n + 1].time + 1e-4f)
                        {
                            segIdx = n;
                            break;
                        }
                    }
                }

                Vector2 a = new Vector2(span.Nodes[segIdx].x, span.Nodes[segIdx].y);
                Vector2 b = new Vector2(span.Nodes[segIdx + 1].x, span.Nodes[segIdx + 1].y);
                Vector2 ab = b - a;
                if (ab.sqrMagnitude < 1f) continue;

                if (DistanceToSegmentSq(cursorPos, a, b) <= followRadiusSq)
                {
                    laneDir = ab.normalized;
                    return true;
                }
            }

            for (int i = 0; i < _liveNotes.Count; i++)
            {
                var ln = _liveNotes[i];
                if (!ln.Holding || ln.Finished || ln.Data.hand != hand) continue;
                var ntype = (RhythmNoteType)ln.Data.type;
                if (ntype != RhythmNoteType.Long || ln.Data.longId > 0) continue;

                GetLongPoints(ln.Data, _tmpPathPoints);
                if (_tmpPathPoints.Count < 2) continue;

                float totalDur = Mathf.Max(0.1f, ln.Data.endTime - ln.Data.time);
                float progress = Mathf.Clamp01((_songTime - ln.Data.time) / totalDur);
                int segCount = _tmpPathPoints.Count - 1;
                float scaled = Mathf.Clamp(progress * segCount, 0f, segCount - 1e-4f);
                int segIdx = Mathf.FloorToInt(scaled);

                Vector2 a = _tmpPathPoints[segIdx];
                Vector2 b = _tmpPathPoints[segIdx + 1];
                Vector2 ab = b - a;
                if (ab.sqrMagnitude < 1f) continue;

                if (DistanceToSegmentSq(cursorPos, a, b) <= followRadiusSq)
                {
                    laneDir = ab.normalized;
                    return true;
                }
            }

            laneDir = Vector2.zero;
            return false;
        }

        private static float DistanceToSegmentSq(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-6f) return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + ab * t;
            return (p - proj).sqrMagnitude;
        }

        private static void UpdateLine(RectTransform line, Vector2 from, Vector2 to, float thickness)
        {
            Vector2 dir = to - from;
            float len = dir.magnitude;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            line.anchoredPosition = from;
            line.sizeDelta = new Vector2(len, thickness);
            line.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
