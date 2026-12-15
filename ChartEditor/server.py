#!/usr/bin/env python3
import http.server
import json
import mimetypes
import os
import re
import socketserver
import urllib.parse
from pathlib import Path

ROOT_DIR = Path(__file__).resolve().parent
PROJECT_DIR = ROOT_DIR.parent
CHARTS_DIR = PROJECT_DIR / "Assets" / "Resources" / "Charts"
AUDIO_DIR = PROJECT_DIR / "Assets" / "Resources" / "Audio"
SFX_DIR = PROJECT_DIR / "Assets" / "Resources" / "SFX"
SONGS_FILE = CHARTS_DIR / "songs.json"
PORT = 8765

DIFFICULTY_DEFAULTS = {
    "Stardust": 1.20,
    "Comet": 1.05,
    "Meteor": 0.90,
    "Nova": 0.76,
}

AUDIO_EXTS = {".ogg", ".mp3", ".wav"}


def load_songs_registry():
    if SONGS_FILE.exists():
        try:
            data = json.loads(SONGS_FILE.read_text(encoding="utf-8"))
            if isinstance(data, dict) and isinstance(data.get("songs"), list) and len(data["songs"]) > 0:
                return data
        except Exception:
            pass
    return {
        "songs": [
            {
                "id": "pikaMusic",
                "title": "pikaMusic",
                "audioFile": "pikaMusic.wav",
                "bpm": 136.0,
                "beatOffset": 0.0,
                "duration": 105.509,
                "jacketColorA": "#5AB2FF",
                "jacketColorB": "#1CF200",
            }
        ]
    }


def list_audio_files():
    if not AUDIO_DIR.exists():
        return []
    files = []
    for p in sorted(AUDIO_DIR.iterdir()):
        if p.is_file() and p.suffix.lower() in AUDIO_EXTS:
            files.append(p.name)
    return files


def find_song_meta(song_id):
    reg = load_songs_registry()
    for s in reg.get("songs", []):
        if s.get("id") == song_id:
            return s
    return None


