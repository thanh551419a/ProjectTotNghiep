import http.server
import json
import os
import socketserver
import urllib.parse

PORT = 8765
WEB_DIR = os.path.dirname(os.path.abspath(__file__))
SPRITES_DIR = os.path.abspath(os.path.join(WEB_DIR, "..", "StickmanAssets_Preview"))

SPRITE_META = [
    {"id": "Idle",        "label": "IDLE (Thủ thế)",            "file": "Idle.png",        "frames": 5, "defaultFps": 10, "loop": True},
    {"id": "Move",        "label": "MOVE (Chạy di chuyển)",     "file": "Move.png",        "frames": 6, "defaultFps": 12, "loop": True},
    {"id": "Jump",        "label": "JUMP (Bật nhảy lấy đà)",    "file": "Jump.png",        "frames": 5, "defaultFps": 10, "loop": True},
    {"id": "Bump",        "label": "BUMP / RECEIVE (Đỡ bước 1)","file": "Bump.png",        "frames": 5, "defaultFps": 12, "loop": True},
    {"id": "Serve",       "label": "SERVE (Phát bóng)",         "file": "Serve.png",       "frames": 5, "defaultFps": 12, "loop": True},
    {"id": "Attack",      "label": "ATTACK (Spike thường)",     "file": "Attack.png",      "frames": 5, "defaultFps": 12, "loop": True},
    {"id": "SpikeLight",  "label": "SPIKE LIGHT (Đập nhẹ)",     "file": "SpikeLight.png",  "frames": 5, "defaultFps": 11, "loop": True},
    {"id": "SpikeMedium", "label": "SPIKE MEDIUM (Đập vừa)",    "file": "SpikeMedium.png", "frames": 5, "defaultFps": 12, "loop": True},
    {"id": "SpikeStrong", "label": "SPIKE STRONG (Đập mạnh)",   "file": "SpikeStrong.png", "frames": 5, "defaultFps": 14, "loop": True},
]


class ReusableTCPServer(socketserver.ThreadingMixIn, socketserver.TCPServer):
    allow_reuse_address = True
    daemon_threads = True


class AnimStudioHandler(http.server.BaseHTTPRequestHandler):
    def log_message(self, fmt, *args):
        pass

    def _send_no_cache_headers(self, content_type, length=None):
        self.send_header("Content-Type", content_type)
        self.send_header("Cache-Control", "no-store, no-cache, must-revalidate, max-age=0")
        self.send_header("Pragma", "no-cache")
        self.send_header("Access-Control-Allow-Origin", "*")
        if length is not None:
            self.send_header("Content-Length", str(length))
        self.end_headers()

    def do_GET(self):
        parsed = urllib.parse.urlparse(self.path)
        path = parsed.path

        if path == "/api/manifest":
            items = []
            for entry in SPRITE_META:
                fpath = os.path.join(SPRITES_DIR, entry["file"])
                mtime = os.path.getmtime(fpath) if os.path.exists(fpath) else 0
                size = os.path.getsize(fpath) if os.path.exists(fpath) else 0
                items.append({
                    **entry,
                    "mtime": round(mtime, 3),
                    "size": size,
                    "url": f"/sprites/{entry['file']}?v={mtime:.3f}"
                })
            payload = json.dumps({"spritesDir": SPRITES_DIR, "animations": items}, ensure_ascii=False).encode("utf-8")
            self.send_response(200)
            self._send_no_cache_headers("application/json; charset=utf-8", len(payload))
            self.wfile.write(payload)
            return

        if path.startswith("/sprites/"):
            fname = os.path.basename(urllib.parse.unquote(path[len("/sprites/"):]))
            fpath = os.path.join(SPRITES_DIR, fname)
            if os.path.isfile(fpath) and fname.lower().endswith(".png"):
                with open(fpath, "rb") as f:
                    data = f.read()
                self.send_response(200)
                self._send_no_cache_headers("image/png", len(data))
                self.wfile.write(data)
                return
            self.send_error(404, "Sprite not found")
            return

        if path in ("/", "/index.html"):
            index_path = os.path.join(WEB_DIR, "index.html")
            with open(index_path, "rb") as f:
                data = f.read()
            self.send_response(200)
            self._send_no_cache_headers("text/html; charset=utf-8", len(data))
            self.wfile.write(data)
            return

        self.send_error(404, "Not found")


if __name__ == "__main__":
    print(f"Stickman Real-Time Animation Studio running at http://localhost:{PORT}", flush=True)
    print(f"Serving sprites from: {SPRITES_DIR}", flush=True)
    with ReusableTCPServer(("127.0.0.1", PORT), AnimStudioHandler) as httpd:
        httpd.serve_forever()

