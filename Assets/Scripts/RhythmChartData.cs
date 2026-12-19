using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DoubleMouse
{
    public enum RhythmDifficulty
    {
        Stardust = 0,
        Comet = 1,
        Meteor = 2,
        Nova = 3
    }

    public enum RhythmNoteType
    {
        Tap = 0,
        Critical = 1,
        Long = 2,
        LongStart = 2,
        LongMid = 3,
        LongEnd = 4,
        LongEndCritical = 5
    }

    public static class RhythmDifficultyInfo
    {
        public const int Count = 4;

        public static string GetDisplayName(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust: return "Stardust";
                case RhythmDifficulty.Comet: return "Comet";
                case RhythmDifficulty.Meteor: return "Meteor";
                case RhythmDifficulty.Nova: return "Nova";
                default: return diff.ToString();
            }
        }

        public static string GetFileKey(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust: return "Stardust";
                case RhythmDifficulty.Comet: return "Comet";
                case RhythmDifficulty.Meteor: return "Meteor";
                case RhythmDifficulty.Nova: return "Nova";
                default: return "Stardust";
            }
        }

        public static Color GetAccentColor(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust: return new Color32(0, 229, 255, 255);   // Cyan
                case RhythmDifficulty.Comet: return new Color32(230, 255, 0, 255);      // Lemon Yellow
                case RhythmDifficulty.Meteor: return new Color32(255, 26, 26, 255);     // Bright Red
                case RhythmDifficulty.Nova: return new Color32(255, 0, 255, 255);       // Neon Magenta
                default: return Color.white;
            }
        }

        public static Color GetInnerBadgeColor(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust: return new Color32(0, 40, 168, 255);
                case RhythmDifficulty.Comet: return new Color32(166, 118, 0, 255);
                case RhythmDifficulty.Meteor: return new Color32(138, 0, 0, 255);
                case RhythmDifficulty.Nova: return new Color32(120, 0, 176, 255);
                default: return Color.black;
            }
        }

        public static Color GetPlayfieldBorderColor(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust: return new Color32(0, 221, 255, 255);
                case RhythmDifficulty.Comet: return new Color32(229, 255, 0, 255);
                case RhythmDifficulty.Meteor: return new Color32(255, 0, 4, 255);
                case RhythmDifficulty.Nova: return new Color32(255, 0, 255, 255);
                default: return new Color32(255, 0, 255, 255);
            }
        }

        public static Color GetSelectBgColor(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust: return new Color32(0, 28, 110, 255);
                case RhythmDifficulty.Comet: return new Color32(106, 75, 0, 255);
                case RhythmDifficulty.Meteor: return new Color32(110, 0, 12, 255);
                case RhythmDifficulty.Nova: return new Color32(82, 0, 120, 255);
                default: return new Color32(27, 4, 50, 255);
            }
        }

        public static Color GetSelectDarkPanelColor(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust: return new Color32(0, 12, 56, 255);
                case RhythmDifficulty.Comet: return new Color32(51, 34, 0, 255);
                case RhythmDifficulty.Meteor: return new Color32(54, 0, 6, 255);
                case RhythmDifficulty.Nova: return new Color32(30, 0, 46, 255);
                default: return new Color32(20, 0, 36, 255);
            }
        }

        public static Color GetLoadingTopLeftColor(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust: return new Color32(0, 156, 230, 255);
                case RhythmDifficulty.Comet: return new Color32(200, 168, 0, 255);
                case RhythmDifficulty.Meteor: return new Color32(214, 24, 40, 255);
                case RhythmDifficulty.Nova: return new Color32(184, 0, 220, 255);
                default: return new Color32(184, 0, 220, 255);
            }
        }

        public static Color GetLoadingBottomRightColor(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust: return new Color32(0, 56, 158, 255);
                case RhythmDifficulty.Comet: return new Color32(122, 86, 0, 255);
                case RhythmDifficulty.Meteor: return new Color32(122, 0, 16, 255);
                case RhythmDifficulty.Nova: return new Color32(100, 0, 148, 255);
                default: return new Color32(100, 0, 148, 255);
            }
        }

        public static float GetDefaultApproachTime(RhythmDifficulty diff)
        {
            switch (diff)
            {
                case RhythmDifficulty.Stardust: return 1.20f;
                case RhythmDifficulty.Comet: return 1.05f;
                case RhythmDifficulty.Meteor: return 0.90f;
                case RhythmDifficulty.Nova: return 0.76f;
                default: return 1.00f;
            }
        }

        public static RhythmDifficulty Cycle(RhythmDifficulty current, int delta)
        {
            int next = ((int)current + delta) % Count;
            if (next < 0) next += Count;
            return (RhythmDifficulty)next;
        }
    }

    [Serializable]
    public class SongMetadata
    {
        public string id;
        public string title;
        public string audioFile;
        public float bpm = 152.0f;
        public float beatOffset = 0.3197f;
        public float duration = 92.855f;
        public float previewStart = -1f;
        public float previewEnd = -1f;
        public string jacketColorA = "#142878";
        public string jacketColorB = "#E000C8";
        public float volume = 1.0f;
        public bool hidden = false;
    }

    [Serializable]
    public class SongRegistryData
    {
        public List<SongMetadata> songs = new List<SongMetadata>();
    }

    [Serializable]
    public class JacketAnimConfig
    {
        public int frameCount = 0;
        public float frameDuration = 0.6f;
        public bool pointFilter = true;
    }

    public sealed class AnimatedJacketData
    {
        public Sprite[] Frames;
        public float FrameDuration;
    }

    [Serializable]
    public class RhythmNoteData
    {
        public int type;
        public int hand; // 0 = Left (Cyan), 1 = Right (Yellow)
        public int longId;
        public float beat;
        public float time;
        public float endTime;
        public int gx;
        public int gy;
        public float x;
        public float y;
        public float midX;
        public float midY;
        public float endX;
        public float endY;
        public float[] pathX;
        public float[] pathY;
    }

    [Serializable]
    public class DifficultyChart
    {
        public string songId;
        public string difficulty;
        public float approachTime;
        public float bpm;
        public float beatOffset;
        public List<RhythmNoteData> notes;
    }

    [Serializable]
    public class RhythmChartCollection
    {
        public string songTitle;
        public float duration;
        public List<DifficultyChart> difficulties;
    }

    public struct RhythmResultData
    {
        public string SongId;
        public string SongTitle;
        public RhythmDifficulty Difficulty;
        public int Score;
        public int MaxCombo;
        public int PerfectCount;
        public int CriticalPerfectCount;
        public int GreatCount;
        public int GoodCount;
        public int MissCount;
        public int TotalNotes;
        public float AchievementPercent;

        public string GetRank()
        {
            if (Score >= 100000 || AchievementPercent >= 99.9995f) return "X";
            if (AchievementPercent >= 98f) return "S+";
            if (AchievementPercent >= 95f) return "S";
            if (AchievementPercent >= 90f) return "A+";
            if (AchievementPercent >= 85f) return "A";
            if (AchievementPercent >= 80f) return "A-";
            if (AchievementPercent >= 75f) return "B+";
            if (AchievementPercent >= 70f) return "B";
            if (AchievementPercent >= 65f) return "B-";
            if (AchievementPercent >= 60f) return "C+";
            if (AchievementPercent >= 50f) return "C";
            return "C-";
        }
    }

    public static class ChartDatabase
    {
        public static List<SongMetadata> LoadSongs()
        {
            string diskPath = Path.Combine(Application.dataPath, "Resources", "Charts", "songs.json");
            string json = null;

            if (File.Exists(diskPath))
            {
                try
                {
                    json = File.ReadAllText(diskPath);
                }
                catch
                {
                    json = null;
                }
            }

            if (string.IsNullOrEmpty(json))
            {
                var asset = Resources.Load<TextAsset>("Charts/songs");
                if (asset != null)
                {
                    json = asset.text;
                }
            }

            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var reg = JsonUtility.FromJson<SongRegistryData>(json);
                    if (reg != null && reg.songs != null && reg.songs.Count > 0)
                    {
                        return reg.songs;
                    }
                }
                catch
                {
                    // Fall back to default entry below
                }
            }

            return new List<SongMetadata>
            {
                new SongMetadata
                {
                    id = "pikaMusic",
                    title = "ティルリア",
                    audioFile = "pikaMusic.wav",
                    bpm = 136.0f,
                    beatOffset = 0.0f,
                    duration = 105.509f,
                    jacketColorA = "#5AB2FF",
                    jacketColorB = "#1CF200"
                }
            };
        }

        public static DifficultyChart LoadChart(SongMetadata song, RhythmDifficulty difficulty)
        {
            string songId = song != null && !string.IsNullOrEmpty(song.id) ? song.id : "pikaMusic";
            string diffKey = RhythmDifficultyInfo.GetFileKey(difficulty);
            string fileName = $"{songId}_{diffKey}";

            string diskPath = Path.Combine(Application.dataPath, "Resources", "Charts", fileName + ".json");
            string json = null;

            if (File.Exists(diskPath))
            {
                try
                {
                    json = File.ReadAllText(diskPath);
                }
                catch
                {
                    json = null;
                }
            }

            if (string.IsNullOrEmpty(json))
            {
                var asset = Resources.Load<TextAsset>("Charts/" + fileName);
                if (asset != null)
                {
                    json = asset.text;
                }
            }

            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var parsed = JsonUtility.FromJson<DifficultyChart>(json);
                    if (parsed != null)
                    {
                        if (parsed.approachTime <= 0.1f)
                        {
                            parsed.approachTime = RhythmDifficultyInfo.GetDefaultApproachTime(difficulty);
                        }
                        if (parsed.notes == null)
                        {
                            parsed.notes = new List<RhythmNoteData>();
                        }
                        return parsed;
                    }
                }
                catch
                {
                    // Fall through to empty chart
                }
            }

            return new DifficultyChart
            {
                songId = songId,
                difficulty = diffKey,
                approachTime = RhythmDifficultyInfo.GetDefaultApproachTime(difficulty),
                bpm = song != null ? song.bpm : 136.0f,
                beatOffset = song != null ? song.beatOffset : 0.0f,
                notes = new List<RhythmNoteData>()
            };
        }

        public static AudioClip LoadSongAudio(SongMetadata song)
        {
            string rawName = song != null && !string.IsNullOrEmpty(song.audioFile) ? song.audioFile : "pikaMusic.wav";
            string baseName = Path.GetFileNameWithoutExtension(rawName);
            var clip = Resources.Load<AudioClip>("Audio/" + baseName);
            if (clip != null)
            {
                return clip;
            }
            return Resources.Load<AudioClip>("Audio/pikaMusic");
        }

        public static Sprite TryLoadCustomJacket(SongMetadata song)
        {
            if (song == null || string.IsNullOrEmpty(song.id)) return null;
            string resourcePath = "Jackets/" + song.id;
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
            {
                return sprite;
            }

            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                return null;
            }

            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f
            );
        }

        public static Sprite TryLoadCustomJacketSuffix(SongMetadata song, string suffix)
        {
            if (song == null || string.IsNullOrEmpty(song.id) || string.IsNullOrEmpty(suffix)) return null;
            string resourcePath = "Jackets/" + song.id + suffix;
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
            {
                return sprite;
            }

            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                return null;
            }

            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f
            );
        }

        public static AnimatedJacketData TryLoadCustomJacketAnimation(SongMetadata song)
        {
            if (song == null || string.IsNullOrEmpty(song.id)) return null;
            string resourcePath = "Jackets/" + song.id + "_anim";
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                return null;
            }

            JacketAnimConfig cfg = null;
            var cfgAsset = Resources.Load<TextAsset>(resourcePath);
            if (cfgAsset != null && !string.IsNullOrEmpty(cfgAsset.text))
            {
                try
                {
                    cfg = JsonUtility.FromJson<JacketAnimConfig>(cfgAsset.text);
                }
                catch
                {
                    cfg = null;
                }
            }

            int frameCount = (cfg != null && cfg.frameCount > 0)
                ? cfg.frameCount
                : (tex.height > 0 ? Mathf.Max(1, tex.width / tex.height) : 1);
            float frameDuration = (cfg != null && cfg.frameDuration > 0.01f)
                ? cfg.frameDuration
                : 0.6f;
            bool pointFilter = cfg != null ? cfg.pointFilter : (tex.height <= 128);

            tex.wrapMode = TextureWrapMode.Clamp;
            if (pointFilter)
            {
                tex.filterMode = FilterMode.Point;
            }

            var frames = new Sprite[frameCount];
            float fw = (float)tex.width / frameCount;
            for (int i = 0; i < frameCount; i++)
            {
                frames[i] = Sprite.Create(
                    tex,
                    new Rect(i * fw, 0f, fw, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f
                );
            }

            return new AnimatedJacketData
            {
                Frames = frames,
                FrameDuration = frameDuration
            };
        }
    }
}
