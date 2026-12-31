"""Ghi lại mọi yêu cầu web mà bộ kiểm thử của bản cũ (Django) gửi: dữ liệu CSDL trước, yêu cầu, trang trả về, CSDL sau.
Công cụ KhoHstl.DoiChieu chạy lại từng yêu cầu trên bản mới rồi so kết quả.

Chạy trong thư mục mã nguồn bản cũ:
    GHI_VAO=/thu/muc/ra python /duong/dan/ghi_lai.py [tests.test_kho ...]
Với GHI_THEM=3: không ghi các yêu cầu của bộ kiểm thử mà ghi thêm lượt MỞ những trang nó không mở: trang biểu mẫu trước khi gửi, trang được
chuyển tới, các liên kết trên trang; mỗi loại trang tối đa 3 lượt, dữ liệu là trạng thái đang có của phép thử, mở xong hoàn tác.
Chỉ dùng dữ liệu giả của bộ kiểm thử; không chạy trên CSDL thật.
"""
import base64
import hashlib
import json
import os
import re
import sys
import threading

sys.path.insert(0, os.getcwd())
os.environ.setdefault("DJANGO_SETTINGS_MODULE", "config.settings")
RA = os.environ["GHI_VAO"]
os.makedirs(RA + "/kho", exist_ok=True)

import django  # noqa: E402

django.setup()
from django.conf import settings  # noqa: E402
from django.db import connection  # noqa: E402
from django.test import client as tc  # noqa: E402
from django.utils import timezone  # noqa: E402

BO = ("django_", "auth_", "tai_khoan_nguoidung_groups", "tai_khoan_nguoidung_user_permissions")
_dem = {}
_dang = threading.local()


def cat(nd: bytes) -> str:
    ma = hashlib.sha256(nd).hexdigest()[:24]
    p = f"{RA}/kho/{ma}"
    if not os.path.exists(p):
        with open(p, "wb") as f:
            f.write(nd)
    return ma


_bang = None


def chup():
    global _bang
    with connection.cursor() as c:
        if _bang is None:
            c.execute("SELECT table_name FROM information_schema.tables WHERE table_schema='public' ORDER BY 1")
            _bang = [r[0] for r in c.fetchall() if not r[0].startswith(BO)]
        c.execute("SELECT current_schema()")
        if c.fetchone()[0] != "public":
            return None
        c.execute(" UNION ALL ".join(f"SELECT '{t}', (SELECT json_agg(x)::text FROM (SELECT * FROM {t} ORDER BY 1) x)" for t in _bang))
        ra = {t: cat(v.encode()) for t, v in c.fetchall() if v}
        c.execute("SELECT sequencename, last_value FROM pg_sequences WHERE schemaname='public'")
        so = {s[:-7]: v for s, v in c.fetchall() if v and s.endswith("_id_seq")}
    return {"bang": ra, "so": so}


def chup_tep():
    ra = {}
    goc = str(settings.MEDIA_ROOT)
    if os.path.isdir(goc):
        for d, _, fs in os.walk(goc):
            for f in fs:
                p = os.path.join(d, f)
                if os.path.getsize(p) < 3_000_000:
                    ra[os.path.relpath(p, goc)] = cat(open(p, "rb").read())
    return ra


def ten_phep_thu():
    f = sys._getframe()
    while f:
        s = f.f_locals.get("self")
        if s is not None and hasattr(s, "_testMethodName"):
            return f"{type(s).__module__.split('.')[-1]}.{type(s).__name__}.{s._testMethodName}"
        f = f.f_back
    return "khac"


goc_request = tc.Client.request


