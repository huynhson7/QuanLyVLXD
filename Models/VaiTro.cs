namespace QuanLyVLXD.Models
{
    // Tên các vai trò (Role) dùng khi đăng nhập bằng cookie và khi phân quyền [Authorize(Roles = ...)]
    public static class VaiTro
    {
        public const string QuanTriVien = "QuanTriVien";   // NHANVIEN có VaiTro = "Quản trị viên"
        public const string NhanVien = "NhanVien";         // NHANVIEN có VaiTro = "Nhân viên bán hàng"
        public const string KhachHang = "KhachHang";       // KHACHHANG (chủ đầu tư)

        // Dùng cho khu vực quản trị: cả quản trị viên và nhân viên đều vào được
        public const string NoiBo = QuanTriVien + "," + NhanVien;

        // Đổi chữ trong cột NHANVIEN.VaiTro thành tên vai trò
        public static string TuNhanVien(string vaiTroTrongCSDL)
        {
            return vaiTroTrongCSDL == "Quản trị viên" ? QuanTriVien : NhanVien;
        }
    }
}
