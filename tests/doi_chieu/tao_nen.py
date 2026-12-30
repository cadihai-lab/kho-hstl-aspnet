"""Tạo kết quả mẫu từ bản Django để kiểm thử bản .NET (chỉ dùng khi phát triển, không nằm trong bộ cài).
Chạy: python tao_nen.py <thư mục bản Django> > nen.json
"""
import datetime as D
import json
import os
import sys

sys.path.insert(0, sys.argv[1])
os.chdir(sys.argv[1])
os.environ["DJANGO_SETTINGS_MODULE"] = "config.settings"
import django  # noqa: E402

django.setup()
from django.contrib.auth.hashers import make_password  # noqa: E402
from django.template import engines  # noqa: E402
from django.utils.safestring import SafeString  # noqa: E402

from apps.danh_muc.dich_vu import _khong_dau  # noqa: E402
from apps.ho_so import tim_kiem  # noqa: E402
from apps.ho_so.models import khoang_ngay_tim  # noqa: E402
from apps.nhat_ky.dich_vu import _chuan_hoa, tinh_hash  # noqa: E402

UTC = D.timezone.utc


def ma(v):
    if isinstance(v, SafeString):
        return {"$html": str(v)}
    if isinstance(v, D.datetime):
        return {"$gio": v.isoformat()}
    if isinstance(v, D.date):
        return {"$ngay": v.isoformat()}
    if isinstance(v, D.time):
        return {"$luc": v.isoformat()}
    if isinstance(v, tuple):
        return {"$bo": [ma(x) for x in v]}
    if isinstance(v, list):
        return [ma(x) for x in v]
    if isinstance(v, dict):
        return {k: ma(x) for k, x in v.items()}
    return v


T = D.datetime(2026, 12, 30, 20, 5, 9, 123456, UTC)
MAU = [
    ("{{ a }}|{{ b }}|{{ c }}|{{ khong_co }}|{{ d }}", dict(a="<b>'\"&", b=None, c=True, d=6500)),
    ("{{ a|default:'–' }}|{{ b|default:\"<i>\" }}|{{ khong_co|default:0 }}|{{ c|default:a }}", dict(a="", b=None, c=0)),
    ("{% if a and not b or c %}1{% elif a == 'x' %}2{% else %}3{% endif %}", dict(a="x", b=1, c=[])),
    ("{% if 'q.a' in quyen %}1{% endif %}{% if 'q.b' not in quyen %}2{% endif %}{% if x not in khong_co %}3{% endif %}", dict(quyen=["q.a"], x=1)),
    ("{% if n > 1 %}a{% endif %}{% if n >= 2 and n <= 2 %}b{% endif %}{% if khong_co > 1 %}c{% endif %}{% if s == n %}d{% endif %}{% if x is None %}e{% endif %}{% if n is not None %}f{% endif %}", dict(n=2, s="2")),
    ("{% for x in ds %}{{ forloop.counter }}{{ forloop.counter0 }}{% if forloop.first %}[{% endif %}{{ x.ten }}{% if not forloop.last %},{% endif %}{% empty %}trống{% endfor %}", dict(ds=[{"ten": "A"}, {"ten": "B&"}])),
    ("{% for x in ds %}{{ x }}{% empty %}trống{% endfor %}", dict(ds=[])),
    ("{% for a, b in ds %}{{ a }}={{ b }};{% endfor %}{{ ds.0.1 }}", dict(ds=[("x", 1), ("y", None)])),
    ("{% for k, v in d.items %}{{ k }}{{ v }}{% endfor %}{{ d.a }}", dict(d={"a": 1, "b": 2})),
    ("{{ t|date:'d/m/Y H:i:s' }}|{{ n|date:'d/m/Y' }}|{{ g|time:'H:i' }}|{{ khong|date:'d/m/Y' }}|{{ t|date:'l, d/m/Y' }}|{{ n|date:'Y-m-d' }}", dict(t=T, n=D.date(2026, 1, 2), g=D.time(7, 5), khong=None)),
    ("{{ t }}|{{ n }}|{{ g }}", dict(t=T, n=D.date(2026, 1, 2), g=D.time(7, 5))),
    ("{{ ds|length }}|{{ s|length }}|{{ khong_co|length }}|{{ ds|slice:':2'|join:', ' }}|{{ s|slice:':1'|upper }}|{{ s|slice:'-2:' }}", dict(ds=["a", "<b>", "c"], s="đường")),
    ("{{ s|truncatechars:10 }}|{{ s|truncatechars:100 }}|{{ s|truncatechars:15 }}", dict(s="Bộ hồ sơ mở <tài> khoản")),
    ("{{ s|linebreaksbr }}|{{ h|linebreaksbr }}|{{ h }}|{{ h|lower }}|{{ h|upper }}", dict(s="a<\nb\r\nc", h=SafeString("<b>X</b>\n"))),
    ("{{ n|add:'-100' }}|{{ n|stringformat:'s' }}|{{ s|urlencode }}|{{ s|lower }}|{{ s|make_list|join:'·' }}", dict(n=250, s="Đỗ/A b?&")),
    ("{{ s|escapejs }}", dict(s="a'b\"</script>\n\\-;=&")),
    ("{{ v|json_script:'x' }}", dict(v={"a": "</script>Đ\"", "b": [1, None, True, 1.5]})),
    ("{% with a=b c='z' %}{{ a }}{{ c }}{% endwith %}{{ a }}", dict(a=1, b=2)),
    ("{% regroup ds by nhom as t %}{% for g in t %}{{ g.grouper }}:{% for x in g.list %}{{ x.ten }}{% endfor %};{% endfor %}", dict(ds=[{"nhom": "a", "ten": 1}, {"nhom": "a", "ten": 2}, {"nhom": "b", "ten": 3}])),
    ("{# bỏ #}{% comment %}{{ a }}{% if %}{% endcomment %}x{% url 'ho_so_chi_tiet' 5 %}{% url 'vi_tri_chi_tiet' a %}", dict(a=7)),
    ("{% load l10n %}{{ f }}|{{ f|unlocalize }}|{{ ds }}", dict(f=2.5, ds=[1, 2])),
    ("{{ a.b.c }}|{{ a.b.c.d }}|{{ a.b.c.d|default:'k' }}", dict(a={"b": {"c": None}})),
    ("{% include '_phan_trang.html' %}", dict(trang={"paginator": {"num_pages": 5}, "has_previous": True, "number": 3, "previous_page_number": 2, "has_next": True, "next_page_number": 4}, tham_so="q=a&b=1")),
]
CHU = ["Báo cáo Đợt 1", "  NGUYỄN Thị Ánh ", "Đặng Đình Đức", "Ｆｕｌｌ ½ ①", "ẤẦẨẪẬ ợờởỡớ ưứừửữự", "a\u0301b", "İstanbul", "tab\tdòng\nmới", ""]
JS = [None, {"b": 1, "a": [True, None, 1.5, 2.0, 1e-7, 1e22], "Đ": "\"\\\n\t\x01/", "é": "é"}, {"ngay": D.date(2026, 1, 2), "gio": T, "tron": T.replace(microsecond=0), "luc": D.time(7, 5)}, [], {}, "đ\u2028", {"z": {"y": {"x": -5}}}]
NK = [dict(thoi_gian=T.replace(microsecond=ms), nguoi_dung_id=nd, ten_dang_nhap=ten, dia_chi_ip=ip, hanh_dong="SUA", doi_tuong="ho_so.HoSo",
           doi_tuong_id="12", mo_ta="Sửa “hồ sơ”\nđợt 1", du_lieu_truoc=t, du_lieu_sau=s)
      for ms, nd, ten, ip, t, s in [(123456, 5, "nv1", "10.0.0.1", {"tieu_de": "Cũ"}, {"tieu_de": "Mới \"x\"", "so": 3}), (0, None, "", None, None, None), (100, 1, "a", "::1", None, {"ds": [3, 1]})]]
