"""Shadowbus 私人素材分享服務。只傳送已驗證且獲准分享的本機檔案。"""
import datetime as dt
import hashlib
import hmac
import ipaddress
import json
import os
from pathlib import Path
import re
import secrets
import socket
import socketserver
import ssl
import stat
import struct
import subprocess
import tempfile
import threading
import time

from cryptography import x509
from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import rsa
from cryptography.x509.oid import ExtendedKeyUsageOID, NameOID
import win32crypt

from shadowbus_index import ROOT, CATALOG, build_index, safe_file


PIN = "3b1b383d1edada3f1470d1f634bfdf7ad59fb1085c30574f6824541f0882b25b"
PORT = 29605
VPN = ipaddress.IPv4Network("26.0.0.0/8")
LOCAL = ipaddress.IPv4Address("127.0.0.1")
TTL = 15 * 60
MAX_CLIENTS = 3


def _write(path, data):
    """原子儲存狀態，避免中斷後留下不完整的金鑰或名單。"""
    with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as f:
        tmp = Path(f.name)
        try:
            f.write(data)
            f.flush()
            os.fsync(f.fileno())
        finally:
            f.close()
    try:
        os.replace(tmp, path)
    finally:
        tmp.unlink(missing_ok=True)


def _protect(data):
    # 使用目前 Windows 帳號保護，不開啟互動提示。
    return win32crypt.CryptProtectData(data, "Shadowbus", None, None, None, 1)


def _unprotect(data):
    return win32crypt.CryptUnprotectData(data, None, None, None, 1)[1]


def _identity(state, address):
    path = state / "host.dpapi"
    if not path.exists():
        key = rsa.generate_private_key(public_exponent=65537, key_size=2048)
        name = x509.Name([x509.NameAttribute(NameOID.COMMON_NAME, "shadowbus.local")])
        now = dt.datetime.now(dt.timezone.utc)
        cert = (x509.CertificateBuilder()
                .subject_name(name).issuer_name(name).public_key(key.public_key())
                .serial_number(x509.random_serial_number())
                .not_valid_before(now - dt.timedelta(days=1))
                .not_valid_after(now + dt.timedelta(days=3650))
                .add_extension(x509.BasicConstraints(ca=False, path_length=None), True)
                .add_extension(x509.ExtendedKeyUsage([ExtendedKeyUsageOID.SERVER_AUTH]), False)
                .add_extension(x509.SubjectAlternativeName(
                    [x509.DNSName("shadowbus.local"), x509.IPAddress(address)]), False)
                .sign(key, hashes.SHA256()))
        password = secrets.token_hex(32).encode("ascii")
        pem = cert.public_bytes(serialization.Encoding.PEM) + key.private_bytes(
            serialization.Encoding.PEM, serialization.PrivateFormat.PKCS8,
            serialization.BestAvailableEncryption(password))
        _write(path, _protect(password + b"\n" + pem))
    password, pem = _unprotect(path.read_bytes()).split(b"\n", 1)
    cert = x509.load_pem_x509_certificate(pem)
    context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    context.minimum_version = ssl.TLSVersion.TLSv1_2
    # SSLContext 需要實體路徑，暫存檔中的私鑰仍以密碼加密。
    with tempfile.NamedTemporaryFile(dir=state, delete=False) as tmp:
        tmp.write(pem)
    try:
        context.load_cert_chain(tmp.name, password=password)
    finally:
        Path(tmp.name).unlink(missing_ok=True)
    return context, cert.fingerprint(hashes.SHA256()).hex()


def _verify(index_bytes):
    if hashlib.sha256(index_bytes).hexdigest() != PIN:
        raise ValueError("素材清單版本不符，已停止分享。")


def _frame(conn, data):
    conn.sendall(struct.pack(">I", len(data)))
    if data:
        conn.sendall(data)


