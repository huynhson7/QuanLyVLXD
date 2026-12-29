using QuanLyVLXD.Models;

namespace QuanLyVLXD.Data
{
    // Chạy một lần khi khởi động: nếu bảng NHANVIEN chưa có ai thì tạo tài khoản quản trị đầu tiên
    // để có thể đăng nhập vào trang quản trị. Nên đổi mật khẩu ngay sau lần đăng nhập đầu.
    public static class KhoiTaoDuLieu
    {
        public static void TaoQuanTriVienDauTien(CuaHangVLXDContext db)
        {
            if (db.NhanViens.Any()) return;

            db.NhanViens.Add(new NhanVien
            {
                MaNhanVien = "NV001",
                TenDangNhap = "admin",
                MatKhau = MatKhauHelper.Bam("Admin@123"),
                TenNhanVien = "Quản trị viên",
                VaiTro = "Quản trị viên",
                TrangThai = "Đang làm việc"
            });
            db.SaveChanges();
        }
    }
}