class EditorHandler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(ROOT_DIR), **kwargs)

    def end_headers(self):
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def _send_json(self, obj, status=200):
        payload = (json.dumps(obj, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(payload)))
        self.end_headers()
        self.wfile.write(payload)

    def do_GET(self):
        parsed_url = urllib.parse.urlparse(self.path)
        clean_path = urllib.parse.unquote(parsed_url.path)

        if clean_path == "/api/ping":
            self._send_json({"ok": True, "server": "DoubleMouseChartEditor"})
            return

        if clean_path == "/api/songs":
            reg = load_songs_registry()
            reg["availableAudioFiles"] = list_audio_files()
            self._send_json(reg)
            return

        m_chart = re.fullmatch(r"/api/chart/([A-Za-z0-9_\-]+)/([A-Za-z0-9_\-]+)", clean_path)
        if m_chart:
            song_id, diff_key = m_chart.group(1), m_chart.group(2)
            chart_path = CHARTS_DIR / f"{song_id}_{diff_key}.json"
            if chart_path.exists():
                raw = chart_path.read_bytes()
                self.send_response(200)
                self.send_header("Content-Type", "application/json; charset=utf-8")
                self.send_header("Content-Length", str(len(raw)))
                self.end_headers()
                self.wfile.write(raw)
            else:
                meta = find_song_meta(song_id) or {}
                self._send_json({
                    "songId": song_id,
                    "difficulty": diff_key,
                    "approachTime": DIFFICULTY_DEFAULTS.get(diff_key, 1.0),
                    "bpm": meta.get("bpm", 136.0),
                    "beatOffset": meta.get("beatOffset", 0.0),
                    "notes": [],
                })
            return

        if clean_path.startswith("/audio/"):
            fname = os.path.basename(clean_path[len("/audio/"):])
            self._serve_audio(AUDIO_DIR / fname)
            return

        if clean_path.startswith("/sfx/"):
            fname = os.path.basename(clean_path[len("/sfx/"):])
            self._serve_audio(SFX_DIR / fname)
            return

        super().do_GET()

    def do_POST(self):
        parsed_url = urllib.parse.urlparse(self.path)
        clean_path = urllib.parse.unquote(parsed_url.path)
        length = int(self.headers.get("Content-Length", "0"))
        raw = self.rfile.read(length) if length > 0 else b""

        if clean_path == "/api/songs":
            try:
                body = json.loads(raw.decode("utf-8"))
                songs = body.get("songs")
                if not isinstance(songs, list) or len(songs) == 0:
                    raise ValueError("songs list must not be empty")
            except Exception as exc:
                self.send_error(400, f"Invalid songs payload: {exc}")
                return

            CHARTS_DIR.mkdir(parents=True, exist_ok=True)
            out_data = {"songs": songs}
            SONGS_FILE.write_text(json.dumps(out_data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
            out_data["availableAudioFiles"] = list_audio_files()
            self._send_json({"ok": True, **out_data})
            return

        if clean_path == "/api/upload-audio":
            qs = urllib.parse.parse_qs(parsed_url.query)
            raw_name = (qs.get("filename") or [""])[0]
            safe_name = re.sub(r"[^A-Za-z0-9._\-]", "_", os.path.basename(raw_name))
            ext = Path(safe_name).suffix.lower()
            if not safe_name or ext not in AUDIO_EXTS:
                self.send_error(400, "Unsupported audio filename (use .ogg, .mp3, or .wav)")
                return
            AUDIO_DIR.mkdir(parents=True, exist_ok=True)
            dest = AUDIO_DIR / safe_name
            dest.write_bytes(raw)
            self._send_json({"ok": True, "audioFile": safe_name, "availableAudioFiles": list_audio_files()})
            return

        m_chart = re.fullmatch(r"/api/chart/([A-Za-z0-9_\-]+)/([A-Za-z0-9_\-]+)", clean_path)
        if m_chart:
            song_id, diff_key = m_chart.group(1), m_chart.group(2)
            try:
                parsed = json.loads(raw.decode("utf-8"))
            except Exception as exc:
                self.send_error(400, f"Invalid JSON: {exc}")
                return

            CHARTS_DIR.mkdir(parents=True, exist_ok=True)
            chart_path = CHARTS_DIR / f"{song_id}_{diff_key}.json"
            chart_path.write_text(json.dumps(parsed, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
            self._send_json({"ok": True, "path": str(chart_path)})
            return

        self.send_error(404, "Not Found")

    def _serve_audio(self, audio_path: Path):
        if not audio_path.exists() or not audio_path.is_file():
            self.send_error(404, f"Audio file not found: {audio_path.name}")
            return

        ext = audio_path.suffix.lower()
        mime = {
            ".ogg": "audio/ogg",
            ".mp3": "audio/mpeg",
            ".wav": "audio/wav",
        }.get(ext) or (mimetypes.guess_type(audio_path.name)[0] or "application/octet-stream")

        file_size = audio_path.stat().st_size
        range_header = self.headers.get("Range")
        start = 0
        end = max(0, file_size - 1)
        status = 200

        if range_header and file_size > 0:
            m = re.match(r"bytes=(\d*)-(\d*)", range_header)
            if m:
                if m.group(1):
                    start = int(m.group(1))
                if m.group(2):
                    end = min(int(m.group(2)), file_size - 1)
                if 0 <= start <= end < file_size:
                    status = 206
                else:
                    start = 0
                    end = file_size - 1

        chunk_len = (end - start + 1) if file_size > 0 else 0
        self.send_response(status)
        self.send_header("Content-Type", mime)
        self.send_header("Accept-Ranges", "bytes")
        self.send_header("Content-Length", str(chunk_len))
        if status == 206:
            self.send_header("Content-Range", f"bytes {start}-{end}/{file_size}")
        self.end_headers()

        if chunk_len <= 0:
            return

        with audio_path.open("rb") as f:
            f.seek(start)
            remaining = chunk_len
            while remaining > 0:
                buf = f.read(min(65536, remaining))
                if not buf:
                    break
                try:
                    self.wfile.write(buf)
                except (BrokenPipeError, ConnectionResetError):
                    break
                remaining -= len(buf)

    def log_message(self, format, *args):
        pass


class ReusableTCPServer(socketserver.ThreadingMixIn, socketserver.TCPServer):
    allow_reuse_address = True
    daemon_threads = True


def main():
    os.chdir(str(ROOT_DIR))
    CHARTS_DIR.mkdir(parents=True, exist_ok=True)
    AUDIO_DIR.mkdir(parents=True, exist_ok=True)
    with ReusableTCPServer(("127.0.0.1", PORT), EditorHandler) as httpd:
        print(f"DoubleMouse Chart Editor running at http://127.0.0.1:{PORT}")
        print(f"Charts directory: {CHARTS_DIR}")
        print(f"Audio directory : {AUDIO_DIR}")
        httpd.serve_forever()


if __name__ == "__main__":
    main()