def request_ghi(self, **r):
    env = {**self._base_environ(), **r}
    nd = b""
    if "wsgi.input" in r:
        nd = r["wsgi.input"].read()
        r["wsgi.input"] = tc.FakePayload(nd)
    ten = ten_phep_thu()
    with connection.cursor() as c:
        khoi = connection.needs_rollback
    if khoi:
        return goc_request(self, **r)
    ss = dict(self.session.items())
    ck = {k: v.value for k, v in self.cookies.items()}
    truoc = chup()
    tep = chup_tep()
    luc = timezone.now()
    n = _dem[ten] = _dem.get(ten, 0) + 1
    try:
        tl = goc_request(self, **r)
    except Exception as e:
        print("LOI KHI GHI", ten, n, repr(e)[:200])
        raise
    than = b"".join(tl.streaming_content) if getattr(tl, "streaming", False) else tl.content
    if getattr(tl, "streaming", False):
        tl.streaming_content = [than]
    yc = getattr(tl, "wsgi_request", None)
    tb = [[m.tags, str(m)] for m in getattr(getattr(yc, "_messages", None), "_queued_messages", [])]
    d = {
        "phep_thu": ten, "stt": n, "luc": luc.isoformat(), "pt": env["REQUEST_METHOD"], "duong_dan": env["PATH_INFO"],
        "tham_so": env.get("QUERY_STRING", ""), "kieu": env.get("CONTENT_TYPE", ""), "than": cat(nd) if nd else None,
        "ip": env.get("REMOTE_ADDR"), "dau": {k: v for k, v in env.items() if k.startswith("HTTP_") and k != "HTTP_COOKIE" and isinstance(v, str)},
        "phien": {k: v for k, v in ss.items()}, "cookie": {k: v for k, v in ck.items() if k == "messages"},
        "truoc": truoc, "tep": tep, "ma": tl.status_code, "loai": tl.get("Content-Type", ""), "den": tl.get("Location", ""),
        "kem": tl.get("Content-Disposition", ""), "tra": cat(than), "thong_bao": tb,
        "phien_sau": dict(self.session.items()), "sau": chup(), "tep_sau": chup_tep(),
        "cai_dat": {k: getattr(settings, k, None) for k in ("SO_LAN_SAI_TOI_DA", "PHUT_KHOA_TAI_KHOAN", "PHIEU_KHONG_DANG_NHAP_MOI_GIO", "LAP_HO_SO_KHONG_DANG_NHAP_MOI_GIO", "TRA_CUU_CONG_KHAI_TOI_DA", "MANG_NOI_BO", "TEP_TAI_LEN_TOI_DA_MB", "HO_SO_HET_HAN_CONG_THEM_NAM")},
        "chong_gia_mao": bool(self.handler.enforce_csrf_checks),
    }
    with open(f"{RA}/{ten}.{n:03d}.json", "w") as f:
        json.dump(d, f, ensure_ascii=False, default=str)
    return tl


THEM = int(os.environ.get("GHI_THEM", "0"))
_da_mo = {}


def mo_them(self, duong):
    """Mở thêm một trang bằng phiên đang có; dữ liệu, cookie trở lại như trước."""
    from copy import deepcopy

    from django.db import transaction

    duong = re.sub("#.*", "", duong).replace("http://testserver", "")
    goc, _, ts = duong.partition("?")
    if not goc.startswith("/") or goc.startswith(("/static", "/media", "/thuc-hanh")):
        return
    loai = re.sub(r"\d+", "N", goc) + "?" + ",".join(sorted(re.findall(r"(?:^|&)(\w+)=[^&]", ts)))
    if _da_mo.get(loai, 0) >= THEM or connection.needs_rollback:
        return
    _da_mo[loai] = _da_mo.get(loai, 0) + 1
    ck = deepcopy(self.cookies)
    nem, self.raise_request_exception = self.raise_request_exception, False
    try:
        with transaction.atomic():
            request_ghi(self, REQUEST_METHOD="GET", PATH_INFO=goc, QUERY_STRING=ts, **{"wsgi.input": tc.FakePayload(b"")})
            transaction.set_rollback(True)
    except Exception as e:
        print("KHONG MO DUOC", duong, repr(e)[:150])
    finally:
        self.cookies, self.raise_request_exception = ck, nem


def request(self, **r):
    if not THEM:
        return request_ghi(self, **r)
    env = {**self._base_environ(), **r}
    with connection.cursor() as c:
        if connection.needs_rollback:
            return goc_request(self, **r)
        c.execute("SELECT current_schema()")
        if c.fetchone()[0] != "public":
            return goc_request(self, **r)
    if env["REQUEST_METHOD"] == "POST":
        mo_them(self, env["PATH_INFO"])
    tl = goc_request(self, **r)
    if tl.status_code == 302:
        mo_them(self, tl["Location"])
    elif tl.status_code == 200 and tl.get("Content-Type", "").startswith("text/html") and not getattr(tl, "streaming", False):
        import html

        for lk in dict.fromkeys(re.findall(r'(?:href|src)="([^"]+)"', tl.content.decode())):
            lk = html.unescape(lk)
            mo_them(self, env["PATH_INFO"] + lk if lk.startswith("?") else lk)
    return tl


tc.Client.request = request

if __name__ == "__main__":
    from django.core.management import call_command

    call_command("test", *(sys.argv[1:] or ["tests"]), verbosity=1, keepdb=True)
