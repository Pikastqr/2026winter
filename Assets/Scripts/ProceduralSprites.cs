using UnityEngine;

namespace DoubleMouse
{
    public static class ProceduralSprites
    {
        public static Sprite CreateCrosshairSprite(int size = 128)
        {
            var tex = NewTexture(size, size);
            var pixels = new Color32[size * size];
            float aa = 1.5f / size;
            float ringRadius = 0.26f;
            float ringHalfWidth = 0.038f;
            float tickHalfWidth = 0.032f;
            float tickMin = 0.14f;
            float tickMax = 0.45f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) / size - 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float distCenter = Mathf.Sqrt(dx * dx + dy * dy);
                    float dRing = Mathf.Abs(distCenter - ringRadius) - ringHalfWidth;

                    float ax = Mathf.Abs(dx);
                    float ay = Mathf.Abs(dy);
                    float dHoriz = Mathf.Max(ay - tickHalfWidth, Mathf.Max(tickMin - ax, ax - tickMax));
                    float dVert = Mathf.Max(ax - tickHalfWidth, Mathf.Max(tickMin - ay, ay - tickMax));

                    float d = Mathf.Min(dRing, Mathf.Min(dHoriz, dVert));
                    byte aByte = AlphaToByte(0.5f - d / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateRoundedRectSprite(int size = 96, int radius = 18)
        {
            var tex = NewTexture(size, size);
            var pixels = new Color32[size * size];
            float r = radius;
            float half = size * 0.5f;
            float innerHalf = half - r;

            for (int y = 0; y < size; y++)
            {
                float py = Mathf.Abs((y + 0.5f) - half);
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - half);
                    float qx = Mathf.Max(px - innerHalf, 0f);
                    float qy = Mathf.Max(py - innerHalf, 0f);
                    float dist = Mathf.Sqrt(qx * qx + qy * qy) - r;
                    byte aByte = AlphaToByte(0.5f - dist);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        public static Sprite CreateBorderedRoundedRectSprite(
            int width,
            int height,
            float cornerRadius,
            float borderPx,
            Color fillColor,
            Color borderColor)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float r = Mathf.Clamp(cornerRadius, 1f, Mathf.Min(width, height) * 0.5f - 1f);
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float innerHalfW = halfW - r;
            float innerHalfH = halfH - r;
            float aa = 1.25f;

            for (int y = 0; y < height; y++)
            {
                float py = Mathf.Abs((y + 0.5f) - halfH);
                for (int x = 0; x < width; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - halfW);
                    float qx = Mathf.Max(px - innerHalfW, 0f);
                    float qy = Mathf.Max(py - innerHalfH, 0f);
                    float dist = Mathf.Sqrt(qx * qx + qy * qy) - r;

                    float outerAlpha = Mathf.Clamp01(0.5f - dist / aa);
                    if (outerAlpha <= 0.001f)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color c;
                    if (borderPx > 0f)
                    {
                        float innerMix = Mathf.Clamp01(0.5f - (dist + borderPx) / aa);
                        c = Color.Lerp(borderColor, fillColor, innerMix);
                    }
                    else
                    {
                        c = fillColor;
                    }

                    c.a *= outerAlpha;
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateCapsuleSprite(int size = 128)
        {
            int radius = Mathf.Max(1, (size / 2) - 2);
            return CreateRoundedRectSprite(size, radius);
        }

        public static Sprite CreateCircleSprite(int size = 64)
        {
            var tex = NewTexture(size, size);
            var pixels = new Color32[size * size];
            float aa = 1.5f / size;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) / size - 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - 0.46f;
                    byte aByte = AlphaToByte(0.5f - d / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateThickRingSprite(int size = 160, float innerR = 0.255f, float outerR = 0.455f)
        {
            var tex = NewTexture(size, size);
            var pixels = new Color32[size * size];
            float aa = 1.6f / size;
            float midR = (innerR + outerR) * 0.5f;
            float halfW = (outerR - innerR) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) / size - 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float d = Mathf.Abs(r - midR) - halfW;
                    byte aByte = AlphaToByte(0.5f - d / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateThinRingSprite(int size = 160)
        {
            return CreateThickRingSprite(size, 0.415f, 0.465f);
        }

        public static Sprite CreateHollowStarSprite(int size = 256, float halfWidth = 0.042f)
        {
            var tex = NewTexture(size, size);
            const int numVertices = 10;
            var poly = new Vector2[numVertices];
            const float outerR = 0.41f;
            const float innerR = 0.19f;

            for (int i = 0; i < numVertices; i++)
            {
                float angle = Mathf.PI * 0.5f + i * (Mathf.PI / 5f);
                float r = (i % 2 == 0) ? outerR : innerR;
                poly[i] = new Vector2(0.5f + Mathf.Cos(angle) * r, 0.5f + Mathf.Sin(angle) * r);
            }

            var pixels = new Color32[size * size];
            float aa = 1.8f / size;

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly);
                    float d = Mathf.Abs(dist) - halfWidth;
                    byte aByte = AlphaToByte(0.5f - d / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateThinHollowStarSprite(int size = 512)
        {
            return CreateHollowStarSprite(size, 0.021f);
        }

        public static Sprite CreateTriangleSprite(int size = 96)
        {
            var tex = NewTexture(size, size);
            var poly = new[]
            {
                new Vector2(0.88f, 0.50f),
                new Vector2(0.16f, 0.88f),
                new Vector2(0.16f, 0.12f)
            };

            var pixels = new Color32[size * size];
            float aa = 1.6f / size;

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly);
                    byte aByte = AlphaToByte(0.5f - dist / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateHollowTriangleSprite(int size = 128, float strokeHalf = 0.045f)
        {
            var tex = NewTexture(size, size);
            var poly = new[]
            {
                new Vector2(0.84f, 0.50f),
                new Vector2(0.18f, 0.85f),
                new Vector2(0.18f, 0.15f)
            };

            var pixels = new Color32[size * size];
            float aa = 1.6f / size;

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly);
                    float d = Mathf.Abs(dist) - strokeHalf;
                    byte aByte = AlphaToByte(0.5f - d / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateCornerTriangleSprite(int size = 128)
        {
            var tex = NewTexture(size, size);
            var poly = new[]
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(1.0f, 0.0f),
                new Vector2(0.0f, 1.0f)
            };

            var pixels = new Color32[size * size];
            float aa = 1.5f / size;

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly);
                    byte aByte = AlphaToByte(0.5f - dist / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Creates the 4 circular difficulty emblems matching the reference artwork:
        /// Stardust (4-point cross star), Comet (4-point X star), Meteor (7-point spiky star), Nova (10-point supernova burst).
        /// </summary>
        public static Sprite CreateDifficultyEmblemSprite(RhythmDifficulty diff, int size = 256)
        {
            var tex = NewTexture(size, size);
            Color accent = RhythmDifficultyInfo.GetAccentColor(diff);
            Color innerBg = RhythmDifficultyInfo.GetInnerBadgeColor(diff);

            Vector2[] starPoly = BuildDifficultyStarPolygon(diff);
            var pixels = new Color32[size * size];
            float aa = 1.6f / size;

            const float outerCircleR = 0.47f;
            const float ringInnerR = 0.405f;

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size;
                float dy = py - 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size;
                    float dx = px - 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    float outerAlpha = Mathf.Clamp01(0.5f - (r - outerCircleR) / aa);
                    if (outerAlpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Ring factor (1 on outer ring, 0 inside circle)
                    float ringMix = Mathf.Clamp01(0.5f + (r - ringInnerR) / aa);

                    // Star inside
                    float dStar = SignedDistancePolygon(new Vector2(px, py), starPoly);
                    float starMix = Mathf.Clamp01(0.5f - dStar / aa);

                    float accentMix = Mathf.Max(ringMix, starMix);
                    Color c = Color.Lerp(innerBg, accent, accentMix);
                    c.a = outerAlpha;
                    pixels[y * size + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Vector2[] BuildDifficultyStarPolygon(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust:
                {
                    // 4-point vertical/horizontal cross star
                    var poly = new Vector2[8];
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = Mathf.PI * 0.5f + i * (Mathf.PI * 0.25f);
                        float rad = (i % 2 == 0) ? 0.36f : 0.105f;
                        poly[i] = new Vector2(0.5f + Mathf.Cos(ang) * rad, 0.5f + Mathf.Sin(ang) * rad);
                    }
                    return poly;
                }
                case RhythmDifficulty.Comet:
                {
                    // 4-point diagonal X star
                    var poly = new Vector2[8];
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = Mathf.PI * 0.25f + i * (Mathf.PI * 0.25f);
                        float rad = (i % 2 == 0) ? 0.35f : 0.135f;
                        poly[i] = new Vector2(0.5f + Mathf.Cos(ang) * rad, 0.5f + Mathf.Sin(ang) * rad);
                    }
                    return poly;
                }
                case RhythmDifficulty.Meteor:
                {
                    // 7-point spiky star
                    const int spikes = 7;
                    var poly = new Vector2[spikes * 2];
                    for (int i = 0; i < spikes * 2; i++)
                    {
                        float ang = Mathf.PI * 0.5f + i * (Mathf.PI / spikes);
                        float rad = (i % 2 == 0) ? 0.34f : 0.145f;
                        poly[i] = new Vector2(0.5f + Mathf.Cos(ang) * rad, 0.5f + Mathf.Sin(ang) * rad);
                    }
                    return poly;
                }
                default: // Nova
                {
                    // 10-point supernova burst with alternating major/minor spikes
                    const int spikes = 10;
                    var poly = new Vector2[spikes * 2];
                    for (int i = 0; i < spikes * 2; i++)
                    {
                        float ang = Mathf.PI * 0.55f + i * (Mathf.PI / spikes);
                        float rad;
                        if (i % 2 == 1)
                        {
                            rad = 0.145f;
                        }
                        else
                        {
                            int spikeIdx = i / 2;
                            rad = (spikeIdx % 2 == 0) ? 0.385f : 0.295f;
                        }
                        poly[i] = new Vector2(0.5f + Mathf.Cos(ang) * rad, 0.5f + Mathf.Sin(ang) * rad);
                    }
                    return poly;
                }
            }
        }

        /// <summary>
        /// 12-point starburst frame used behind diamond song jackets on the Song Select screen.
        /// </summary>
        public static Sprite CreateStarburstFrameSprite(int size = 384)
        {
            var tex = NewTexture(size, size);
            const int spikes = 12;
            var poly = new Vector2[spikes * 2];
            for (int i = 0; i < spikes * 2; i++)
            {
                float ang = Mathf.PI * 0.5f + i * (Mathf.PI / spikes);
                float rad;
                if (i % 2 == 1)
                {
                    rad = 0.335f;
                }
                else
                {
                    int k = i / 2;
                    // Cardinal points slightly longer to create the diamond-star silhouette in the mockup
                    rad = (k % 3 == 0) ? 0.485f : 0.435f;
                }
                poly[i] = new Vector2(0.5f + Mathf.Cos(ang) * rad, 0.5f + Mathf.Sin(ang) * rad);
            }

            var pixels = new Color32[size * size];
            float aa = 1.6f / size;

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly);
                    byte aByte = AlphaToByte(0.5f - dist / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateDiamondSprite(int size = 256)
        {
            var tex = NewTexture(size, size);
            var pixels = new Color32[size * size];
            float aa = 1.6f / size;

            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Abs((y + 0.5f) / size - 0.5f);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / size - 0.5f);
                    float d = (dx + dy - 0.485f) * 0.70710678f;
                    byte aByte = AlphaToByte(0.5f - d / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateDefaultJacketSprite(Color colorA, Color colorB, int size = 256)
        {
            var tex = NewTexture(size, size);
            var pixels = new Color32[size * size];
            float aa = 1.6f / size;

            var starPoly = new Vector2[8];
            for (int i = 0; i < 8; i++)
            {
                float ang = Mathf.PI * 0.5f + i * (Mathf.PI * 0.25f);
                float rad = (i % 2 == 0) ? 0.22f : 0.07f;
                starPoly[i] = new Vector2(0.5f + Mathf.Cos(ang) * rad, 0.5f + Mathf.Sin(ang) * rad);
            }

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size;
                    float diag = Mathf.Clamp01((px * 0.65f + py * 0.85f) * 0.72f);
                    Color bg = Color.Lerp(colorA, colorB, diag);

                    float dx = px - 0.5f;
                    float dy = py - 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    // Concentric cosmic rings
                    float ring1 = Mathf.Clamp01(0.5f - (Mathf.Abs(r - 0.30f) - 0.012f) / aa);
                    float ring2 = Mathf.Clamp01(0.5f - (Mathf.Abs(r - 0.39f) - 0.006f) / aa);
                    float star = Mathf.Clamp01(0.5f - SignedDistancePolygon(new Vector2(px, py), starPoly) / aa);

                    Color c = Color.Lerp(bg, new Color(1f, 1f, 1f, 1f), Mathf.Max(star * 0.92f, Mathf.Max(ring1 * 0.65f, ring2 * 0.38f)));
                    c.a = 1f;
                    pixels[y * size + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateHexagonButtonSprite(int width = 380, int height = 190, float borderNorm = 0.04f)
        {
            var tex = NewTexture(width, height);
            float aspect = (float)width / height;
            // Hexagon in aspect-corrected space [0..aspect] x [0..1]
            var poly = new[]
            {
                new Vector2(aspect * 0.22f, 0.96f),
                new Vector2(aspect * 0.78f, 0.96f),
                new Vector2(aspect * 0.98f, 0.50f),
                new Vector2(aspect * 0.78f, 0.04f),
                new Vector2(aspect * 0.22f, 0.04f),
                new Vector2(aspect * 0.02f, 0.50f)
            };

            var pixels = new Color32[width * height];
            float aa = 1.6f / height;

            Color fillCol = new Color32(236, 0, 220, 255);   // Bright Magenta matching mockup
            Color borderCol = new Color32(42, 0, 68, 255);   // Dark Purple outline

            for (int y = 0; y < height; y++)
            {
                float py = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float px = ((x + 0.5f) / width) * aspect;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly);
                    float outerAlpha = Mathf.Clamp01(0.5f - dist / aa);
                    if (outerAlpha <= 0.001f)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float innerMix = Mathf.Clamp01(0.5f - (dist + borderNorm) / aa);
                    Color c = Color.Lerp(borderCol, fillCol, innerMix);
                    c.a = outerAlpha;
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Trapezoid / slanted parallelogram panel sprite for top-left banner, bottom setting tabs, and result back button.
        /// Coordinates of top/bottom corners are given in normalized X [0..1].
        /// </summary>
        public static Sprite CreateTrapezoidSprite(
            int width,
            int height,
            float topLeftX,
            float topRightX,
            float bottomLeftX,
            float bottomRightX,
            Color bottomColor,
            Color topColor,
            Color topEdgeHighlight,
            float topEdgeNorm = 0.06f)
        {
            var tex = NewTexture(width, height);
            float aspect = (float)width / height;
            var poly = new[]
            {
                new Vector2(bottomLeftX * aspect, 0.0f),
                new Vector2(bottomRightX * aspect, 0.0f),
                new Vector2(topRightX * aspect, 1.0f),
                new Vector2(topLeftX * aspect, 1.0f)
            };

            var pixels = new Color32[width * height];
            float aa = 1.5f / height;

            for (int y = 0; y < height; y++)
            {
                float py = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float px = ((x + 0.5f) / width) * aspect;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly);
                    float alpha = Mathf.Clamp01(0.5f - dist / aa);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color c = Color.Lerp(bottomColor, topColor, py);
                    if (topEdgeNorm > 0f && py >= 1f - topEdgeNorm)
                    {
                        float t = Mathf.Clamp01((py - (1f - topEdgeNorm)) / Mathf.Max(0.005f, aa * 2f));
                        c = Color.Lerp(c, topEdgeHighlight, t);
                    }
                    c.a *= alpha;
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Horizontal cyan-to-magenta gradient frame for the Title screen border.
        /// </summary>
        public static Sprite CreateTitleBorderSprite(int width = 960, int height = 540, int borderPx = 15)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];
            Color leftCol = new Color32(0, 240, 255, 255);
            Color rightCol = new Color32(255, 0, 255, 255);

            for (int y = 0; y < height; y++)
            {
                bool yEdge = (y < borderPx || y >= height - borderPx);
                for (int x = 0; x < width; x++)
                {
                    bool xEdge = (x < borderPx || x >= width - borderPx);
                    if (!xEdge && !yEdge)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }
                    float t = (float)x / Mathf.Max(1, width - 1);
                    Color c = Color.Lerp(leftCol, rightCol, t);
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Exact 8-pointed octagram (union of axis-aligned square and 45-degree diamond) for song jackets.
        /// </summary>
        public static Sprite CreateOctagramFrameSprite(int size = 512)
        {
            var tex = NewTexture(size, size);
            var pixels = new Color32[size * size];
            float aa = 1.6f / size;

            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Abs((y + 0.5f) / size - 0.5f);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / size - 0.5f);
                    float dSquare = Mathf.Max(dx, dy) - 0.315f;
                    float dDiamond = (dx + dy - 0.485f) * 0.70710678f;
                    float dist = Mathf.Min(dSquare, dDiamond);
                    byte aByte = AlphaToByte(0.5f - dist / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Solid right-pointing triangle with rounded corners for carousel and difficulty arrows.
        /// </summary>
        public static Sprite CreateRoundedTriangleSprite(int size = 160, float cornerRadius = 0.06f)
        {
            var tex = NewTexture(size, size);
            var poly = new[]
            {
                new Vector2(0.84f, 0.50f),
                new Vector2(0.20f, 0.86f),
                new Vector2(0.20f, 0.14f)
            };

            var pixels = new Color32[size * size];
            float aa = 1.6f / size;

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly) - cornerRadius;
                    byte aByte = AlphaToByte(0.5f - dist / aa);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// White rectangle with flat top edge (flush with screen top) and rounded bottom corners.
        /// </summary>
        public static Sprite CreateBottomRoundedRectSprite(int width = 440, int height = 190, float bottomRadius = 26f)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float r = Mathf.Clamp(bottomRadius, 1f, Mathf.Min(width * 0.5f, height));

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float dist;
                    if (py < r && (px < r || px > width - r))
                    {
                        float cx = px < r ? r : (width - r);
                        float dx = px - cx;
                        float dy = py - r;
                        dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    }
                    else
                    {
                        float dLeft = -px;
                        float dRight = px - width;
                        float dBottom = -py;
                        dist = Mathf.Max(dBottom, Mathf.Max(dLeft, dRight));
                    }

                    byte aByte = AlphaToByte(0.5f - dist);
                    pixels[y * width + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Flat-top/flat-bottom hexagon button with crisp dark border for Song Select Start button.
        /// </summary>
        public static Sprite CreateBorderedHexagonSprite(int width = 500, int height = 320, float borderPx = 14f)
        {
            var tex = NewTexture(width, height);
            float aspect = (float)width / height;
            var poly = new[]
            {
                new Vector2(aspect * 0.21f, 0.992f),
                new Vector2(aspect * 0.79f, 0.992f),
                new Vector2(aspect * 0.995f, 0.50f),
                new Vector2(aspect * 0.79f, 0.008f),
                new Vector2(aspect * 0.21f, 0.008f),
                new Vector2(aspect * 0.005f, 0.50f)
            };

            var pixels = new Color32[width * height];
            float aa = 1.6f / height;
            float borderNorm = Mathf.Max(0f, borderPx / height);

            Color fillCol = new Color32(232, 0, 255, 255);
            Color borderCol = new Color32(40, 0, 60, 255);

            for (int y = 0; y < height; y++)
            {
                float py = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float px = ((x + 0.5f) / width) * aspect;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly);
                    float outerAlpha = Mathf.Clamp01(0.5f - dist / aa);
                    if (outerAlpha <= 0.001f)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float innerMix = Mathf.Clamp01(0.5f - (dist + borderNorm) / aa);
                    Color c = Color.Lerp(borderCol, fillCol, innerMix);
                    c.a = outerAlpha;
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Trapezoid or slanted parallelogram with optional crisp border.
        /// </summary>
        public static Sprite CreateBorderedParallelogramSprite(
            int width,
            int height,
            float topLeftX,
            float topRightX,
            float bottomLeftX,
            float bottomRightX,
            float borderPx,
            Color fillColor,
            Color borderColor)
        {
            var tex = NewTexture(width, height);
            float aspect = (float)width / height;
            var poly = new[]
            {
                new Vector2(bottomLeftX * aspect, 0.0f),
                new Vector2(bottomRightX * aspect, 0.0f),
                new Vector2(topRightX * aspect, 1.0f),
                new Vector2(topLeftX * aspect, 1.0f)
            };

            var pixels = new Color32[width * height];
            float aa = 1.5f / height;
            float borderNorm = Mathf.Max(0f, borderPx / height);

            for (int y = 0; y < height; y++)
            {
                float py = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float px = ((x + 0.5f) / width) * aspect;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly);
                    float outerAlpha = Mathf.Clamp01(0.5f - dist / aa);
                    if (outerAlpha <= 0.001f)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color c;
                    if (borderNorm > 0f)
                    {
                        float innerMix = Mathf.Clamp01(0.5f - (dist + borderNorm) / aa);
                        c = Color.Lerp(borderColor, fillColor, innerMix);
                    }
                    else
                    {
                        c = fillColor;
                    }
                    c.a *= outerAlpha;
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Horizontal gradient bar for razor-sharp Title border top/bottom edges at any resolution.
        /// </summary>
        public static Sprite CreateHorizontalGradientSprite(int width, int height, Color leftColor, Color rightColor)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float t = (float)x / Mathf.Max(1, width - 1);
                    Color c = Color.Lerp(leftColor, rightColor, t);
                    c.a = 1f;
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Solid white hollow rectangular border sprite used as a Mask for the animated gradient border.
        /// </summary>
        public static Sprite CreateBorderMaskSprite(int width = 960, int height = 540, int borderPx = 15)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                bool yEdge = (y < borderPx || y >= height - borderPx);
                for (int x = 0; x < width; x++)
                {
                    bool xEdge = (x < borderPx || x >= width - borderPx);
                    pixels[y * width + x] = (xEdge || yEdge)
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(0, 0, 0, 0);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Pure white right triangle split along the bottom-left to top-right diagonal for sliding screen transitions.
        /// </summary>
        public static Sprite CreateDiagonalTriangleSprite(int width = 1280, int height = 720, bool upperLeft = true)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float aa = 1.5f / height;

            for (int y = 0; y < height; y++)
            {
                float py = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float px = (x + 0.5f) / width;
                    float signed = upperLeft ? (py - px + 0.0015f) : (px - py);
                    byte aByte = AlphaToByte(0.5f + signed / aa);
                    pixels[y * width + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Crisp diagonal split background (bottom-left to top-right) for the Song Loading screen.
        /// </summary>
        public static Sprite CreateDiagonalSplitBgSprite(int width, int height, Color topLeftColor, Color bottomRightColor)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float aa = 1.5f / height;

            for (int y = 0; y < height; y++)
            {
                float py = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float px = (x + 0.5f) / width;
                    float signed = py - px;
                    float mix = Mathf.Clamp01(0.5f + signed / aa);
                    Color c = Color.Lerp(bottomRightColor, topLeftColor, mix);
                    c.a = 1f;
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateSoftResultBgSprite(int width = 480, int height = 270)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];

            Color lightLavender = new Color32(224, 184, 255, 255);
            Color deepViolet = new Color32(186, 132, 240, 255);
            Color softGlow = new Color32(242, 218, 255, 255);

            for (int y = 0; y < height; y++)
            {
                float py = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float px = (x + 0.5f) / width;
                    float grad = Mathf.Clamp01(px * 0.58f + (1f - py) * 0.42f);
                    Color baseCol = Color.Lerp(lightLavender, deepViolet, grad);

                    // Subtle diagonal light bands
                    float bandCoord = px * 0.85f + py * 0.55f;
                    float band1 = Mathf.Exp(-Mathf.Pow((bandCoord - 0.52f) * 6.5f, 2f));
                    float band2 = Mathf.Exp(-Mathf.Pow((bandCoord - 0.98f) * 5.2f, 2f));

                    float dx = px - 0.30f;
                    float dy = py - 0.50f;
                    float radial = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 1.35f);

                    float glowMix = Mathf.Clamp01(radial * 0.36f + band1 * 0.14f + band2 * 0.10f);
                    Color c = Color.Lerp(baseCol, softGlow, glowMix);
                    c.a = 1f;
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static AudioClip CreatePopSound()
        {
            const int sampleRate = 44100;
            const float duration = 0.12f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            var data = new float[samples];

            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float freq = Mathf.Lerp(560f, 1180f, norm);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, norm * 8f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - norm, 1.8f);
                data[i] = (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2f) * 0.25f) * env * 0.35f;
            }

            var clip = AudioClip.Create("PopSound", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateCritSound()
        {
            const int sampleRate = 44100;
            const float duration = 0.16f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            var data = new float[samples];

            float p1 = 0f;
            float p2 = 0f;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float f1 = Mathf.Lerp(980f, 1760f, Mathf.Min(1f, norm * 2f));
                float f2 = f1 * 1.5f;
                p1 += 2f * Mathf.PI * f1 / sampleRate;
                p2 += 2f * Mathf.PI * f2 / sampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, norm * 10f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - norm, 1.5f);
                data[i] = (Mathf.Sin(p1) * 0.6f + Mathf.Sin(p2) * 0.4f) * env * 0.34f;
            }

            var clip = AudioClip.Create("CritSound", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateFinishSound()
        {
            const int sampleRate = 44100;
            const float duration = 0.45f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            var data = new float[samples];

            float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.50f };
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float norm = (float)i / samples;
                float sum = 0f;
                for (int n = 0; n < freqs.Length; n++)
                {
                    float start = n * 0.06f;
                    if (t >= start)
                    {
                        float localT = t - start;
                        float env = Mathf.Exp(-localT * 6.5f) * Mathf.Min(1f, localT * 60f);
                        sum += Mathf.Sin(2f * Mathf.PI * freqs[n] * localT) * env;
                    }
                }
                data[i] = sum * 0.18f * (1f - norm * 0.4f);
            }

            var clip = AudioClip.Create("FinishSound", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static Sprite CreateEdgeGlowSprite(int width = 128, int height = 4, bool leftToRight = true)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];

            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;
                if (!leftToRight) u = 1f - u;
                byte aByte = AlphaToByte(Mathf.Pow(Mathf.Clamp01(1f - u), 1.7f));
                var col = new Color32(255, 255, 255, aByte);
                for (int y = 0; y < height; y++)
                {
                    pixels[y * width + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateVerticalGradientEdgeGlowSprite(int width, int height, bool leftToRight, Color32 topColor, Color32 bottomColor)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                Color32 baseCol = Color32.Lerp(bottomColor, topColor, v);
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    if (!leftToRight) u = 1f - u;
                    byte aByte = AlphaToByte(Mathf.Pow(Mathf.Clamp01(1f - u), 1.7f));
                    pixels[y * width + x] = new Color32(baseCol.r, baseCol.g, baseCol.b, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateAllSidesEdgeGlowSprite(int width = 480, int height = 270, float edgeFracX = 208f / 1860f, float edgeFracY = 208f / 1020f)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float invEdgeX = 1f / Mathf.Max(1e-4f, edgeFracX);
            float invEdgeY = 1f / Mathf.Max(1e-4f, edgeFracY);

            for (int y = 0; y < height; y++)
            {
                float fy = (y + 0.5f) / height;
                float uy = Mathf.Clamp01(Mathf.Min(fy, 1f - fy) * invEdgeY);
                float gy = Mathf.Pow(1f - uy, 1.7f);

                for (int x = 0; x < width; x++)
                {
                    float fx = (x + 0.5f) / width;
                    float ux = Mathf.Clamp01(Mathf.Min(fx, 1f - fx) * invEdgeX);
                    float gx = Mathf.Pow(1f - ux, 1.7f);
                    float g = 1f - (1f - gx) * (1f - gy);
                    pixels[y * width + x] = new Color32(255, 255, 255, AlphaToByte(g));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateGradientRaySprite(int width, int height, Color innerColor, Color outerColor)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                float dy = Mathf.Min(y + 0.5f, height - (y + 0.5f));
                float edgeAlpha = Mathf.Clamp01(dy / 2.0f);
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    Color c = Color.Lerp(innerColor, outerColor, u);
                    c.a *= edgeAlpha;
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0f, 0.5f), 100f);
        }

        public static Sprite CreateGradientCapsuleSprite(int width, int height, Color tailColor, Color tipColor)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float cy = height * 0.5f;
            float r = Mathf.Max(1f, cy - 1.5f);
            float ax = cy;
            float bx = width - cy;

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float cx = Mathf.Clamp(px, ax, bx);
                    float dx = px - cx;
                    float dy = py - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((r + 0.75f - dist) / 1.5f);
                    float u = (x + 0.5f) / width;
                    Color c = Color.Lerp(tailColor, tipColor, u);
                    c.a *= alpha;
                    pixels[y * width + x] = ToColor32(c);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateFourPointStarSprite(int size = 256, float innerRatio = 0.25f)
        {
            var tex = NewTexture(size, size);
            var pixels = new Color32[size * size];

            float outerR = size * 0.46f;
            float innerR = outerR * Mathf.Clamp(innerRatio, 0.08f, 0.5f);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            var poly = new Vector2[8];
            for (int i = 0; i < 8; i++)
            {
                float rad = i * Mathf.PI * 0.25f;
                float r = (i % 2 == 0) ? outerR : innerR;
                poly[i] = new Vector2(cx + Mathf.Cos(rad) * r, cy + Mathf.Sin(rad) * r);
            }

            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float dist = SignedDistancePolygon(new Vector2(x + 0.5f, py), poly);
                    byte aByte = AlphaToByte(0.5f - dist / 1.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateCometTailSprite(int width = 256, int height = 32)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float cy = height * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float dy = Mathf.Abs((y + 0.5f) - cy);
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float halfW = Mathf.Lerp(0.42f * height, 0.12f * height, u);
                    float edgeAlpha = Mathf.Clamp01((halfW + 0.75f - dy) / 1.5f);
                    float lengthAlpha = Mathf.Lerp(0.95f, 0f, Mathf.Pow(u, 1.15f));
                    pixels[y * width + x] = new Color32(255, 255, 255, AlphaToByte(edgeAlpha * lengthAlpha));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0f, 0.5f), 100f);
        }

        public static Sprite CreateKiteTailSprite(int width = 256, int height = 64)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float cy = height * 0.5f;
            float splitX = width * 0.28f;
            float halfH = height * 0.44f;
            var poly = new[]
            {
                new Vector2(1.0f, cy),
                new Vector2(splitX, cy + halfH),
                new Vector2(width - 1.5f, cy),
                new Vector2(splitX, cy - halfH)
            };

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float dist = SignedDistancePolygon(new Vector2(px, py), poly);
                    float edgeAlpha = Mathf.Clamp01(0.5f - dist / 1.5f);
                    float u = Mathf.Clamp01(px / width);
                    float lengthAlpha = Mathf.Lerp(0.95f, 0.55f, u);
                    pixels[y * width + x] = new Color32(255, 255, 255, AlphaToByte(edgeAlpha * lengthAlpha));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0f, 0.5f), 100f);
        }

        public static Sprite CreateThinDiamondSprite(int width = 128, int height = 32)
        {
            var tex = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float cx = width * 0.5f;
            float cy = height * 0.5f;
            var poly = new[]
            {
                new Vector2(1.5f, cy),
                new Vector2(cx, height - 2f),
                new Vector2(width - 1.5f, cy),
                new Vector2(cx, 2f)
            };

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < width; x++)
                {
                    float dist = SignedDistancePolygon(new Vector2(x + 0.5f, py), poly);
                    byte aByte = AlphaToByte(0.5f - dist / 1.5f);
                    pixels[y * width + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D NewTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        private static byte AlphaToByte(float alpha)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
        }

        private static Color32 ToColor32(Color c)
        {
            return new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(c.a) * 255f)
            );
        }

        private static float SignedDistancePolygon(Vector2 p, Vector2[] v)
        {
            int n = v.Length;
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;

            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                float proj = Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                Vector2 b = w - e * proj;
                d = Mathf.Min(d, Vector2.Dot(b, b));

                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3))
                {
                    s *= -1f;
                }
            }

            return s * Mathf.Sqrt(d);
        }
    }
}
