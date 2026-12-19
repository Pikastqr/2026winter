using UnityEngine;
using UnityEngine.UI;

namespace DoubleMouse
{
    public sealed class SelectBackgroundController
    {
        private const float RefWidth = 1920f;
        private const float RefHeight = 1080f;
        private const float NovaCenterY = 42f;
        private const float LayerFadeSpeed = 6.5f;

        private static readonly Color StardustMotifColor = new Color32(0, 58, 218, 255);
        private static readonly Color CometMotifColor = new Color32(178, 138, 0, 255);
        private static readonly Color MeteorMotifColor = new Color32(190, 6, 16, 255);
        private static readonly Color NovaMotifColor = new Color32(154, 0, 218, 255);
        private static readonly Color NovaCenterStarColor = new Color32(174, 0, 238, 175);
        private static readonly Color TitleCyanColor = new Color32(0, 232, 255, 255);
        private static readonly Color TitlePinkColor = new Color32(255, 148, 236, 255);
        private static readonly Color TitleCyanCenterColor = new Color32(0, 232, 255, 190);
        private static readonly Color TitlePinkCenterColor = new Color32(255, 148, 236, 190);

        private sealed class TwinkleStar
        {
            public RectTransform Rect;
            public Image Img;
            public float BaseSize;
            public float Elapsed;
            public float Duration;
            public float SpeedMultiplier;
            public Color BaseColor;
        }

        private sealed class FallingComet
        {
            public RectTransform Root;
            public RectTransform HeadRect;
            public RectTransform TailRect;
            public Image HeadImg;
            public Image TailImg;
            public Vector2 Pos;
            public float Speed;
            public float HeadSize;
            public float HeadAngle;
            public float HeadSpinRate;
        }

        private sealed class FallingMeteor
        {
            public RectTransform Root;
            public RectTransform HeadPivot;
            public RectTransform TailRect;
            public Vector2 Pos;
            public float Speed;
            public float HeadSize;
            public float HeadAngle;
            public float HeadSpinRate;
        }

        private sealed class RadialProjectile
        {
            public bool IsMeteor;
            public RectTransform Root;
            public RectTransform HeadPivot;
            public RectTransform TailRect;
            public CanvasGroup Group;
            public float AngleDeg;
            public Vector2 Dir;
            public float Radius;
            public float Speed;
            public float HeadSize;
            public float HeadAngle;
            public float HeadSpinRate;
        }

        private sealed class OrbitStar
        {
            public RectTransform Rect;
            public float BaseAngleDeg;
            public float Radius;
            public float SelfSpin;
        }

        private readonly Sprite _starSprite;
        private readonly Sprite _fatStarSprite;
        private readonly Sprite _cometTailSprite;
        private readonly Sprite _kiteTailSprite;
        private readonly Sprite _thinDiamondSprite;

        private readonly GameObject[] _layerObjects = new GameObject[RhythmDifficultyInfo.Count];
        private readonly CanvasGroup[] _layerGroups = new CanvasGroup[RhythmDifficultyInfo.Count];
        private readonly float[] _layerAlphas = new float[RhythmDifficultyInfo.Count];

        // Stardust: 7 Large + 11 Medium + 21 Small
        private readonly TwinkleStar[] _stardustStars = new TwinkleStar[39];

        // Comet: 14 Medium + 28 Small stars + 5 slow 45deg comets
        private readonly TwinkleStar[] _cometStars = new TwinkleStar[42];
        private readonly FallingComet[] _comets = new FallingComet[5];

        // Meteor: 18 Medium + 35 Small stars + 4 fast 45deg meteors with smooth clockwise spin
        private readonly TwinkleStar[] _meteorStars = new TwinkleStar[53];
        private readonly FallingMeteor[] _meteors = new FallingMeteor[4];

