using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = VaiTro.NoiBo)]
    public class TaiKhoanController : Controller
    {
        private readonly CuaHangVLXDContext _db;

        public TaiKhoanController(CuaHangVLXDContext db)
        {
            _db = db;
        }

        // Lấy nhân viên đang đăng nhập theo mã lưu trong cookie
        private NhanVien? NhanVienDangNhap()
        {
            var ma = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return ma == null ? null : _db.NhanViens.Find(ma);
        }

        // Thông tin cá nhân của người đang đăng nhập
        [HttpGet]
        public IActionResult Index()
        {
            var nv = NhanVienDangNhap();
            if (nv == null) return RedirectToAction("Login", "Account", new { area = "" });
            return View(nv);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string tenNhanVien, string? soDienThoai, string? diaChiNV)
        {
            var nv = NhanVienDangNhap();
            if (nv == null) return RedirectToAction("Login", "Account", new { area = "" });

            tenNhanVien = (tenNhanVien ?? "").Trim();
            soDienThoai = string.IsNullOrWhiteSpace(soDienThoai) ? null : soDienThoai.Replace(" ", "").Trim();
            if (tenNhanVien == "")
            {
                ViewBag.Loi = "Vui lòng nhập họ và tên.";
                return View(nv);
            }
            if (soDienThoai != null && !Regex.IsMatch(soDienThoai, @"^0\d{9}$"))
            {
                ViewBag.Loi = "Số điện thoại gồm 10 số, bắt đầu bằng 0.";
                return View(nv);
            }

            nv.TenNhanVien = tenNhanVien;
            nv.SoDienThoai = soDienThoai;
            nv.DiaChiNV = string.IsNullOrWhiteSpace(diaChiNV) ? null : diaChiNV.Trim();
            await _db.SaveChangesAsync();

            // Cập nhật lại cookie để thanh trên cùng hiện tên mới
            var identity = new ClaimsIdentity(User.Claims.Where(c => c.Type != "HoTen"), CookieAuthenticationDefaults.AuthenticationScheme);
            identity.AddClaim(new Claim("HoTen", nv.TenNhanVien));
            var ketQua = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), ketQua.Properties);

            TempData["ThongBao"] = "Đã cập nhật thông tin cá nhân.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult DoiMatKhau()
        {
            var nv = NhanVienDangNhap();
            if (nv == null) return RedirectToAction("Login", "Account", new { area = "" });
            return View(nv);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DoiMatKhau(string matKhauCu, string matKhauMoi, string xacNhan)
        {
            var nv = NhanVienDangNhap();
            if (nv == null) return RedirectToAction("Login", "Account", new { area = "" });

            if (!MatKhauHelper.KiemTra(nv.MatKhau, matKhauCu))
            {
                ViewBag.Loi = "Mật khẩu hiện tại không đúng.";
                return View(nv);
            }
            if (string.IsNullOrEmpty(matKhauMoi) || matKhauMoi.Length < 6)
            {
                ViewBag.Loi = "Mật khẩu mới phải có ít nhất 6 ký tự.";
                return View(nv);
            }
            if (matKhauMoi != xacNhan)
            {
                ViewBag.Loi = "Mật khẩu xác nhận không trùng khớp.";
                return View(nv);
            }

            nv.MatKhau = MatKhauHelper.Bam(matKhauMoi);
            await _db.SaveChangesAsync();
            TempData["ThongBao"] = "Đã đổi mật khẩu thành công.";
            return RedirectToAction("DoiMatKhau");
        }
    }
}
