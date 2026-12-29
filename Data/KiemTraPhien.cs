using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Data
{
    // Chạy ở MỖI lần truy cập của người đã đăng nhập (sự kiện OnValidatePrincipal của cookie).
    // Đọc lại tài khoản trong CSDL: nếu tài khoản bị khóa / nghỉ việc / bị xóa / đổi vai trò
    // thì hủy cookie ngay, người dùng phải đăng nhập lại (không chờ cookie hết hạn).
    public static class KiemTraPhien
    {
        public static async Task KiemTraAsync(CookieValidatePrincipalContext context)
        {
            var user = context.Principal;
            if (user?.Identity?.IsAuthenticated != true) return;

            var ma = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var vaiTro = user.FindFirstValue(ClaimTypes.Role);
            var db = context.HttpContext.RequestServices.GetRequiredService<CuaHangVLXDContext>();

            bool conHopLe;
            if (vaiTro == VaiTro.KhachHang)
            {
                var kh = await db.KhachHangs.AsNoTracking()
                    .Where(x => x.MaKhachHang == ma)
                    .Select(x => new { x.TrangThai })
                    .FirstOrDefaultAsync();
                conHopLe = kh != null && kh.TrangThai != NghiepVu.DaKhoa;
            }
            else
            {
                var nv = await db.NhanViens.AsNoTracking()
                    .Where(x => x.MaNhanVien == ma)
                    .Select(x => new { x.VaiTro, x.TrangThai })
                    .FirstOrDefaultAsync();
                conHopLe = nv != null
                    && nv.TrangThai != "Đã nghỉ việc"
                    && VaiTro.TuNhanVien(nv.VaiTro) == vaiTro;   // vai trò trong cookie phải khớp CSDL
            }

            if (!conHopLe)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        }
    }
}
