import http.server
import json
import os
import socketserver
import subprocess
import sys

ASSETS_DIR = os.path.expandvars(r"%USERPROFILE%\AppData\LocalLow\Cygames\Shadowverse")
PORT = 29605
ALLOWED_ROOTS = ("a", "v", "s", "b", "m", "f", "manifest", "cardmaster")
ALLOWED_FILES = ("manifest.db",)


def get_radmin_ip():
    out = subprocess.check_output(
        [
            "powershell",
            "-NoProfile",
            "-Command",
            "(Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -like '26.*' } | Select-Object -First 1).IPAddress",
        ],
        text=True,
    ).strip()
    return out


def build_manifest(root_dir):
    entries = []
    for fname in ALLOWED_FILES:
        fpath = os.path.join(root_dir, fname)
        if os.path.isfile(fpath):
            entries.append({"path": fname, "size": os.path.getsize(fpath)})
    for sub in ALLOWED_ROOTS:
        subdir = os.path.join(root_dir, sub)
        if not os.path.isdir(subdir):
            continue
        for dp, _, fnames in os.walk(subdir):
            for fn in fnames:
                full = os.path.join(dp, fn)
                rel = os.path.relpath(full, root_dir).replace("\\", "/")
                entries.append({"path": rel, "size": os.path.getsize(full)})
    return entries


def main():
    ip = sys.argv[1] if len(sys.argv) > 1 else get_radmin_ip()
    if not ip:
        print("[ERROR] Radmin VPN IP (26.x.x.x) not detected!")
        return 1

    print(f"[INIT] Scanning assets in {ASSETS_DIR} ...")
    manifest_bytes = json.dumps(build_manifest(ASSETS_DIR)).encode("utf-8")
    print(f"[OK] Indexed {manifest_bytes.count(b'\"path\"')} asset files.")

    class Handler(http.server.SimpleHTTPRequestHandler):
        def __init__(self, *args, **kwargs):
            super().__init__(*args, directory=ASSETS_DIR, **kwargs)

        def do_GET(self):
            if self.path == "/manifest.json":
                self.send_response(200)
                self.send_header("Content-Type", "application/json")
                self.send_header("Content-Length", str(len(manifest_bytes)))
                self.end_headers()
                self.wfile.write(manifest_bytes)
                return
            super().do_GET()

        def log_message(self, fmt, *args):
            pass

    class ThreadedTCPServer(socketserver.ThreadingMixIn, socketserver.TCPServer):
        allow_reuse_address = True

    with ThreadedTCPServer((ip, PORT), Handler) as httpd:
        print(f"\n[READY] Private Asset Sync Endpoint (Radmin LAN ONLY):")
        print(f"        http://{ip}:{PORT}")
        print("\nPM this URL to your friend to paste into Sync_Assets.cmd.")
        print("Press Ctrl+C to stop.")
        try:
            httpd.serve_forever()
        except KeyboardInterrupt:
            pass
    return 0


if __name__ == "__main__":
    sys.exit(main())