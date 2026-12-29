using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Controllers
{
    public class AccountController : Controller
    {
        private readonly CuaHangVLXDContext _db;

        public AccountController(CuaHangVLXDContext db)
        {
            _db = db;
        }

        // ================= ĐĂNG NHẬP =================
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return VeTrangChinh();
            }
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string tenDangNhap, string matKhau, bool ghiNho = false, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            ViewBag.TenDangNhap = tenDangNhap;
            tenDangNhap = (tenDangNhap ?? "").Trim();

            if (tenDangNhap == "" || string.IsNullOrEmpty(matKhau))
            {
                ViewBag.Loi = "Vui lòng nhập tên đăng nhập và mật khẩu.";
                return View();
            }

            // 1. Tìm trong bảng NHANVIEN (quản trị viên, nhân viên bán hàng)
            var nv = await _db.NhanViens.AsNoTracking().FirstOrDefaultAsync(x => x.TenDangNhap == tenDangNhap);
            if (nv != null && MatKhauHelper.KiemTra(nv.MatKhau, matKhau))
            {
                if (nv.TrangThai == "Đã nghỉ việc")
                {
                    ViewBag.Loi = "Tài khoản nhân viên này đã ngừng hoạt động.";
                    return View();
                }
                await GhiCookie(nv.MaNhanVien, nv.TenDangNhap, nv.TenNhanVien, VaiTro.TuNhanVien(nv.VaiTro), nv.VaiTro, ghiNho);
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            }

            // 2. Tìm trong bảng KHACHHANG (chủ đầu tư)
            var kh = await _db.KhachHangs.AsNoTracking().FirstOrDefaultAsync(x => x.TenDangNhap == tenDangNhap);
            if (kh != null && MatKhauHelper.KiemTra(kh.MatKhau, matKhau))
            {
                if (kh.TrangThai == NghiepVu.DaKhoa)
                {
                    ViewBag.Loi = "Tài khoản đã bị khóa. Vui lòng liên hệ cửa hàng.";
                    return View();
                }
                await GhiCookie(kh.MaKhachHang, kh.TenDangNhap, kh.HoVaTen, VaiTro.KhachHang, "Khách hàng", ghiNho);
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Loi = "Tên đăng nhập hoặc mật khẩu không đúng.";
            return View();
        }

        // Tạo cookie đăng nhập chứa mã, tên và vai trò của người dùng
        private async Task GhiCookie(string ma, string tenDangNhap, string hoTen, string vaiTro, string tenVaiTro, bool ghiNho)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, ma),
                new Claim(ClaimTypes.Name, tenDangNhap),
                new Claim("HoTen", hoTen),
                new Claim("TenVaiTro", tenVaiTro),
                new Claim(ClaimTypes.Role, vaiTro)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var thuocTinh = new AuthenticationProperties
            {
                IsPersistent = ghiNho,                                           // "Ghi nhớ đăng nhập"
                ExpiresUtc = ghiNho ? DateTimeOffset.UtcNow.AddDays(7) : null
            };
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), thuocTinh);
        }

        private IActionResult VeTrangChinh()
        {
            if (User.IsInRole(VaiTro.QuanTriVien) || User.IsInRole(VaiTro.NhanVien))
            {
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            }
            return RedirectToAction("Index", "Home");
        }

        // ================= ĐĂNG KÝ (khách hàng / chủ đầu tư) =================
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return VeTrangChinh();
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string hoVaTen, string soDienThoai, string diaChi,
            string tenDangNhap, string matKhau, string nhapLaiMatKhau, bool dongYDieuKhoan = false)
        {
            hoVaTen = (hoVaTen ?? "").Trim();
            soDienThoai = (soDienThoai ?? "").Replace(" ", "").Trim();
            diaChi = (diaChi ?? "").Trim();
            tenDangNhap = (tenDangNhap ?? "").Trim();
            ViewBag.HoVaTen = hoVaTen;
            ViewBag.SoDienThoai = soDienThoai;
            ViewBag.DiaChi = diaChi;
            ViewBag.TenDangNhap = tenDangNhap;

            // Kiểm tra dữ liệu phía máy chủ (không tin hoàn toàn vào kiểm tra trên trình duyệt)
            string? loi = null;
            if (hoVaTen == "" || diaChi == "") loi = "Vui lòng nhập đầy đủ họ tên và địa chỉ.";
            else if (!Regex.IsMatch(soDienThoai, @"^0\d{9}$")) loi = "Số điện thoại gồm 10 chữ số, bắt đầu bằng 0.";
            else if (!Regex.IsMatch(tenDangNhap, @"^[A-Za-z0-9_.]{4,30}$")) loi = "Tên đăng nhập từ 4 đến 30 ký tự: chữ không dấu, số, dấu chấm hoặc gạch dưới.";
            else if (string.IsNullOrEmpty(matKhau) || matKhau.Length < 6) loi = "Mật khẩu cần ít nhất 6 ký tự.";
            else if (matKhau != nhapLaiMatKhau) loi = "Mật khẩu nhập lại chưa khớp.";
            else if (!dongYDieuKhoan) loi = "Bạn cần đồng ý điều khoản để tạo tài khoản.";
            else if (await _db.KhachHangs.AnyAsync(x => x.TenDangNhap == tenDangNhap)
                  || await _db.NhanViens.AnyAsync(x => x.TenDangNhap == tenDangNhap))
                loi = "Tên đăng nhập này đã có người dùng. Vui lòng chọn tên khác.";

            if (loi != null)
            {
                ViewBag.Loi = loi;
                return View();
            }

            var maDaCo = await _db.KhachHangs.Select(x => x.MaKhachHang).ToListAsync();
            var kh = new KhachHang
            {
                MaKhachHang = MaTuDong.Tiep(maDaCo, "KH"),
                TenDangNhap = tenDangNhap,
                MatKhau = MatKhauHelper.Bam(matKhau),
                HoVaTen = hoVaTen,
                SoDienThoai = soDienThoai,
                DiaChi = diaChi,
                TrangThai = "Hoạt động"
            };
            _db.KhachHangs.Add(kh);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Hai người đăng ký cùng lúc có thể trùng mã hoặc trùng tên đăng nhập
                ViewBag.Loi = "Không tạo được tài khoản, vui lòng thử lại.";
                return View();
            }

            TempData["ThongBao"] = "Tạo tài khoản thành công. Mời bạn đăng nhập.";
            return RedirectToAction("Login");
        }

        // ================= ĐĂNG XUẤT =================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // Trang báo không đủ quyền truy cập
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // ================= QUÊN MẬT KHẨU (chỉ giao diện, chưa gửi email thật) =================
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ForgotPassword(string taiKhoan)
        {
            TempData["ThongBao"] = "Nếu tài khoản tồn tại, hướng dẫn đặt lại mật khẩu sẽ được gửi đến bạn.";
            return RedirectToAction("ForgotPassword");
        }
    }
}