        // Nova: 21 Medium + 42 Small stars + 12 outward projectiles (8 Comets + 4 Meteors) + Giant dual center star + 8 orbiting stars
        private readonly TwinkleStar[] _novaStars = new TwinkleStar[63];
        private readonly RadialProjectile[] _novaProjectiles = new RadialProjectile[12];
        private RectTransform _novaCenterStarA;
        private RectTransform _novaCenterStarB;
        private float _novaCenterPulseTime;
        private float _novaOrbitAngle;
        private readonly OrbitStar[] _novaOrbitStars = new OrbitStar[8];

        private RhythmDifficulty _activeDifficulty = RhythmDifficulty.Stardust;
        private readonly bool _titleCyanPinkMode;
        private readonly float _titleLayerAlpha;
        private readonly float _novaCenterY;

        public SelectBackgroundController(RectTransform parentLayer, bool titleCyanPinkMode = false, float titleLayerAlpha = 0.40f)
        {
            _titleCyanPinkMode = titleCyanPinkMode;
            _titleLayerAlpha = Mathf.Clamp01(titleLayerAlpha);
            _novaCenterY = titleCyanPinkMode ? 0f : NovaCenterY;

            _starSprite = ProceduralSprites.CreateFourPointStarSprite(256, 0.25f);
            _fatStarSprite = ProceduralSprites.CreateFourPointStarSprite(512, 0.40f);
            _cometTailSprite = ProceduralSprites.CreateCometTailSprite(256, 32);
            _kiteTailSprite = ProceduralSprites.CreateKiteTailSprite(256, 64);
            _thinDiamondSprite = ProceduralSprites.CreateThinDiamondSprite(128, 32);

            if (_titleCyanPinkMode)
            {
                BuildNovaLayer(parentLayer);
                SetDifficulty(RhythmDifficulty.Nova, true);
            }
            else
            {
                BuildStardustLayer(parentLayer);
                BuildCometLayer(parentLayer);
                BuildMeteorLayer(parentLayer);
                BuildNovaLayer(parentLayer);
                SetDifficulty(RhythmDifficulty.Stardust, true);
            }
        }

        public void SetDifficulty(RhythmDifficulty difficulty, bool instant)
        {
            _activeDifficulty = difficulty;
            if (!instant) return;

            float maxAlpha = _titleCyanPinkMode ? _titleLayerAlpha : 1f;
            int activeIdx = (int)difficulty;
            for (int i = 0; i < _layerGroups.Length; i++)
            {
                float a = (i == activeIdx) ? maxAlpha : 0f;
                _layerAlphas[i] = a;
                if (_layerGroups[i] != null) _layerGroups[i].alpha = a;
                if (_layerObjects[i] != null) _layerObjects[i].SetActive(a > 0.004f);
            }
        }

        public void Tick(float deltaTime)
        {
            float dt = Mathf.Min(deltaTime, 0.05f);
            if (dt <= 0f) return;

            float maxAlpha = _titleCyanPinkMode ? _titleLayerAlpha : 1f;
            int activeIdx = (int)_activeDifficulty;
            for (int i = 0; i < _layerGroups.Length; i++)
            {
                float target = (i == activeIdx) ? maxAlpha : 0f;
                float a = Mathf.MoveTowards(_layerAlphas[i], target, LayerFadeSpeed * dt);
                _layerAlphas[i] = a;
                bool visible = a > 0.004f;
                if (_layerObjects[i] != null && _layerObjects[i].activeSelf != visible)
                {
                    _layerObjects[i].SetActive(visible);
                }
                if (_layerGroups[i] != null)
                {
                    _layerGroups[i].alpha = a;
                }
            }

            if (_layerAlphas[(int)RhythmDifficulty.Stardust] > 0.004f)
            {
                TickTwinkleStars(_stardustStars, dt);
            }

            if (_layerAlphas[(int)RhythmDifficulty.Comet] > 0.004f)
            {
                TickTwinkleStars(_cometStars, dt);
                TickFallingComets(dt);
            }

            if (_layerAlphas[(int)RhythmDifficulty.Meteor] > 0.004f)
            {
                TickTwinkleStars(_meteorStars, dt);
                TickFallingMeteors(dt);
            }

            if (_layerAlphas[(int)RhythmDifficulty.Nova] > 0.004f)
            {
                TickTwinkleStars(_novaStars, dt);
                TickNovaCenterAndOrbit(dt);
                TickNovaProjectiles(dt);
            }
        }

