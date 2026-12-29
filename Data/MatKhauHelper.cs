using Microsoft.AspNetCore.Identity;

namespace QuanLyVLXD.Data
{
    // Băm và kiểm tra mật khẩu. Chỉ dùng lớp PasswordHasher có sẵn trong ASP.NET Core
    // (PBKDF2 + salt), không cài thêm ASP.NET Core Identity.
    public static class MatKhauHelper
    {
        private static readonly PasswordHasher<object> _hasher = new PasswordHasher<object>();
        private static readonly object _nguoiDung = new object();

        public static string Bam(string matKhau)
        {
            return _hasher.HashPassword(_nguoiDung, matKhau);
        }

        public static bool KiemTra(string matKhauDaBam, string matKhauNhap)
        {
            if (string.IsNullOrEmpty(matKhauDaBam) || string.IsNullOrEmpty(matKhauNhap)) return false;
            try
            {
                return _hasher.VerifyHashedPassword(_nguoiDung, matKhauDaBam, matKhauNhap) != PasswordVerificationResult.Failed;
            }
            catch (FormatException)
            {
                // Chuỗi trong CSDL không phải mật khẩu đã băm (ví dụ nhập tay bằng SQL)
                return false;
            }
        }
    }
}
