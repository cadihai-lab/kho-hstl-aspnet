"""Đo tải: N người đăng nhập rồi mở trang liên tục, nghỉ 1-3 giây giữa hai trang. Dữ liệu giả do tao_tai.py sinh.
    python do_tai.py http://localhost:5080 100 45"""
import asyncio, random, re, sys, time
from collections import defaultdict
import httpx2 as httpx

goc, so_nguoi, giay = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
CHO = 20 if so_nguoi > 20 else 3  # giây dành cho đăng nhập
lau, loi = defaultdict(list), defaultdict(int)


async def mo(c, ten, pt, url, **kw):
    t = time.perf_counter()
    try:
        r = await c.request(pt, goc + url, **kw)
    except Exception as e:
        loi[f"{ten} {type(e).__name__}"] += 1
        return ""
    lau[ten].append(time.perf_counter() - t)
    if r.status_code >= 400 or "/dang-nhap" in str(r.url):
        loi[f"{ten} {r.status_code} {r.url.path}"] += 1
    return r.text


async def nguoi(i, het):
    async with httpx.AsyncClient(timeout=60, follow_redirects=True) as c:
        await asyncio.sleep(random.random() * CHO / 2)
        s = await mo(c, "trang đăng nhập", "GET", "/tai-khoan/dang-nhap/")
        loi.pop("trang đăng nhập 200 /tai-khoan/dang-nhap/", None)
        csrf = re.search(r'name="csrfmiddlewaretoken" value="([^"]+)"', s).group(1)
        await mo(c, "đăng nhập", "POST", "/tai-khoan/dang-nhap/", data={"csrfmiddlewaretoken": csrf, "username": f"nv{i:03}", "password": "ThuNghiem@2026"})
        await asyncio.sleep(max(0, dau + CHO - time.time()))  # đo khi mọi người đã vào xong
        while time.time() < het:
            await asyncio.sleep(random.uniform(1, 3))
            v = random.random()
            if v < .15: await mo(c, "tổng quan", "GET", "/")
            elif v < .35: await mo(c, "danh sách hồ sơ", "GET", f"/ho-so/?trang={random.randint(1, 20)}")
            elif v < .75: await mo(c, "tìm hồ sơ", "GET", "/ho-so/", params={"q": random.choice(["cho vay giả", "chung tu 2015", "ke toan mau", f"số {random.randint(1, 12000)}", "bịa hợp đồng"])})
            else: await mo(c, "xem hồ sơ", "GET", f"/ho-so/{random.randint(1, 2000) * 6 + i % 6}/")


async def chinh():
    global dau
    dau = time.time()
    het = dau + CHO + giay
    await asyncio.gather(*(nguoi(i, het) for i in range(1, so_nguoi + 1)))
    for k, v in lau.items():
        v.sort()
        print(f"{k:18} {len(v):5} lượt  giữa {v[len(v)//2]*1000:6.0f} ms  95% dưới {v[int(len(v)*.95)]*1000:6.0f} ms  lâu nhất {v[-1]*1000:6.0f} ms")
    print("Lỗi:", dict(loi) or "không")

asyncio.run(chinh())