        private RectTransform CreateDifficultyLayer(int diffIndex, string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            StretchFull(rect);
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            _layerObjects[diffIndex] = go;
            _layerGroups[diffIndex] = group;
            return rect;
        }

        private void BuildStardustLayer(RectTransform parent)
        {
            var root = CreateDifficultyLayer((int)RhythmDifficulty.Stardust, "StardustBgLayer", parent);
            const int largeCount = 7;
            const int mediumCount = 11;
            int smallCount = _stardustStars.Length - largeCount - mediumCount;

            for (int i = 0; i < _stardustStars.Length; i++)
            {
                float size;
                float speedMult;
                float phase;
                if (i < largeCount)
                {
                    size = Random.Range(96f, 114f);
                    speedMult = 1f;
                    phase = i / (float)largeCount;
                }
                else if (i < largeCount + mediumCount)
                {
                    size = Random.Range(40.5f, 51f);
                    speedMult = 1f;
                    phase = (i - largeCount) / (float)mediumCount;
                }
                else
                {
                    size = Random.Range(27f, 34f);
                    speedMult = 1.5f;
                    phase = (i - largeCount - mediumCount) / (float)smallCount;
                }

                _stardustStars[i] = CreateTwinkleStar(
                    root,
                    $"SdStar_{i}",
                    size,
                    StardustMotifColor,
                    phase,
                    _stardustStars,
                    i,
                    speedMult
                );
            }
        }

        private void BuildCometLayer(RectTransform parent)
        {
            var root = CreateDifficultyLayer((int)RhythmDifficulty.Comet, "CometBgLayer", parent);
            const int mediumCount = 14;
            int smallCount = _cometStars.Length - mediumCount;

            for (int i = 0; i < _cometStars.Length; i++)
            {
                bool isMedium = i < mediumCount;
                float size = isMedium ? Random.Range(40.5f, 51f) : Random.Range(27f, 34f);
                float speedMult = isMedium ? 1f : 1.5f;
                float phase = isMedium ? i / (float)mediumCount : (i - mediumCount) / (float)smallCount;

                _cometStars[i] = CreateTwinkleStar(
                    root,
                    $"CmStar_{i}",
                    size,
                    CometMotifColor,
                    phase,
                    _cometStars,
                    i,
                    speedMult
                );
            }

            for (int i = 0; i < _comets.Length; i++)
            {
                float headSize = Random.Range(115f, 140f);
                float tailLen = Random.Range(260f, 360f);
                var c = CreateFallingComet(root, $"FallingComet_{i}", headSize, tailLen, CometMotifColor);
                ResetFallingComet(c, true, i, _comets.Length);
                _comets[i] = c;
            }
        }

        private void BuildMeteorLayer(RectTransform parent)
        {
            var root = CreateDifficultyLayer((int)RhythmDifficulty.Meteor, "MeteorBgLayer", parent);
            const int mediumCount = 18;
            int smallCount = _meteorStars.Length - mediumCount;

            for (int i = 0; i < _meteorStars.Length; i++)
            {
                bool isMedium = i < mediumCount;
                float size = isMedium ? Random.Range(40.5f, 51f) : Random.Range(27f, 34f);
                float speedMult = isMedium ? 1f : 1.5f;
                float phase = isMedium ? i / (float)mediumCount : (i - mediumCount) / (float)smallCount;

                _meteorStars[i] = CreateTwinkleStar(
                    root,
                    $"MtStar_{i}",
                    size,
                    MeteorMotifColor,
                    phase,
                    _meteorStars,
                    i,
                    speedMult
                );
            }

            for (int i = 0; i < _meteors.Length; i++)
            {
                float headSize = Random.Range(195f, 235f);
                float tailLen = Random.Range(340f, 440f);
                var m = CreateFallingMeteor(root, $"FallingMeteor_{i}", headSize, tailLen, MeteorMotifColor);
                ResetFallingMeteor(m, true, i, _meteors.Length);
                _meteors[i] = m;
            }
        }

