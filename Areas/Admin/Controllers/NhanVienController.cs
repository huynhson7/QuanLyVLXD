using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    // Quản lý bảng NHANVIEN: chỉ quản trị viên được vào.
    // Thêm nhân viên = tạo tài khoản đăng nhập (mật khẩu được băm trước khi lưu).
    [Area("Admin")]
    [Authorize(Roles = VaiTro.QuanTriVien)]
    public class NhanVienController : Controller
    {
        private readonly CuaHangVLXDContext _db;

        public NhanVienController(CuaHangVLXDContext db)
        {
            _db = db;
        }

        // Đổi một nhân viên thành dòng cho bảng trên giao diện (không gửi mật khẩu ra ngoài)
        private static Dictionary<string, string> Dong(NhanVien x)
        {
            return new Dictionary<string, string>
            {
                ["maNhanVien"] = x.MaNhanVien,
                ["tenNhanVien"] = x.TenNhanVien,
                ["tenDangNhap"] = x.TenDangNhap,
                ["soDienThoai"] = x.SoDienThoai ?? "",
                ["vaiTro"] = x.VaiTro,
                ["trangThai"] = x.TrangThai ?? "Đang làm việc",
                ["diaChiNV"] = x.DiaChiNV ?? ""
            };
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _db.NhanViens.AsNoTracking().OrderBy(x => x.MaNhanVien).ToListAsync();

            // Cấu hình cột lấy từ AdminCauHinh, dữ liệu lấy từ SQL Server
            var vm = AdminCauHinh.NhanVien();
            vm.ApiUrl = Url.Action("Index", "NhanVien", new { area = "Admin" })!.TrimEnd('/');
            // Ô mật khẩu hiện cả khi sửa để quản trị viên đặt lại mật khẩu cho nhân viên quên mật khẩu
            var oMatKhau = vm.Fields.First(f => f.Key == "matKhau");
            oMatKhau.Label = "Mật khẩu (khi sửa: để trống nếu không đổi)";
            oMatKhau.OnlyOnAdd = false;
            oMatKhau.Required = false;   // bắt buộc khi thêm mới, máy chủ kiểm tra
            oMatKhau.Col = 12;
            oMatKhau.Placeholder = "Ít nhất 6 ký tự";
            vm.Rows = ds.Select(Dong).ToList();
            return View("_AdminList", vm);
        }

        // Thêm (laThem = true) hoặc sửa một nhân viên
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Luu(string? maNhanVien, string? tenNhanVien, string? tenDangNhap, string? soDienThoai,
            string? vaiTro, string? trangThai, string? diaChiNV, string? matKhau, bool laThem)
        {
            tenNhanVien = (tenNhanVien ?? "").Trim();
            tenDangNhap = (tenDangNhap ?? "").Trim();
            soDienThoai = string.IsNullOrWhiteSpace(soDienThoai) ? null : soDienThoai.Replace(" ", "").Trim();
            diaChiNV = string.IsNullOrWhiteSpace(diaChiNV) ? null : diaChiNV.Trim();

            // Kiểm tra dữ liệu phía máy chủ
            if (tenNhanVien == "")
                return Json(new { ok = false, thongBao = "Vui lòng nhập họ và tên." });
            if (soDienThoai != null && !Regex.IsMatch(soDienThoai, @"^0\d{9}$"))
                return Json(new { ok = false, thongBao = "Số điện thoại gồm 10 số, bắt đầu bằng 0." });
            if (vaiTro != "Quản trị viên" && vaiTro != "Nhân viên bán hàng")
                return Json(new { ok = false, thongBao = "Vui lòng chọn vai trò." });
            if (trangThai != "Đang làm việc" && trangThai != "Đã nghỉ việc")
                return Json(new { ok = false, thongBao = "Vui lòng chọn trạng thái." });

            NhanVien? nv;
            if (laThem)
            {
                if (!Regex.IsMatch(tenDangNhap, @"^[A-Za-z0-9_.]{4,30}$"))
                    return Json(new { ok = false, thongBao = "Tên đăng nhập từ 4 đến 30 ký tự: chữ không dấu, số, dấu chấm hoặc gạch dưới." });
                if (string.IsNullOrEmpty(matKhau) || matKhau.Length < 6)
                    return Json(new { ok = false, thongBao = "Mật khẩu ban đầu cần ít nhất 6 ký tự." });
                if (await _db.NhanViens.AnyAsync(x => x.TenDangNhap == tenDangNhap)
                    || await _db.KhachHangs.AnyAsync(x => x.TenDangNhap == tenDangNhap))
                    return Json(new { ok = false, thongBao = "Tên đăng nhập \"" + tenDangNhap + "\" đã có người dùng." });

                // Mã do máy chủ tự sinh: NV001, NV002...
                var maDaCo = await _db.NhanViens.Select(x => x.MaNhanVien).ToListAsync();
                nv = new NhanVien
                {
                    MaNhanVien = MaTuDong.Tiep(maDaCo, "NV"),
                    TenDangNhap = tenDangNhap,
                    MatKhau = MatKhauHelper.Bam(matKhau)
                };
                _db.NhanViens.Add(nv);
            }
            else
            {
                nv = await _db.NhanViens.FindAsync(maNhanVien);
                if (nv == null)
                    return Json(new { ok = false, thongBao = "Không tìm thấy nhân viên " + maNhanVien + "." });

                // Không cho tự hạ quyền hoặc tự khóa chính mình (tránh mất quyền quản trị)
                var maDangNhap = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (nv.MaNhanVien == maDangNhap && (vaiTro != "Quản trị viên" || trangThai != "Đang làm việc"))
                    return Json(new { ok = false, thongBao = "Bạn không thể tự đổi vai trò hoặc cho chính mình nghỉ việc." });
                // Tên đăng nhập không đổi khi sửa. Có nhập mật khẩu mới thì đặt lại
                if (!string.IsNullOrEmpty(matKhau))
                {
                    if (matKhau.Length < 6)
                        return Json(new { ok = false, thongBao = "Mật khẩu mới cần ít nhất 6 ký tự." });
                    nv.MatKhau = MatKhauHelper.Bam(matKhau);
                }
            }

            nv.TenNhanVien = tenNhanVien;
            nv.SoDienThoai = soDienThoai;
            nv.DiaChiNV = diaChiNV;
            nv.VaiTro = vaiTro;
            nv.TrangThai = trangThai;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Json(new { ok = false, thongBao = "Không lưu được, vui lòng thử lại." });
            }
            return Json(new { ok = true, row = Dong(nv) });
        }
    }
}
