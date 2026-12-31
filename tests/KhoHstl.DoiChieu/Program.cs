// Chạy lại các yêu cầu đã ghi từ bộ kiểm thử của bản cũ (tests/doi_chieu/ghi_lai.py) trên bản mới, so trang trả về và dữ liệu sau đó.
//   KhoHstl.DoiChieu <thư mục ghi> [lọc theo tên phép thử...] [--chi-tiet] [--xem <tên.stt>] [--phan i/n]
// Cần biến môi trường KHO_THU_KET_NOI: chuỗi kết nối tới một CSDL thử (bị xóa sạch dữ liệu nhiều lần).
using KhoHstl.DoiChieu;

return new ChayLai(args).Chay();
