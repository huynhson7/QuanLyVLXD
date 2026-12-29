using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    // Quản lý bảng THUONGHIEU: xem, tìm kiếm, lọc theo nước, thêm, sửa, xóa
    [Area("Admin")]
    [Authorize(Roles = VaiTro.NoiBo)]
    public class ThuongHieuController : Controller
    {
        private readonly CuaHangVLXDContext _db;
        private readonly IWebHostEnvironment _env;

        // Logo tải lên lưu ở wwwroot/images/thuong-hieu/, cột Logo chỉ lưu tên file
        private static readonly string[] DuoiAnhHopLe = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long AnhToiDa = 2 * 1024 * 1024;

        public ThuongHieuController(CuaHangVLXDContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        private static Dictionary<string, string> Dong(ThuongHieu x, int soSanPham)
        {
            return new Dictionary<string, string>
            {
                ["maThuongHieu"] = x.MaThuongHieu,
                ["tenThuongHieu"] = x.TenThuongHieu,
                ["maNuocSX"] = x.MaNuocSX,
                ["logo"] = x.Logo ?? "",
                ["soSanPham"] = soSanPham.ToString()
            };
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _db.ThuongHieus
                .OrderBy(x => x.MaThuongHieu)
                .Select(x => new { TH = x, SoSP = x.SanPhams.Count })
                .ToListAsync();

            // Danh sách nước sản xuất cho ô chọn và bộ lọc, đọc từ CSDL
            var nuoc = await _db.NuocSanXuats.OrderBy(x => x.TenNuocSX)
                .Select(x => new AdminOption(x.MaNuocSX, x.TenNuocSX, ""))
                .ToListAsync();

            var vm = AdminCauHinh.ThuongHieu();
            vm.ApiUrl = Url.Action("Index", "ThuongHieu", new { area = "Admin" })!.TrimEnd('/');
            vm.FilterField = "maNuocSX";
            vm.FilterLabel = "Tất cả nước sản xuất";
            vm.Fields.First(f => f.Key == "maNuocSX").Options = nuoc;
            vm.Rows = ds.Select(d => Dong(d.TH, d.SoSP)).ToList();
            // Phân quyền: nhân viên chỉ xem, không thêm/sửa/xóa
            bool laQuanTri = User.IsInRole(VaiTro.QuanTriVien);
            vm.CanAdd = laQuanTri;
            vm.CanEdit = laQuanTri;
            vm.CanDelete = laQuanTri;
            return View("_AdminList", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VaiTro.QuanTriVien)]   // chặn cả ở máy chủ, không chỉ ẩn nút
        public async Task<IActionResult> Luu(string? maThuongHieu, string? tenThuongHieu, string? maNuocSX, string? logo, bool laThem, IFormFile? tepAnh)
        {
            tenThuongHieu = (tenThuongHieu ?? "").Trim();
            logo = string.IsNullOrWhiteSpace(logo) ? null : logo.Trim();

            if (tenThuongHieu == "")
                return Json(new { ok = false, thongBao = "Vui lòng nhập tên thương hiệu." });
            if (tenThuongHieu.Length > 100 || (logo?.Length ?? 0) > 255)
                return Json(new { ok = false, thongBao = "Nội dung nhập quá dài." });
            if (logo != null && (logo.Contains("..") || logo.Contains('\\')))
                return Json(new { ok = false, thongBao = "Tên tệp logo không hợp lệ." });
            string duoiAnh = "";
            if (tepAnh != null && tepAnh.Length > 0)
            {
                duoiAnh = Path.GetExtension(tepAnh.FileName).ToLowerInvariant();
                if (!DuoiAnhHopLe.Contains(duoiAnh) || !(tepAnh.ContentType ?? "").StartsWith("image/"))
                    return Json(new { ok = false, thongBao = "Chỉ nhận ảnh JPG, PNG hoặc WEBP." });
                if (tepAnh.Length > AnhToiDa)
                    return Json(new { ok = false, thongBao = "Ảnh lớn hơn 2 MB, vui lòng chọn ảnh nhỏ hơn." });
            }
            if (string.IsNullOrEmpty(maNuocSX) || !await _db.NuocSanXuats.AnyAsync(x => x.MaNuocSX == maNuocSX))
                return Json(new { ok = false, thongBao = "Vui lòng chọn nước sản xuất có trong danh sách." });
            if (await _db.ThuongHieus.AnyAsync(x => x.TenThuongHieu == tenThuongHieu && x.MaThuongHieu != maThuongHieu))
                return Json(new { ok = false, thongBao = "Đã có thương hiệu \"" + tenThuongHieu + "\"." });

            ThuongHieu? th;
            if (laThem)
            {
                var maDaCo = await _db.ThuongHieus.Select(x => x.MaThuongHieu).ToListAsync();
                th = new ThuongHieu { MaThuongHieu = MaTuDong.Tiep(maDaCo, "TH") };
                _db.ThuongHieus.Add(th);
            }
            else
            {
                th = await _db.ThuongHieus.FindAsync(maThuongHieu);
                if (th == null)
                    return Json(new { ok = false, thongBao = "Không tìm thấy " + maThuongHieu + ". Có thể đã bị xóa." });
            }
            th.TenThuongHieu = tenThuongHieu;
            th.MaNuocSX = maNuocSX;

            // Có chọn logo mới: lưu file với tên theo mã thương hiệu + thời điểm
            string? fileMoi = null;
            if (duoiAnh != "")
            {
                var tenFile = th.MaThuongHieu.ToLowerInvariant() + "-" + DateTime.Now.ToString("yyyyMMddHHmmss") + duoiAnh;
                var thuMuc = Path.Combine(_env.WebRootPath, "images", "thuong-hieu");
                Directory.CreateDirectory(thuMuc);
                fileMoi = Path.Combine(thuMuc, tenFile);
                await using (var luong = System.IO.File.Create(fileMoi))
                {
                    await tepAnh!.CopyToAsync(luong);
                }
                logo = tenFile;
            }
            th.Logo = logo;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                if (fileMoi != null) System.IO.File.Delete(fileMoi);   // không lưu được thì bỏ file vừa tải lên
                return Json(new { ok = false, thongBao = "Không lưu được, vui lòng thử lại." });
            }

            int soSP = await _db.SanPhams.CountAsync(x => x.MaThuongHieu == th.MaThuongHieu);
            return Json(new { ok = true, row = Dong(th, soSP) });
        }

        // Không cho xóa khi còn sản phẩm mang thương hiệu này
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VaiTro.QuanTriVien)]   // chặn cả ở máy chủ, không chỉ ẩn nút
        public async Task<IActionResult> Xoa(string id)
        {
            var th = await _db.ThuongHieus.FindAsync(id);
            if (th == null)
                return Json(new { ok = false, thongBao = "Không tìm thấy " + id + "." });

            int soSP = await _db.SanPhams.CountAsync(x => x.MaThuongHieu == id);
            if (soSP > 0)
                return Json(new { ok = false, thongBao = "Không thể xóa " + id + ": còn " + soSP + " sản phẩm mang thương hiệu này." });

            _db.ThuongHieus.Remove(th);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Json(new { ok = false, thongBao = "Không xóa được vì dữ liệu đang được sử dụng." });
            }
            return Json(new { ok = true });
        }
    }
}