        private void BuildNovaLayer(RectTransform parent)
        {
            var root = CreateDifficultyLayer((int)RhythmDifficulty.Nova, "NovaBgLayer", parent);
            const int mediumCount = 21;
            int smallCount = _novaStars.Length - mediumCount;

            for (int i = 0; i < _novaStars.Length; i++)
            {
                bool isMedium = i < mediumCount;
                float size = isMedium ? Random.Range(40.5f, 51f) : Random.Range(27f, 34f);
                float speedMult = isMedium ? 1f : 1.5f;
                float phase = isMedium ? i / (float)mediumCount : (i - mediumCount) / (float)smallCount;

                Color starCol = _titleCyanPinkMode
                    ? ((i % 2 == 0) ? TitleCyanColor : TitlePinkColor)
                    : NovaMotifColor;

                _novaStars[i] = CreateTwinkleStar(
                    root,
                    $"NvBgStar_{i}",
                    size,
                    starCol,
                    phase,
                    _novaStars,
                    i,
                    speedMult
                );
            }

            var projLayer = new GameObject("NovaProjectilesLayer").AddComponent<RectTransform>();
            projLayer.transform.SetParent(root, false);
            StretchFull(projLayer);

            for (int i = 0; i < _novaProjectiles.Length; i++)
            {
                bool isMeteor = (i % 3 == 1);
                Color projCol = _titleCyanPinkMode
                    ? ((i % 2 == 0) ? TitleCyanColor : TitlePinkColor)
                    : NovaMotifColor;
                var p = CreateRadialProjectile(projLayer, $"NovaProj_{i}", isMeteor, projCol);
                ResetRadialProjectile(p, true, i, _novaProjectiles.Length);
                _novaProjectiles[i] = p;
            }

            // Central Giant Dual Overlapping 4-Point Star (thicker arms)
            Color centerColA = _titleCyanPinkMode ? TitleCyanCenterColor : NovaCenterStarColor;
            Color centerColB = _titleCyanPinkMode ? TitlePinkCenterColor : NovaCenterStarColor;

            var centerStarGoA = CreateImage("NovaCenterStarA", root, _fatStarSprite, centerColA);
            _novaCenterStarA = centerStarGoA.rectTransform;
            _novaCenterStarA.anchoredPosition = new Vector2(0f, _novaCenterY);
            _novaCenterStarA.sizeDelta = new Vector2(640f, 640f);

            var centerStarGoB = CreateImage("NovaCenterStarB", root, _fatStarSprite, centerColB);
            _novaCenterStarB = centerStarGoB.rectTransform;
            _novaCenterStarB.anchoredPosition = new Vector2(0f, _novaCenterY);
            _novaCenterStarB.sizeDelta = new Vector2(640f, 640f);
            _novaCenterStarB.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // 8 Orbiting Stars around center (half size)
            for (int i = 0; i < _novaOrbitStars.Length; i++)
            {
                Color orbitCol = _titleCyanPinkMode
                    ? ((i % 2 == 0) ? TitleCyanColor : TitlePinkColor)
                    : NovaMotifColor;
                var img = CreateImage($"NovaOrbitStar_{i}", root, _starSprite, orbitCol);
                img.rectTransform.sizeDelta = new Vector2(56f, 56f);
                _novaOrbitStars[i] = new OrbitStar
                {
                    Rect = img.rectTransform,
                    BaseAngleDeg = i * (360f / _novaOrbitStars.Length),
                    Radius = 290f,
                    SelfSpin = i * 25f
                };
            }
            UpdateNovaOrbitPositions();
        }