Q = ['Hợp đồng "Việt  Anh"', "5-3-2012", "3/2012", "31/02/2012", '""', "2012", "“cụm từ” a", "15.03.2012 x", '"chưa đóng', "a b c d e f g h i j k l m n", "1949", "123/HĐTD", "2050"]
engine = engines["django"]
ra = {
    "mau": [{"mau": m, "du_lieu": ma(c), "ket_qua": engine.from_string(m).render(dict(c))} for m, c in MAU],
    "khong_dau": [[s, _khong_dau(s)] for s in CHU],
    "json": [[ma(v), _chuan_hoa(v)] for v in JS],
    "nhat_ky": [{"dong": ma(d), "hash": tinh_hash(d, "0" * 64)} for d in NK],
    "mat_khau": [["MatKhauThu@2026", make_password("MatKhauThu@2026")], ["mật khẩu có dấu Đ", make_password("mật khẩu có dấu Đ")]],
    "tu_khoa": [[q, [[t.goc, t.chu, [x.isoformat() for x in t.ngay] if t.ngay else None, t.cum, t.nhan] for t in tim_kiem.phan_tich(q, hieu_ma=False).tu]] for q in Q],
    "khoang_ngay": [[a, b, [x.isoformat() if x else None for x in khoang_ngay_tim(a, b)]] for a, b in [("01/2025", "12/2025"), ("", "15/03/2012"), ("", ""), ("2010", "2008"), ("31/02/2012", ""), ("2012", "31/02/2012")]],
    "to_dam": [[s, c, str(tim_kiem.to_dam(s, c))] for s, c in [("Nguyễn Thị Ánh, Khánh", ["anh"]), ("<b>Đà</b>", ["da"]), ("Công ty Việt Anh", ["viet anh", "anh"]), ("123/HĐTD-a", ["/hdtd", "123"]), ("x", []), (None, ["a"]), ("Ánh a\u0301nh", ["anh"])]],
}
print(json.dumps(ra, ensure_ascii=False, indent=1))