class _Handler(socketserver.BaseRequestHandler):
    def handle(self):
        srv = self.server
        self.request.settimeout(12)
        try:
            with srv.tls.wrap_socket(self.request, server_side=True,
                                     do_handshake_on_connect=False) as conn:
                with srv.guard:
                    srv.active.add(conn)
                try:
                    conn.do_handshake()
                    with conn.makefile("rb") as reader:
                        if not srv.authorize(reader.readline(160)):
                            conn.sendall(b"NO\n")
                            return
                        conn.sendall(b"OK\n")
                        conn.settimeout(1200)
                        self.transfer(conn, reader)
                finally:
                    with srv.guard:
                        srv.active.discard(conn)
        except (OSError, ValueError):
            # 對端離線、TLS 未完成或輸入不合法時，僅中止這條連線。
            return

    def transfer(self, conn, reader):
        srv = self.server
        while True:
            line = reader.readline(512)
            if not line:
                return
            if line == b"INDEX\n":
                _frame(conn, srv.index)
                continue
            if not re.fullmatch(rb"GET(?: [0-9]{1,5}){1,64}\n", line):
                _frame(conn, b"")
                return
            ids = [int(n) for n in line.split()[1:]]
            if any(i >= len(srv.rows) for i in ids):
                _frame(conn, b"")
                return
            for n in ids:
                rel, length, expected = srv.rows[n]
                try:
                    f = safe_file(srv.root, rel)
                    with f.open("rb") as stream:
                        data = stream.read(length + 1)
                    if len(data) != length or hashlib.sha256(data).hexdigest() != expected:
                        raise ValueError("內容不符")
                except (OSError, ValueError):
                    _frame(conn, b"")
                    return
                _frame(conn, data)
                del data


class _Server(socketserver.ThreadingTCPServer):
    daemon_threads = True
    request_queue_size = 8

    def __init__(self, address, port, root, state, index_bytes):
        self.address = address
        self.root = root
        self.index = index_bytes
        self.rows = []
        for line in index_bytes.decode("ascii").splitlines():
            rel, size, digest = line.split("\t")
            self.rows.append((rel, int(size), digest))
        self.tls, self.pin = _identity(state, address)
        self.authfile = state / "friends.dpapi"
        self.friends = set()
        if self.authfile.exists():
            self.friends = set(json.loads(_unprotect(self.authfile.read_bytes())))
        self.guard = threading.Lock()
        self.pending = None
        self.active = set()
        self.slots = threading.BoundedSemaphore(MAX_CLIENTS)
        super().__init__((str(address), port), _Handler)

    def server_bind(self):
        if hasattr(socket, "SO_EXCLUSIVEADDRUSE"):
            self.socket.setsockopt(socket.SOL_SOCKET, socket.SO_EXCLUSIVEADDRUSE, 1)
        super().server_bind()

    def verify_request(self, request, client_address):
        peer = ipaddress.IPv4Address(client_address[0])
        return peer == LOCAL if self.address == LOCAL else peer in VPN

    def process_request(self, request, client_address):
        if not self.slots.acquire(blocking=False):
            self.shutdown_request(request)
            return
        try:
            super().process_request(request, client_address)
        except BaseException:
            self.slots.release()
            raise

    def process_request_thread(self, request, client_address):
        try:
            super().process_request_thread(request, client_address)
        finally:
            self.slots.release()

    def handle_error(self, request, client_address):
        print("一條分享連線已中止。", flush=True)

    def invite(self):
        with self.guard:
            code = secrets.token_hex(16)
            self.pending = (code.encode("ascii"), time.monotonic() + TTL)
            return f"SV7:{self.address}:{self.pin}:{code}"

    def _save(self, friends):
        _write(self.authfile, _protect(json.dumps(sorted(friends)).encode("ascii")))
        self.friends = friends

    def authorize(self, line):
        pair = re.fullmatch(rb"PAIR ([0-9a-f]{32}) ([0-9a-f]{64})\n", line)
        auth = re.fullmatch(rb"AUTH ([0-9a-f]{64})\n", line)
        with self.guard:
            if auth:
                return hashlib.sha256(auth[1]).hexdigest() in self.friends
            if not pair or not self.pending:
                return False
            expected, expiry = self.pending
            if time.monotonic() >= expiry or not hmac.compare_digest(expected, pair[1]):
                return False
            self._save(self.friends | {hashlib.sha256(pair[2]).hexdigest()})
            self.pending = None
            print("一位朋友已配對。", flush=True)
            return True

    def _disconnect(self):
        self.pending = None
        for conn in list(self.active):
            try:
                conn.shutdown(socket.SHUT_RDWR)
            except OSError:
                pass

    def revoke(self):
        with self.guard:
            self._disconnect()
            self._save(set())

    def server_close(self):
        with self.guard:
            self._disconnect()
        super().server_close()


def build_server(ip, port, root, state, index_bytes):
    """建立服務但不啟動事件迴圈。回環位址只供隔離測試。"""
    _verify(index_bytes)
    address = ipaddress.IPv4Address(ip)
    if address != LOCAL and address not in VPN:
        raise ValueError("禁止非 Radmin 網路位址。")
    state = Path(state)
    state.mkdir(parents=True, exist_ok=True)
    if state.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
        raise ValueError("私人設定目錄不能使用連結。")
    return _Server(address, port, Path(root), state, index_bytes)