        private TwinkleStar CreateTwinkleStar(
            Transform parent,
            string name,
            float baseSize,
            Color color,
            float initialPhaseNorm,
            TwinkleStar[] existingStars,
            int starIndex,
            float speedMultiplier = 1f)
        {
            var img = CreateImage(name, parent, _starSprite, color);
            float dur = Random.Range(2.4f, 3.8f);
            var star = new TwinkleStar
            {
                Rect = img.rectTransform,
                Img = img,
                BaseSize = baseSize,
                Duration = dur,
                Elapsed = Mathf.Repeat(initialPhaseNorm, 1f) * dur,
                SpeedMultiplier = speedMultiplier,
                BaseColor = color
            };
            star.Rect.sizeDelta = new Vector2(baseSize, baseSize);
            star.Rect.anchoredPosition = PickWellSpacedPosition(existingStars, starIndex);
            ApplyTwinkleStarVisual(star);
            return star;
        }

        private static Vector2 PickWellSpacedPosition(TwinkleStar[] stars, int skipIndex)
        {
            Vector2 bestPos = new Vector2(Random.Range(-960f, 960f), Random.Range(-540f, 540f));
            float bestMinDistSq = -1f;

            for (int c = 0; c < 12; c++)
            {
                Vector2 candidate = c == 0
                    ? bestPos
                    : new Vector2(Random.Range(-960f, 960f), Random.Range(-540f, 540f));

                float minDistSq = float.MaxValue;
                bool hasAnyNeighbor = false;

                if (stars != null)
                {
                    for (int j = 0; j < stars.Length; j++)
                    {
                        if (j == skipIndex) continue;
                        var other = stars[j];
                        if (other == null || other.Rect == null) continue;

                        hasAnyNeighbor = true;
                        Vector2 diff = candidate - other.Rect.anchoredPosition;
                        float distSq = diff.sqrMagnitude;
                        if (distSq < minDistSq)
                            minDistSq = distSq;
                    }
                }

                if (!hasAnyNeighbor)
                    return candidate;

                if (minDistSq > bestMinDistSq)
                {
                    bestMinDistSq = minDistSq;
                    bestPos = candidate;
                }
            }

            return bestPos;
        }

