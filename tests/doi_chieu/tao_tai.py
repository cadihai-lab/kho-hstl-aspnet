"""Sinh dữ liệu GIẢ cỡ lớn trong bản cũ (PostgreSQL) để thử lệnh chuyen-du-lieu và đo tải bản mới.

Chạy trong thư mục bản cũ, CSDL mới tinh đã migrate:  DB_NAME=kho_tai python manage.py shell < tao_tai.py
Biến SO_HO_SO đổi số hồ sơ. Tệp cai_dat/thu/ban_cu_gia.sql làm bằng SO_HO_SO=200 rồi pg_dump --no-owner --no-acl.
Mọi tên, số đều bịa; không lấy từ dữ liệu của chi nhánh.
"""
import os
import random
from datetime import date

from django.contrib.auth.hashers import make_password

from apps.ho_so.models import HoSo, VanBanHoSo
from apps.kho.models import Hop, ViTri
from apps.nhat_ky.dich_vu import ghi
from apps.tai_khoan.models import NguoiDung, PhanCong, VaiTro
from apps.to_chuc.models import DonVi

random.seed(2026)
goc = DonVi.objects.create(ma="CN", ten="Chi nhánh Thử", loai="CHI_NHANH")
phong = [DonVi.objects.create(ma=f"P{i}", ten=f"Phòng Giả {i}", loai="PHONG", don_vi_cha=goc) for i in range(1, 7)]
vt = {v.ma: v for v in VaiTro.objects.all()}
mk = make_password("ThuNghiem@2026")
nguoi = []
for i in range(1, 121):
    u = NguoiDung.objects.create(username=f"nv{i:03}", ho_ten=f"Nhân viên Giả {i}", don_vi=phong[i % 6], password=mk, bat_buoc_doi_mat_khau=False)
    ma = "QUAN_TRI_HE_THONG" if i == 1 else "QUAN_LY_KHO" if i <= 10 else "CAN_BO_LUU_TRU" if i <= 60 else "CAN_BO_LAP_HO_SO"
    PhanCong.objects.create(nguoi_dung=u, vai_tro=vt[ma], don_vi_pham_vi=u.don_vi if ma == "CAN_BO_LAP_HO_SO" else None)
    nguoi.append(u)
ngan = []
for k in ("KA", "KB"):
    kho = ViTri.objects.create(loai="KHO", ma=k, ten=f"Kho giả {k}", don_vi_quan_ly=goc)
    for g in range(1, 9):
        gia = ViTri.objects.create(loai="GIA", ma=f"{k}-D{g:02}", ten=f"Dãy {g}", vi_tri_cha=kho)
        for t in range(1, 21):
            ngan.append(ViTri.objects.create(loai="NGAN", ma=f"{k}-D{g:02}-T{t:02}", ten=f"Tầng {t}", vi_tri_cha=gia))
hop = [Hop.objects.create(ma=f"H-{i:04}", loai="HOP", don_vi=phong[i % 6], vi_tri=random.choice(ngan), nguoi_tao=nguoi[0]) for i in range(1, 501)]
VIEC = ["Hồ sơ cho vay", "Chứng từ kế toán ngày", "Hồ sơ mở tài khoản", "Báo cáo quyết toán", "Hợp đồng thuê nhà", "Hồ sơ tuyển dụng", "Kế hoạch kinh doanh", "Hồ sơ xây dựng cơ bản"]
HO, DEM, TEN = ["Nguyễn", "Trần", "Lê", "Phạm", "Đặng", "Đỗ"], ["Văn", "Thị", "Đức", "Ngọc"], ["Giả", "Thử", "Mẫu", "Bịa", "Ướm", "Ví Dụ"]
for i in range(1, int(os.environ.get("SO_HO_SO", "12000")) + 1):
    dv, nam, h = phong[i % 6], random.randint(2006, 2025), random.choice(hop)
    han = random.choice([("SO_NAM", 5, "5 năm"), ("SO_NAM", 20, "20 năm"), ("VINH_VIEN", None, "Vĩnh viễn")])
    hs = HoSo(don_vi=dv, ma=f"{dv.ma}-{nam}-{i:05}", tieu_de=f"{random.choice(VIEC)} {random.choice(HO)} {random.choice(DEM)} {random.choice(TEN)} số {i} \"năm {nam}\"",
              thoi_gian_bat_dau=f"01/{nam}", thoi_gian_ket_thuc=f"12/{nam}", so_to_trang=random.randint(1, 300), thoi_han_loai=han[0], thoi_han_so_nam=han[1],
              thoi_han_hien_thi=han[2], trang_thai="TRONG_KHO", nguon="DU_LIEU_CU", hop=h, nguoi_tao=nguoi[i % 60], ghi_chu="Dòng 1\nDòng 2 — ký tự €, 😀" if i % 50 == 0 else "")
    hs.save()
    if i % 6 == 0:
        VanBanHoSo.objects.create(ho_so=hs, stt=1, so_ky_hieu=f"{i}/TB", ngay=date(nam, 3, 1), trich_yeu=f"Thông báo giả {i}", tac_gia="Phòng Giả", to_so="1", nguoi_ghi=nguoi[0])
    if i % 4 == 0:
        ghi("SUA", nguoi_dung=nguoi[0], dia_chi_ip="10.0.0.5", doi_tuong="ho_so.HoSo", doi_tuong_id=hs.pk, mo_ta=f"Sửa giả {i} é ê 😀",
            du_lieu_truoc={"b": 1.5, "a": None, "ngày": date(nam, 1, 2), "ds": [1, "x\n\"y\"", {"đ": True}]}, du_lieu_sau={"b": 12345678901234, "c": 0.1, "d": -2.25, "/": "</script>\u2028"})
print("xong", HoSo.objects.count())
