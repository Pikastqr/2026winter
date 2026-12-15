#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace DoubleMouse.EditorTools
{
    [InitializeOnLoad]
    public static class ChartEditorLauncher
    {
        private const int Port = 8765;
        private const string EditorUrl = "http://127.0.0.1:8765";

        private static TcpListener s_listener;
        private static Thread s_serverThread;
        private static volatile bool s_running;
        private static string s_projectRoot;

        static ChartEditorLauncher()
        {
            AssemblyReloadEvents.beforeAssemblyReload += StopEmbeddedServer;
            EditorApplication.quitting += StopEmbeddedServer;
        }

        [MenuItem("譜面エディタ/ブラウザで譜面エディタを開く %#e", false, 10)]
        public static void OpenChartEditorInBrowser()
        {
            if (!IsPortListening(Port))
            {
                StartEmbeddedServer();
            }
            Application.OpenURL(EditorUrl);
        }

        [MenuItem("譜面エディタ/内蔵サーバーを再起動", false, 25)]
        public static void RestartEmbeddedServerMenu()
        {
            StopEmbeddedServer();
            if (!IsPortListening(Port))
            {
                StartEmbeddedServer();
            }
            Debug.Log($"[ChartEditor] Server ready at {EditorUrl}");
        }

        private static bool IsPortListening(int port)
        {
            try
            {
                using (var client = new TcpClient())
                {
                    var result = client.BeginConnect(IPAddress.Loopback, port, null, null);
                    bool ok = result.AsyncWaitHandle.WaitOne(TimeSpan.FromMilliseconds(180));
                    if (ok && client.Connected)
                    {
                        client.EndConnect(result);
                        return true;
                    }
                }
            }
            catch
            {
                // Not listening
            }
            return false;
        }

        private static void StartEmbeddedServer()
        {
            if (s_running) return;

            s_projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Directory.GetCurrentDirectory();
            try
            {
                s_listener = new TcpListener(IPAddress.Loopback, Port);
                s_listener.Start();
                s_running = true;

                s_serverThread = new Thread(ServerAcceptLoop)
                {
                    Name = "DoubleMouseChartEditorServer",
                    IsBackground = true
                };
                s_serverThread.Start();
                Debug.Log($"[ChartEditor] Started built-in server at {EditorUrl}");
            }
            catch (Exception ex)
            {
                s_running = false;
                Debug.LogWarning($"[ChartEditor] Could not bind port {Port} (external server may already be running): {ex.Message}");
            }
        }

        private static void StopEmbeddedServer()
        {
            s_running = false;
            try
            {
                s_listener?.Stop();
            }
            catch
            {
                // Ignore
            }
            s_listener = null;
        }

        private static void ServerAcceptLoop()
        {
            while (s_running && s_listener != null)
            {
                TcpClient client = null;
                try
                {
                    client = s_listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(_ => HandleClient(client));
                }
                catch
                {
                    client?.Close();
                    if (!s_running) break;
                }
            }
        }

        private static void HandleClient(TcpClient client)
        {
            using (client)
            {
                client.ReceiveTimeout = 5000;
                client.SendTimeout = 10000;
                using (NetworkStream stream = client.GetStream())
                {
                    try
                    {
                        if (!TryReadHttpRequest(stream, out string method, out string rawTarget, out Dictionary<string, string> headers, out byte[] body))
                        {
                            return;
                        }
                        RouteRequest(stream, method, rawTarget, headers, body);
                    }
                    catch
                    {
                        // Client closed connection
                    }
                }
            }
        }

        private static bool TryReadHttpRequest(
            NetworkStream stream,
            out string method,
            out string rawTarget,
            out Dictionary<string, string> headers,
            out byte[] body)
        {
            method = null;
            rawTarget = null;
            headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            body = Array.Empty<byte>();

            var buf = new byte[16384];
            using (var ms = new MemoryStream())
            {
                int headerEnd = -1;
                while (headerEnd < 0)
                {
                    int read = stream.Read(buf, 0, buf.Length);
                    if (read <= 0) return false;
                    ms.Write(buf, 0, read);

                    byte[] cur = ms.ToArray();
                    headerEnd = FindHeaderEnd(cur);
                    if (cur.Length > 256 * 1024 && headerEnd < 0) return false;
                }

                byte[] all = ms.ToArray();
                string headerText = Encoding.ASCII.GetString(all, 0, headerEnd - 4);
                string[] lines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
                if (lines.Length == 0) return false;

                string[] reqParts = lines[0].Split(' ');
                if (reqParts.Length < 2) return false;
                method = reqParts[0].Trim().ToUpperInvariant();
                rawTarget = reqParts[1].Trim();

                for (int i = 1; i < lines.Length; i++)
                {
                    int colon = lines[i].IndexOf(':');
                    if (colon > 0)
                    {
                        string k = lines[i].Substring(0, colon).Trim();
                        string v = lines[i].Substring(colon + 1).Trim();
                        headers[k] = v;
                    }
                }

                int contentLen = 0;
                if (headers.TryGetValue("Content-Length", out string lenStr))
                {
                    int.TryParse(lenStr, out contentLen);
                }

                if (contentLen > 0)
                {
                    body = new byte[contentLen];
                    int already = Math.Min(contentLen, all.Length - headerEnd);
                    if (already > 0)
                    {
                        Buffer.BlockCopy(all, headerEnd, body, 0, already);
                    }
                    int offset = already;
                    while (offset < contentLen)
                    {
                        int r = stream.Read(body, offset, contentLen - offset);
                        if (r <= 0) break;
                        offset += r;
                    }
                }
                return true;
            }
        }

        private static int FindHeaderEnd(byte[] data)
        {
            for (int i = 0; i <= data.Length - 4; i++)
            {
                if (data[i] == '\r' && data[i + 1] == '\n' && data[i + 2] == '\r' && data[i + 3] == '\n')
                {
                    return i + 4;
                }
            }
            return -1;
        }

        private static void RouteRequest(
            NetworkStream stream,
            string method,
            string rawTarget,
            Dictionary<string, string> headers,
            byte[] body)
        {
            string editorDir = Path.Combine(s_projectRoot, "ChartEditor");
            string chartsDir = Path.Combine(s_projectRoot, "Assets", "Resources", "Charts");
            string audioDir = Path.Combine(s_projectRoot, "Assets", "Resources", "Audio");
            string sfxDir = Path.Combine(s_projectRoot, "Assets", "Resources", "SFX");
            string songsFile = Path.Combine(chartsDir, "songs.json");

            var uri = new Uri("http://127.0.0.1:8765" + rawTarget);
            string cleanPath = Uri.UnescapeDataString(uri.AbsolutePath);

            if (method == "GET" && (cleanPath == "/" || cleanPath == "/index.html"))
            {
                string htmlPath = Path.Combine(editorDir, "index.html");
                if (!File.Exists(htmlPath))
                {
                    WriteResponse(stream, 404, "Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("ChartEditor/index.html not found"));
                    return;
                }
                WriteResponse(stream, 200, "OK", "text/html; charset=utf-8", File.ReadAllBytes(htmlPath));
                return;
            }

            if (method == "GET" && cleanPath == "/api/ping")
            {
                WriteJson(stream, "{\"ok\":true,\"server\":\"UnityEmbedded\"}");
                return;
            }

            if (method == "GET" && cleanPath == "/api/songs")
            {
                Directory.CreateDirectory(chartsDir);
                Directory.CreateDirectory(audioDir);
                SongRegistryData reg = LoadSongsRegistryFromDisk(songsFile);
                string audioJsonArray = BuildAudioFilesJsonArray(audioDir);
                string regJson = JsonUtility.ToJson(reg, true);
                int lastBrace = regJson.LastIndexOf('}');
                string merged = lastBrace > 0
                    ? regJson.Substring(0, lastBrace).TrimEnd() + ",\n  \"availableAudioFiles\": " + audioJsonArray + "\n}\n"
                    : "{\"songs\":[],\"availableAudioFiles\":" + audioJsonArray + "}";
                WriteJson(stream, merged);
                return;
            }

            if (method == "POST" && cleanPath == "/api/songs")
            {
                Directory.CreateDirectory(chartsDir);
                string json = Encoding.UTF8.GetString(body);
                var parsed = JsonUtility.FromJson<SongRegistryData>(json);
                if (parsed == null || parsed.songs == null || parsed.songs.Count == 0)
                {
                    WriteResponse(stream, 400, "Bad Request", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Invalid songs payload"));
                    return;
                }
                File.WriteAllText(songsFile, JsonUtility.ToJson(parsed, true) + "\n", new UTF8Encoding(false));
                string audioJsonArray = BuildAudioFilesJsonArray(audioDir);
                string regJson = JsonUtility.ToJson(parsed, true);
                int lastBrace = regJson.LastIndexOf('}');
                string merged = regJson.Substring(0, lastBrace).TrimEnd() + ",\n  \"ok\": true,\n  \"availableAudioFiles\": " + audioJsonArray + "\n}\n";
                WriteJson(stream, merged);
                return;
            }

            if (method == "POST" && cleanPath == "/api/upload-audio")
            {
                string rawFileName = ParseQueryParam(uri.Query, "filename");
                string safeName = Regex.Replace(Path.GetFileName(rawFileName ?? ""), @"[^A-Za-z0-9._\-]", "_");
                string ext = Path.GetExtension(safeName).ToLowerInvariant();
                if (string.IsNullOrEmpty(safeName) || (ext != ".ogg" && ext != ".mp3" && ext != ".wav"))
                {
                    WriteResponse(stream, 400, "Bad Request", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Use .ogg, .mp3, or .wav"));
                    return;
                }
                Directory.CreateDirectory(audioDir);
                File.WriteAllBytes(Path.Combine(audioDir, safeName), body);
                string audioJsonArray = BuildAudioFilesJsonArray(audioDir);
                WriteJson(stream, "{\"ok\":true,\"audioFile\":\"" + safeName + "\",\"availableAudioFiles\":" + audioJsonArray + "}");
                return;
            }

            Match chartMatch = Regex.Match(cleanPath, @"^/api/chart/([A-Za-z0-9_\-]+)/([A-Za-z0-9_\-]+)$");
            if (chartMatch.Success)
            {
                string songId = chartMatch.Groups[1].Value;
                string diffKey = chartMatch.Groups[2].Value;
                Directory.CreateDirectory(chartsDir);
                string chartPath = Path.Combine(chartsDir, $"{songId}_{diffKey}.json");

                if (method == "GET")
                {
                    if (File.Exists(chartPath))
                    {
                        WriteResponse(stream, 200, "OK", "application/json; charset=utf-8", File.ReadAllBytes(chartPath));
                    }
                    else
                    {
                        var reg = LoadSongsRegistryFromDisk(songsFile);
                        SongMetadata meta = reg.songs.Find(s => s.id == songId);
                        float bpm = meta != null ? meta.bpm : 136.0f;
                        float offset = meta != null ? meta.beatOffset : 0.0f;
                        float app = diffKey == "Stardust" ? 1.20f : (diffKey == "Comet" ? 1.05f : (diffKey == "Meteor" ? 0.90f : 0.76f));
                        var empty = new DifficultyChart
                        {
                            songId = songId,
                            difficulty = diffKey,
                            approachTime = app,
                            bpm = bpm,
                            beatOffset = offset,
                            notes = new List<RhythmNoteData>()
                        };
                        WriteJson(stream, JsonUtility.ToJson(empty, true));
                    }
                    return;
                }

                if (method == "POST")
                {
                    string rawJson = Encoding.UTF8.GetString(body);
                    File.WriteAllText(chartPath, rawJson.TrimEnd() + "\n", new UTF8Encoding(false));
                    WriteJson(stream, "{\"ok\":true}");
                    return;
                }
            }

            if (method == "GET" && cleanPath.StartsWith("/audio/", StringComparison.Ordinal))
            {
                string name = Path.GetFileName(cleanPath.Substring("/audio/".Length));
                string audioPath = Path.Combine(audioDir, name);
                ServeAudioFile(stream, audioPath, headers);
                return;
            }

            if (method == "GET" && cleanPath.StartsWith("/sfx/", StringComparison.Ordinal))
            {
                string name = Path.GetFileName(cleanPath.Substring("/sfx/".Length));
                string sfxPath = Path.Combine(sfxDir, name);
                ServeAudioFile(stream, sfxPath, headers);
                return;
            }

            WriteResponse(stream, 404, "Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Not Found"));
        }

        private static void ServeAudioFile(NetworkStream stream, string audioPath, Dictionary<string, string> headers)
        {
            if (!File.Exists(audioPath))
            {
                WriteResponse(stream, 404, "Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Audio not found"));
                return;
            }

            string ext = Path.GetExtension(audioPath).ToLowerInvariant();
            string mime = ext == ".mp3" ? "audio/mpeg" : (ext == ".wav" ? "audio/wav" : "audio/ogg");

            var fi = new FileInfo(audioPath);
            long fileSize = fi.Length;
            long start = 0;
            long end = Math.Max(0, fileSize - 1);
            int status = 200;
            string statusText = "OK";

            if (fileSize > 0 && headers.TryGetValue("Range", out string rangeHeader))
            {
                Match m = Regex.Match(rangeHeader, @"bytes=(\d*)-(\d*)");
                if (m.Success)
                {
                    if (!string.IsNullOrEmpty(m.Groups[1].Value)) long.TryParse(m.Groups[1].Value, out start);
                    if (!string.IsNullOrEmpty(m.Groups[2].Value) && long.TryParse(m.Groups[2].Value, out long parsedEnd))
                    {
                        end = Math.Min(parsedEnd, fileSize - 1);
                    }
                    if (start >= 0 && start <= end && end < fileSize)
                    {
                        status = 206;
                        statusText = "Partial Content";
                    }
                    else
                    {
                        start = 0;
                        end = fileSize - 1;
                    }
                }
            }

            long chunkLen = fileSize > 0 ? (end - start + 1) : 0;
            var sb = new StringBuilder();
            sb.Append($"HTTP/1.1 {status} {statusText}\r\n");
            sb.Append($"Content-Type: {mime}\r\n");
            sb.Append("Accept-Ranges: bytes\r\n");
            sb.Append($"Content-Length: {chunkLen}\r\n");
            if (status == 206)
            {
                sb.Append($"Content-Range: bytes {start}-{end}/{fileSize}\r\n");
            }
            sb.Append("Cache-Control: no-store\r\n");
            sb.Append("Connection: close\r\n\r\n");

            byte[] headerBytes = Encoding.ASCII.GetBytes(sb.ToString());
            stream.Write(headerBytes, 0, headerBytes.Length);

            if (chunkLen <= 0) return;

            using (var fs = new FileStream(audioPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                fs.Seek(start, SeekOrigin.Begin);
                byte[] buffer = new byte[65536];
                long remaining = chunkLen;
                while (remaining > 0)
                {
                    int toRead = (int)Math.Min(buffer.Length, remaining);
                    int read = fs.Read(buffer, 0, toRead);
                    if (read <= 0) break;
                    stream.Write(buffer, 0, read);
                    remaining -= read;
                }
            }
        }

        private static SongRegistryData LoadSongsRegistryFromDisk(string songsFile)
        {
            if (File.Exists(songsFile))
            {
                try
                {
                    var reg = JsonUtility.FromJson<SongRegistryData>(File.ReadAllText(songsFile, Encoding.UTF8));
                    if (reg != null && reg.songs != null && reg.songs.Count > 0)
                    {
                        return reg;
                    }
                }
                catch
                {
                    // Fallback below
                }
            }
            return new SongRegistryData
            {
                songs = new List<SongMetadata>
                {
                    new SongMetadata
                    {
                        id = "pikaMusic",
                        title = "pikaMusic",
                        audioFile = "pikaMusic.wav",
                        bpm = 136.0f,
                        beatOffset = 0.0f,
                        duration = 105.509f,
                        jacketColorA = "#5AB2FF",
                        jacketColorB = "#1CF200"
                    }
                }
            };
        }

        private static string BuildAudioFilesJsonArray(string audioDir)
        {
            if (!Directory.Exists(audioDir)) return "[]";
            var items = new List<string>();
            foreach (string file in Directory.GetFiles(audioDir))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext == ".ogg" || ext == ".mp3" || ext == ".wav")
                {
                    string name = Path.GetFileName(file).Replace("\\", "\\\\").Replace("\"", "\\\"");
                    items.Add("\"" + name + "\"");
                }
            }
            items.Sort(StringComparer.OrdinalIgnoreCase);
            return "[" + string.Join(", ", items) + "]";
        }

        private static string ParseQueryParam(string query, string key)
        {
            if (string.IsNullOrEmpty(query)) return string.Empty;
            string trimmed = query.TrimStart('?');
            foreach (string part in trimmed.Split('&'))
            {
                string[] kv = part.Split(new[] { '=' }, 2);
                if (kv.Length == 2 && string.Equals(kv[0], key, StringComparison.OrdinalIgnoreCase))
                {
                    return Uri.UnescapeDataString(kv[1]);
                }
            }
            return string.Empty;
        }

        private static void WriteJson(NetworkStream stream, string json)
        {
            WriteResponse(stream, 200, "OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json));
        }

        private static void WriteResponse(NetworkStream stream, int status, string statusText, string contentType, byte[] payload)
        {
            var sb = new StringBuilder();
            sb.Append($"HTTP/1.1 {status} {statusText}\r\n");
            sb.Append($"Content-Type: {contentType}\r\n");
            sb.Append($"Content-Length: {payload.Length}\r\n");
            sb.Append("Cache-Control: no-store\r\n");
            sb.Append("Connection: close\r\n\r\n");
            byte[] headerBytes = Encoding.ASCII.GetBytes(sb.ToString());
            stream.Write(headerBytes, 0, headerBytes.Length);
            if (payload.Length > 0)
            {
                stream.Write(payload, 0, payload.Length);
            }
        }
    }
}
#endif