        private static void TickTwinkleStars(TwinkleStar[] stars, float dt)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                var s = stars[i];
                s.Elapsed += dt * s.SpeedMultiplier;
                if (s.Elapsed >= s.Duration)
                {
                    s.Elapsed -= s.Duration;
                    s.Duration = Random.Range(2.4f, 3.8f);
                    s.Rect.anchoredPosition = PickWellSpacedPosition(stars, i);
                }
                ApplyTwinkleStarVisual(s);
            }
        }

        private static void ApplyTwinkleStarVisual(TwinkleStar s)
        {
            float t = Mathf.Clamp01(s.Elapsed / Mathf.Max(0.1f, s.Duration));
            float scale;
            float alpha;

            if (t < 0.24f)
            {
                float p = t / 0.24f;
                float ease = 1f - Mathf.Pow(1f - p, 3f);
                scale = ease;
                alpha = ease;
            }
            else if (t < 0.72f)
            {
                float holdT = (t - 0.24f) / 0.48f;
                scale = 1f + 0.06f * Mathf.Sin(holdT * Mathf.PI);
                alpha = 0.92f + 0.08f * Mathf.Sin(holdT * Mathf.PI * 2f);
            }
            else
            {
                float p = (t - 0.72f) / 0.28f;
                float ease = 1f - p * p;
                scale = ease;
                alpha = ease;
            }

            s.Rect.localScale = Vector3.one * scale;
            s.Rect.localRotation = Quaternion.identity;
            var c = s.BaseColor;
            c.a *= alpha;
            s.Img.color = c;
        }

        private FallingComet CreateFallingComet(Transform parent, string name, float headSize, float tailLen, Color color)
        {
            var root = new GameObject(name).AddComponent<RectTransform>();
            root.transform.SetParent(parent, false);
            root.sizeDelta = new Vector2(headSize, headSize);

            var tailCol = new Color(color.r, color.g, color.b, color.a * 0.85f);
            var tailImg = CreateImage("Tail", root, _cometTailSprite, tailCol);
            tailImg.rectTransform.pivot = new Vector2(0f, 0.5f);
            tailImg.rectTransform.anchoredPosition = Vector2.zero;
            tailImg.rectTransform.sizeDelta = new Vector2(tailLen, 16f);
            tailImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var headImg = CreateImage("Head", root, _starSprite, color);
            headImg.rectTransform.sizeDelta = new Vector2(headSize, headSize);

            return new FallingComet
            {
                Root = root,
                HeadRect = headImg.rectTransform,
                TailRect = tailImg.rectTransform,
                HeadImg = headImg,
                TailImg = tailImg,
                HeadSize = headSize,
                HeadSpinRate = -Random.Range(24f, 44f)
            };
        }

        private static void ResetFallingComet(FallingComet c, bool initialPrewarm, int index, int total)
        {
            c.Speed = Random.Range(230f, 330f);
            float spawnX = Random.Range(-300f, 1350f);
            float spawnY = 660f;
            Vector2 dir = new Vector2(-0.70710678f, -0.70710678f);
            float travel = initialPrewarm ? (index / (float)Mathf.Max(1, total)) * 1450f : 0f;
            c.Pos = new Vector2(spawnX, spawnY) + dir * travel;
            c.Root.anchoredPosition = c.Pos;
        }

        private void TickFallingComets(float dt)
        {
            Vector2 dir = new Vector2(-0.70710678f, -0.70710678f);
            for (int i = 0; i < _comets.Length; i++)
            {
                var c = _comets[i];
                c.Pos += dir * (c.Speed * dt);
                c.HeadAngle = (c.HeadAngle + c.HeadSpinRate * dt) % 360f;
                c.Root.anchoredPosition = c.Pos;
                c.HeadRect.localRotation = Quaternion.Euler(0f, 0f, c.HeadAngle);

                if (c.Pos.y < -820f || c.Pos.x < -1260f)
                {
                    ResetFallingComet(c, false, i, _comets.Length);
                }
            }
        }

        private FallingMeteor CreateFallingMeteor(
            Transform parent,
            string name,
            float headSize,
            float tailLen,
            Color color)
        {
            var root = new GameObject(name).AddComponent<RectTransform>();
            root.transform.SetParent(parent, false);
            root.sizeDelta = new Vector2(headSize, headSize);

            var tailCol = new Color(color.r, color.g, color.b, color.a * 0.86f);
            var tailImg = CreateImage("KiteTail", root, _kiteTailSprite, tailCol);
            tailImg.rectTransform.pivot = new Vector2(0f, 0.5f);
            tailImg.rectTransform.anchoredPosition = Vector2.zero;
            tailImg.rectTransform.sizeDelta = new Vector2(tailLen, 58f);
            tailImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var headPivot = BuildMeteorHead(root, headSize, color);

            return new FallingMeteor
            {
                Root = root,
                HeadPivot = headPivot,
                TailRect = tailImg.rectTransform,
                HeadSize = headSize,
                HeadAngle = Random.Range(0f, 90f),
                HeadSpinRate = -Random.Range(42f, 62f)
            };
        }

        private RectTransform BuildMeteorHead(Transform parent, float headSize, Color color)
        {
            var headPivot = new GameObject("HeadPivot").AddComponent<RectTransform>();
            headPivot.transform.SetParent(parent, false);
            headPivot.sizeDelta = new Vector2(headSize, headSize);

            var mainStar = CreateImage("MainStar", headPivot, _starSprite, color);
            mainStar.rectTransform.sizeDelta = new Vector2(headSize, headSize);

            float spikeRadius = headSize * 0.44f;
            float spikeLen = headSize * 0.40f;
            float spikeWid = headSize * 0.105f;
            for (int k = 0; k < 4; k++)
            {
                float deg = 45f + k * 90f;
                float rad = deg * Mathf.Deg2Rad;
                var spike = CreateImage($"DiagSpike_{k}", headPivot, _thinDiamondSprite, color);
                spike.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * spikeRadius;
                spike.rectTransform.sizeDelta = new Vector2(spikeLen, spikeWid);
                spike.rectTransform.localRotation = Quaternion.Euler(0f, 0f, deg);
            }

            return headPivot;
        }

        private static void ResetFallingMeteor(FallingMeteor m, bool initialPrewarm, int index, int total)
        {
            m.Speed = Random.Range(520f, 680f);
            float spawnX = Random.Range(-200f, 1450f);
            float spawnY = 740f;
            Vector2 dir = new Vector2(-0.70710678f, -0.70710678f);
            float travel = initialPrewarm ? (index / (float)Mathf.Max(1, total)) * 1650f : 0f;
            m.Pos = new Vector2(spawnX, spawnY) + dir * travel;
            m.Root.anchoredPosition = m.Pos;
        }

        private void TickFallingMeteors(float dt)
        {
            Vector2 dir = new Vector2(-0.70710678f, -0.70710678f);
            for (int i = 0; i < _meteors.Length; i++)
            {
                var m = _meteors[i];
                m.Pos += dir * (m.Speed * dt);
                m.Root.anchoredPosition = m.Pos;

                m.HeadAngle = (m.HeadAngle + m.HeadSpinRate * dt) % 360f;
                m.HeadPivot.localRotation = Quaternion.Euler(0f, 0f, m.HeadAngle);

                if (m.Pos.y < -880f || m.Pos.x < -1320f)
                {
                    ResetFallingMeteor(m, false, i, _meteors.Length);
                }
            }
        }

        private RadialProjectile CreateRadialProjectile(Transform parent, string name, bool isMeteor, Color motifColor)
        {
            var root = new GameObject(name).AddComponent<RectTransform>();
            root.transform.SetParent(parent, false);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            float headSize = isMeteor ? Random.Range(185f, 225f) : Random.Range(112f, 136f);
            root.sizeDelta = new Vector2(headSize, headSize);

            RectTransform tailRect;
            if (isMeteor)
            {
                var tailImg = CreateImage("KiteTail", root, _kiteTailSprite, new Color(motifColor.r, motifColor.g, motifColor.b, 0.86f));
                tailImg.rectTransform.pivot = new Vector2(0f, 0.5f);
                tailImg.rectTransform.anchoredPosition = Vector2.zero;
                tailImg.rectTransform.sizeDelta = new Vector2(Random.Range(320f, 410f), 54f);
                tailRect = tailImg.rectTransform;
            }
            else
            {
                var tailImg = CreateImage("CometTail", root, _cometTailSprite, new Color(motifColor.r, motifColor.g, motifColor.b, 0.85f));
                tailImg.rectTransform.pivot = new Vector2(0f, 0.5f);
                tailImg.rectTransform.anchoredPosition = Vector2.zero;
                tailImg.rectTransform.sizeDelta = new Vector2(Random.Range(260f, 340f), 16f);
                tailRect = tailImg.rectTransform;
            }

            RectTransform headPivot;
            if (isMeteor)
            {
                headPivot = BuildMeteorHead(root, headSize, motifColor);
            }
            else
            {
                var headImg = CreateImage("HeadStar", root, _starSprite, motifColor);
                headImg.rectTransform.sizeDelta = new Vector2(headSize, headSize);
                headPivot = headImg.rectTransform;
            }

            return new RadialProjectile
            {
                IsMeteor = isMeteor,
                Root = root,
                HeadPivot = headPivot,
                TailRect = tailRect,
                Group = group,
                HeadSize = headSize,
                HeadAngle = Random.Range(0f, 90f),
                HeadSpinRate = -Random.Range(42f, 62f)
            };
        }

        private void ResetRadialProjectile(RadialProjectile p, bool initialPrewarm, int index, int total)
        {
            p.Speed = p.IsMeteor ? Random.Range(364f, 476f) : Random.Range(340f, 460f);
            float sector = (index / (float)Mathf.Max(1, total)) * 360f;
            p.AngleDeg = sector + Random.Range(-28f, 28f);
            float rad = p.AngleDeg * Mathf.Deg2Rad;
            p.Dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            p.Radius = initialPrewarm ? Mathf.Lerp(120f, 1100f, index / (float)Mathf.Max(1, total)) : 50f;
            p.TailRect.localRotation = Quaternion.Euler(0f, 0f, p.AngleDeg + 180f);
            ApplyRadialProjectileVisual(p);
        }

        private void TickNovaProjectiles(float dt)
        {
            for (int i = 0; i < _novaProjectiles.Length; i++)
            {
                var p = _novaProjectiles[i];
                p.Radius += p.Speed * dt;

                if (p.IsMeteor)
                {
                    p.HeadAngle = (p.HeadAngle + p.HeadSpinRate * dt) % 360f;
                    p.HeadPivot.localRotation = Quaternion.Euler(0f, 0f, p.HeadAngle);
                }
                else
                {
                    p.HeadPivot.localRotation = Quaternion.Euler(0f, 0f, p.AngleDeg - 45f);
                }

                ApplyRadialProjectileVisual(p);

                if (p.Radius > 1350f)
                {
                    ResetRadialProjectile(p, false, i, _novaProjectiles.Length);
                }
            }
        }

        private void ApplyRadialProjectileVisual(RadialProjectile p)
        {
            p.Root.anchoredPosition = new Vector2(0f, _novaCenterY) + p.Dir * p.Radius;
            float emerge = Mathf.Clamp01((p.Radius - 50f) / 140f);
            float scale = Mathf.Lerp(0.45f, 1.0f, 1f - Mathf.Pow(1f - emerge, 2f));
            p.Root.localScale = Vector3.one * scale;
            p.Group.alpha = emerge;
        }

        private void TickNovaCenterAndOrbit(float dt)
        {
            _novaCenterPulseTime += dt;
            _novaOrbitAngle = (_novaOrbitAngle + 22f * dt) % 360f;

            float pulseA = 1f + 0.03f * Mathf.Sin(_novaCenterPulseTime * 1.9f);
            float pulseB = 1f + 0.03f * Mathf.Cos(_novaCenterPulseTime * 1.9f);

            if (_novaCenterStarA != null)
            {
                _novaCenterStarA.localRotation = Quaternion.Euler(0f, 0f, -14f * _novaCenterPulseTime);
                _novaCenterStarA.localScale = Vector3.one * pulseA;
            }
            if (_novaCenterStarB != null)
            {
                _novaCenterStarB.localRotation = Quaternion.Euler(0f, 0f, 45f + 10f * _novaCenterPulseTime);
                _novaCenterStarB.localScale = Vector3.one * pulseB;
            }

            for (int i = 0; i < _novaOrbitStars.Length; i++)
            {
                _novaOrbitStars[i].SelfSpin = (_novaOrbitStars[i].SelfSpin - 48f * dt) % 360f;
            }
            UpdateNovaOrbitPositions();
        }

        private void UpdateNovaOrbitPositions()
        {
            for (int i = 0; i < _novaOrbitStars.Length; i++)
            {
                var o = _novaOrbitStars[i];
                if (o.Rect == null) continue;
                float deg = o.BaseAngleDeg + _novaOrbitAngle;
                float rad = deg * Mathf.Deg2Rad;
                o.Rect.anchoredPosition = new Vector2(Mathf.Cos(rad) * o.Radius, _novaCenterY + Mathf.Sin(rad) * o.Radius);
                o.Rect.localRotation = Quaternion.Euler(0f, 0f, o.SelfSpin);
            }
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
