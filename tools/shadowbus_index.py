"""Shadowbus 本機私人素材分享。只傳送核對通過的資料。"""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import hashlib
import os
import re
import sqlite3
import stat

CARD = "109644c58a9ea638c637002d15215da922959281fa8e5509a35455b6cc175911"
DB = "560d3ed7b25478d29a2f45e5fb6a959bc83b8b407f57038b56c221d255e538f1"
ROOT = Path.home()/"AppData/LocalLow/Cygames/Shadowverse"
HOME = Path(os.environ["LOCALAPPDATA"])/"ShadowbusCleanPvP"/"Host"
CATALOG = HOME/"index.tsv"
MAX_SIZE = 128*1024*1024

def safe_file(root, rel):
    if not re.fullmatch(r"(?:manifest\.db|cardmaster/card_master_1|(?:manifest|[absfmv])/[a-zA-Z0-9_.-]+)", rel) or ".." in rel:
        raise ValueError("不接受的資料類型")
    p = root/rel
    for folder in (p, *p.parents):
        if folder.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
            raise ValueError("略過連結")
        if folder == root:
            break
    if not p.is_file() or not 0 < p.stat().st_size <= MAX_SIZE:
        raise ValueError("檔案大小無效")
    return p

def build_index(root):
    def line(rel):
        f = safe_file(root,rel)
        with f.open("rb") as stream:
            digest = hashlib.file_digest(stream, "sha256").hexdigest()
        return f"{rel}\t{f.stat().st_size}\t{digest}\n"
    meta = [line("cardmaster/card_master_1"),line("manifest.db")]
    if meta[0].split()[2] != CARD or meta[1].split()[2] != DB:
        raise ValueError("卡檔或資料庫與此版不符")
    with sqlite3.connect((root/"manifest.db").as_uri()+"?mode=ro&immutable=1",uri=True) as db:
        names = [r[0] for r in db.execute("SELECT k FROM t")]
    paths = [k if "/" in k else ("a/" if k.endswith(".unity3d") else "manifest/")+k for k in names]
    if len(paths)!=52789 or len(set(paths))!=52789:
        raise ValueError("素材清單不符")
    with ThreadPoolExecutor(max_workers=4) as pool:
        return ("".join(meta)+"".join(pool.map(line,sorted(paths)))).encode("ascii")