def _radmin():
    command = (
        "$ErrorActionPreference='Stop';"
        "Get-NetAdapter | Where-Object { $_.Status -eq 'Up' -and "
        "$_.InterfaceDescription -like '*Radmin VPN*' } | ForEach-Object {"
        "Get-NetIPAddress -AddressFamily IPv4 -InterfaceIndex $_.ifIndex | "
        "Where-Object { $_.AddressState -eq 'Preferred' -and $_.IPAddress -like '26.*' } | "
        "Select-Object -ExpandProperty IPAddress }")
    powershell = Path(os.environ["SystemRoot"]) / "System32/WindowsPowerShell/v1.0/powershell.exe"
    found = subprocess.check_output([str(powershell), "-NoProfile", "-Command", command],
                                    timeout=20).decode("ascii").split()
    if len(found) != 1 or ipaddress.IPv4Address(found[0]) not in VPN:
        raise ValueError("請確認 Radmin VPN 已連線，且只有一個有效的 Radmin IPv4 位址。")
    return found[0]



def _firewall(address, enable):
    # 僅在使用者手動開啟服務時建立這一條輸入規則，正常結束時移除。
    cmd = """
$ErrorActionPreference='Stop'
$name='Shadowbus.PrivateSync.29605'
$group='Shadowbus.PrivateSync'
$rule=Get-NetFirewallRule -Name $name -ErrorAction SilentlyContinue
if ($rule) {
    if ($rule.Group -ne $group) { throw 'rule name conflict' }
    Remove-NetFirewallRule -Name $name -ErrorAction Stop
}
if ($env:SV_SHARE_ON -eq '1') {
    $nic=Get-NetIPAddress -AddressFamily IPv4 -IPAddress $env:SV_SHARE_ADDR -ErrorAction Stop
    $adapter=Get-NetAdapter -InterfaceIndex $nic.InterfaceIndex
    if ($adapter.InterfaceDescription -notlike '*Radmin VPN*') { throw 'Radmin adapter required' }
    New-NetFirewallRule -Name $name -DisplayName 'Shadowbus Private Sync (Radmin)' -Group $group -Direction Inbound -Protocol TCP -LocalPort 29605 -LocalAddress $env:SV_SHARE_ADDR -RemoteAddress '26.0.0.0/8' -InterfaceAlias $adapter.Name -Program $env:SV_SHARE_EXE -Action Allow -Profile Any -Enabled True -ErrorAction Stop | Out-Null
}
"""
    import sys
    env=dict(os.environ, SV_SHARE_ON="1" if enable else "0",
             SV_SHARE_EXE=sys.executable, SV_SHARE_ADDR=address)
    exe=Path(os.environ["SystemRoot"])/"System32/WindowsPowerShell/v1.0/powershell.exe"
    subprocess.run([str(exe),"-NoProfile","-Command",cmd],env=env,check=True,timeout=35)



def main():
    address = _radmin()
    state = CATALOG.parent
    state.mkdir(parents=True, exist_ok=True)
    if state.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
        raise ValueError("私人設定目錄不能使用連結。")
    if not CATALOG.exists():
        print("首次檢查本機素材，請稍候。", flush=True)
        index = build_index(ROOT)
        _verify(index)
        _write(CATALOG, index)
    import sys
    index = CATALOG.read_bytes()
    _verify(index)
    if sys.argv[1:] == ["--check"]:
        print("Radmin 介面與 52,791 筆檔案索引已確認，未開啟網路服務。")
        return
    if sys.argv[1:]:
        raise ValueError("不接受自訂網路位址。")
    with build_server(address, PORT, ROOT, state, index) as srv:
        _firewall(address, True)
        try:
            serve(srv)
        finally:
            _firewall(address, False)


def serve(srv):
    worker = threading.Thread(target=srv.serve_forever, daemon=True)
    worker.start()
    print("只分享有權提供給朋友的資料。請勿公開配對碼或分享本機授權檔。")
    print("每組配對碼限用一次，15 分鐘有效。產生新碼會取消尚未使用的舊碼。")
    print(srv.invite())
    try:
        while True:
            command = input("Enter 產生新碼，R 撤銷所有配對，Q 停止分享 > ").strip().upper()
            if command == "Q":
                break
            if command == "R":
                srv.revoke()
                print("已中止連線並撤銷所有配對。")
            elif not command:
                print(srv.invite())
    except (KeyboardInterrupt, EOFError):
        pass
    finally:
        srv.shutdown()
        worker.join()
    print("已停止分享。")


if __name__ == "__main__":
    try:
        main()
    except Exception as error:
        print("分享服務無法繼續。請確認 Radmin 連線、29605 連接埠、本機素材與設定。")
        print(str(error) if isinstance(error, ValueError) else type(error).__name__)
        raise SystemExit(1)
