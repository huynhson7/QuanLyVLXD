using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    // Quản lý bảng KHACHHANG (chủ đầu tư). Quản trị viên: thêm tài khoản, sửa, khóa/mở khóa (không xóa để giữ lịch sử đơn hàng).
    // Nhân viên bán hàng: chỉ xem.
    [Area("Admin")]
    [Authorize(Roles = VaiTro.NoiBo)]
    public class KhachHangController : Controller
    {
        private readonly CuaHangVLXDContext _db;

        public KhachHangController(CuaHangVLXDContext db)
        {
            _db = db;
        }

        // Không gửi mật khẩu ra giao diện
        private static Dictionary<string, string> Dong(KhachHang x, int soDuAn)
        {
            return new Dictionary<string, string>
            {
                ["maKhachHang"] = x.MaKhachHang,
                ["hoVaTen"] = x.HoVaTen,
                ["tenDangNhap"] = x.TenDangNhap,
                ["soDienThoai"] = x.SoDienThoai,
                ["trangThai"] = x.TrangThai ?? NghiepVu.HoatDong,
                ["soDuAn"] = soDuAn.ToString(),
                ["diaChi"] = x.DiaChi
            };
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _db.KhachHangs.AsNoTracking().OrderBy(x => x.MaKhachHang)
                .Select(x => new { KH = x, SoDA = x.DuAns.Count }).ToListAsync();

            var vm = AdminCauHinh.KhachHang();
            vm.ApiUrl = Url.Action("Index", "KhachHang", new { area = "Admin" })!.TrimEnd('/');
            vm.Rows = ds.Select(d => Dong(d.KH, d.SoDA)).ToList();

            // Ô mật khẩu hiện cả khi sửa để quản trị viên đặt lại mật khẩu cho khách quên mật khẩu
            var oMatKhau = vm.Fields.First(f => f.Key == "matKhau");
            oMatKhau.Label = "Mật khẩu (khi sửa: để trống nếu không đổi)";
            oMatKhau.OnlyOnAdd = false;
            oMatKhau.Required = false;   // bắt buộc khi thêm mới, máy chủ kiểm tra
            oMatKhau.Col = 12;
            oMatKhau.Placeholder = "Ít nhất 6 ký tự";

            // Phân quyền: nhân viên bán hàng chỉ xem thông tin khách hàng
            bool laQuanTri = User.IsInRole(VaiTro.QuanTriVien);
            vm.CanAdd = laQuanTri;
            vm.CanEdit = laQuanTri;
            vm.CanDelete = false;
            return View("_AdminList", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VaiTro.QuanTriVien)]
        public async Task<IActionResult> Luu(string? maKhachHang, string? hoVaTen, string? tenDangNhap, string? soDienThoai,
            string? trangThai, string? diaChi, string? matKhau, bool laThem)
        {
            hoVaTen = (hoVaTen ?? "").Trim();
            tenDangNhap = (tenDangNhap ?? "").Trim();
            soDienThoai = (soDienThoai ?? "").Replace(" ", "").Trim();
            diaChi = (diaChi ?? "").Trim();

            if (hoVaTen == "" || hoVaTen.Length > 155)
                return Json(new { ok = false, thongBao = "Vui lòng nhập họ và tên (tối đa 155 ký tự)." });
            if (!Regex.IsMatch(soDienThoai, @"^0\d{9}$"))
                return Json(new { ok = false, thongBao = "Số điện thoại gồm 10 số, bắt đầu bằng 0." });
            if (diaChi == "" || diaChi.Length > 155)
                return Json(new { ok = false, thongBao = "Vui lòng nhập địa chỉ (tối đa 155 ký tự)." });
            if (trangThai != NghiepVu.HoatDong && trangThai != NghiepVu.DaKhoa)
                return Json(new { ok = false, thongBao = "Vui lòng chọn trạng thái." });

            KhachHang? kh;
            if (laThem)
            {
                if (!Regex.IsMatch(tenDangNhap, @"^[A-Za-z0-9_.]{4,30}$"))
                    return Json(new { ok = false, thongBao = "Tên đăng nhập từ 4 đến 30 ký tự: chữ không dấu, số, dấu chấm hoặc gạch dưới." });
                if (string.IsNullOrEmpty(matKhau) || matKhau.Length < 6)
                    return Json(new { ok = false, thongBao = "Mật khẩu ban đầu cần ít nhất 6 ký tự." });
                if (await _db.KhachHangs.AnyAsync(x => x.TenDangNhap == tenDangNhap)
                    || await _db.NhanViens.AnyAsync(x => x.TenDangNhap == tenDangNhap))
                    return Json(new { ok = false, thongBao = "Tên đăng nhập \"" + tenDangNhap + "\" đã có người dùng." });

                var maDaCo = await _db.KhachHangs.Select(x => x.MaKhachHang).ToListAsync();
                kh = new KhachHang
                {
                    MaKhachHang = MaTuDong.Tiep(maDaCo, "KH"),
                    TenDangNhap = tenDangNhap,
                    MatKhau = MatKhauHelper.Bam(matKhau)
                };
                _db.KhachHangs.Add(kh);
            }
            else
            {
                kh = await _db.KhachHangs.FindAsync(maKhachHang);
                if (kh == null)
                    return Json(new { ok = false, thongBao = "Không tìm thấy khách hàng " + maKhachHang + "." });
                // Tên đăng nhập không đổi. Có nhập mật khẩu mới thì đặt lại (khách quên mật khẩu liên hệ cửa hàng)
                if (!string.IsNullOrEmpty(matKhau))
                {
                    if (matKhau.Length < 6)
                        return Json(new { ok = false, thongBao = "Mật khẩu mới cần ít nhất 6 ký tự." });
                    kh.MatKhau = MatKhauHelper.Bam(matKhau);
                }
            }

            kh.HoVaTen = hoVaTen;
            kh.SoDienThoai = soDienThoai;
            kh.DiaChi = diaChi;
            kh.TrangThai = trangThai;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Json(new { ok = false, thongBao = "Không lưu được, vui lòng thử lại." });
            }
            int soDuAn = await _db.DuAns.CountAsync(x => x.MaKhachHang == kh.MaKhachHang);
            return Json(new { ok = true, row = Dong(kh, soDuAn) });
        }
    }
}
