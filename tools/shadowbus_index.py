"""CleanPvP .9 只允許兩個指定版本的對戰資料檔，索引順序固定。"""
import hashlib
import os
from pathlib import Path
import stat


ROOT = Path.home() / "AppData/LocalLow/Cygames/Shadowverse"
HOME = Path(os.environ["LOCALAPPDATA"]) / "ShadowbusCleanPvP" / "Host"
FILES = (
    ("cardmaster/card_master_1", 15585648,
     "109644c58a9ea638c637002d15215da922959281fa8e5509a35455b6cc175911"),
    ("a/master_skilldesctext.unity3d", 2546804,
     "4e528ceecb575b4f9d872907c3e0ec260032c13b23ed0b67718904f131f6a3ee"),
)
INDEX = "".join(f"{rel}\t{size}\t{digest}\n" for rel, size, digest in FILES).encode("ascii")
PIN = "c71c191b2b714d3e80479564d2b0d472542574467de6b08ebe58a58412b353e0"


def safe_file(root, rel):
    size = next((size for name, size, _ in FILES if name == rel), None)
    if size is None:
        raise ValueError("不允許分享指定清單以外的檔案。")
    root = Path(root).absolute()
    p = root / rel
    for item in (p, *p.parents):
        if item.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
            raise ValueError("檔案路徑不可使用連結。")
    if not p.is_file() or p.stat().st_size != size:
        raise ValueError("對戰資料大小與本版不符。")
    return p


def build_index(root):
    """每次從本機驗證兩個固定檔案，絕不讀取舊版大清單或掃描其他素材。"""
    if hashlib.sha256(INDEX).hexdigest() != PIN:
        raise ValueError("對戰清單不符，已停止分享。")
    for rel, _, digest in FILES:
        with safe_file(root, rel).open("rb") as stream:
            if hashlib.file_digest(stream, "sha256").hexdigest() != digest:
                raise ValueError(f"對戰資料版本不符，已停止分享。檔案 {rel}")
    return INDEX
