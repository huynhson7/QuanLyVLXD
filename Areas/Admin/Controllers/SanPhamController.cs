using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    // Quản lý bảng SANPHAM. Quản trị viên: thêm, sửa, xóa. Nhân viên bán hàng: chỉ xem giá và tồn kho.
    [Area("Admin")]
    [Authorize(Roles = VaiTro.NoiBo)]
    public class SanPhamController : Controller
    {
        private readonly CuaHangVLXDContext _db;
        private readonly IWebHostEnvironment _env;

        // Ảnh tải lên lưu ở wwwroot/images/san-pham/, cột HinhAnh chỉ lưu tên file
        private static readonly string[] DuoiAnhHopLe = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long AnhToiDa = 2 * 1024 * 1024;

        public SanPhamController(CuaHangVLXDContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        private static string So(decimal v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        private static Dictionary<string, string> Dong(SanPham x)
        {
            return new Dictionary<string, string>
            {
                ["maSP"] = x.MaSP,
                ["tenSP"] = x.TenSP,
                ["maNhomSP"] = x.MaNhomSP,
                ["maThuongHieu"] = x.MaThuongHieu,
                ["donViTinh"] = x.DonViTinh,
                ["soLuongTon"] = x.SoLuongTon.ToString(),
                ["giaBan"] = So(x.GiaBan),
                ["hinhAnh"] = x.HinhAnh ?? "",
                ["moTa"] = x.MoTa ?? ""
            };
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _db.SanPhams.AsNoTracking().OrderBy(x => x.MaSP).ToListAsync();

            var vm = AdminCauHinh.SanPham();
            vm.ApiUrl = Url.Action("Index", "SanPham", new { area = "Admin" })!.TrimEnd('/');
            vm.Fields.First(f => f.Key == "maNhomSP").Options = await _db.NhomSanPhams.OrderBy(x => x.MaNhomSP)
                .Select(x => new AdminOption(x.MaNhomSP, x.TenNhomSP, "")).ToListAsync();
            vm.Fields.First(f => f.Key == "maThuongHieu").Options = await _db.ThuongHieus.OrderBy(x => x.TenThuongHieu)
                .Select(x => new AdminOption(x.MaThuongHieu, x.TenThuongHieu, "")).ToListAsync();
            vm.Rows = ds.Select(Dong).ToList();

            // Phân quyền: nhân viên chỉ xem sản phẩm, giá bán và tồn kho
            bool laQuanTri = User.IsInRole(VaiTro.QuanTriVien);
            vm.CanAdd = laQuanTri;
            vm.CanEdit = laQuanTri;
            vm.CanDelete = laQuanTri;
            return View("_AdminList", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VaiTro.QuanTriVien)]   // chặn cả ở máy chủ, không chỉ ẩn nút
        public async Task<IActionResult> Luu(string? maSP, string? tenSP, string? maNhomSP, string? maThuongHieu, string? donViTinh,
            int? soLuongTon, decimal? giaBan, string? hinhAnh, string? moTa, bool laThem, IFormFile? tepAnh)
        {
            tenSP = (tenSP ?? "").Trim();
            donViTinh = (donViTinh ?? "").Trim();
            hinhAnh = string.IsNullOrWhiteSpace(hinhAnh) ? null : hinhAnh.Trim();
            moTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();

            if (tenSP == "" || tenSP.Length > 255)
                return Json(new { ok = false, thongBao = "Vui lòng nhập tên sản phẩm (tối đa 255 ký tự)." });
            if (donViTinh == "" || donViTinh.Length > 50)
                return Json(new { ok = false, thongBao = "Vui lòng nhập đơn vị tính (tối đa 50 ký tự)." });
            if (soLuongTon == null || soLuongTon < 0)
                return Json(new { ok = false, thongBao = "Số lượng tồn phải là số nguyên từ 0 trở lên." });
            if (giaBan == null || giaBan < 0 || giaBan > 9999999999999m)
                return Json(new { ok = false, thongBao = "Giá bán phải là số từ 0 trở lên." });
            if (hinhAnh != null && (hinhAnh.Contains("..") || hinhAnh.Contains('\\')))
                return Json(new { ok = false, thongBao = "Tên tệp hình ảnh không hợp lệ." });
            if ((hinhAnh?.Length ?? 0) > 255 || (moTa?.Length ?? 0) > 255)
                return Json(new { ok = false, thongBao = "Tên tệp hình ảnh và mô tả tối đa 255 ký tự." });
            if (string.IsNullOrEmpty(maNhomSP) || !await _db.NhomSanPhams.AnyAsync(x => x.MaNhomSP == maNhomSP))
                return Json(new { ok = false, thongBao = "Vui lòng chọn nhóm sản phẩm có trong danh sách." });
            if (string.IsNullOrEmpty(maThuongHieu) || !await _db.ThuongHieus.AnyAsync(x => x.MaThuongHieu == maThuongHieu))
                return Json(new { ok = false, thongBao = "Vui lòng chọn thương hiệu có trong danh sách." });
            string duoiAnh = "";
            if (tepAnh != null && tepAnh.Length > 0)
            {
                duoiAnh = Path.GetExtension(tepAnh.FileName).ToLowerInvariant();
                if (!DuoiAnhHopLe.Contains(duoiAnh) || !(tepAnh.ContentType ?? "").StartsWith("image/"))
                    return Json(new { ok = false, thongBao = "Chỉ nhận ảnh JPG, PNG hoặc WEBP." });
                if (tepAnh.Length > AnhToiDa)
                    return Json(new { ok = false, thongBao = "Ảnh lớn hơn 2 MB, vui lòng chọn ảnh nhỏ hơn." });
            }
            if (await _db.SanPhams.AnyAsync(x => x.TenSP == tenSP && x.MaThuongHieu == maThuongHieu && x.MaSP != maSP))
                return Json(new { ok = false, thongBao = "Đã có sản phẩm \"" + tenSP + "\" của thương hiệu này." });

            SanPham? sp;
            if (laThem)
            {
                var maDaCo = await _db.SanPhams.Select(x => x.MaSP).ToListAsync();
                sp = new SanPham { MaSP = MaTuDong.Tiep(maDaCo, "SP", 4) };
                _db.SanPhams.Add(sp);
            }
            else
            {
                sp = await _db.SanPhams.FindAsync(maSP);
                if (sp == null)
                    return Json(new { ok = false, thongBao = "Không tìm thấy " + maSP + ". Có thể đã bị xóa." });
            }
            sp.TenSP = tenSP;
            sp.MaNhomSP = maNhomSP;
            sp.MaThuongHieu = maThuongHieu;
            sp.DonViTinh = donViTinh;
            sp.SoLuongTon = soLuongTon.Value;
            sp.GiaBan = giaBan.Value;
            sp.MoTa = moTa;

            // Có chọn ảnh mới: lưu file với tên theo mã sản phẩm + thời điểm (tránh trình duyệt giữ ảnh cũ)
            string? fileMoi = null;
            if (duoiAnh != "")
            {
                var tenFile = sp.MaSP.ToLowerInvariant() + "-" + DateTime.Now.ToString("yyyyMMddHHmmss") + duoiAnh;
                var thuMuc = Path.Combine(_env.WebRootPath, "images", "san-pham");
                Directory.CreateDirectory(thuMuc);
                fileMoi = Path.Combine(thuMuc, tenFile);
                await using (var luong = System.IO.File.Create(fileMoi))
                {
                    await tepAnh!.CopyToAsync(luong);
                }
                hinhAnh = tenFile;
            }
            sp.HinhAnh = hinhAnh;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                if (fileMoi != null) System.IO.File.Delete(fileMoi);   // không lưu được thì bỏ file vừa tải lên
                return Json(new { ok = false, thongBao = "Không lưu được, vui lòng thử lại." });
            }
            return Json(new { ok = true, row = Dong(sp) });
        }

        // Không cho xóa sản phẩm đã có trong đơn hàng hoặc đợt giao (giữ lịch sử bán hàng).
        // Sản phẩm chỉ nằm trong giỏ của khách thì xóa luôn các dòng giỏ đó.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VaiTro.QuanTriVien)]
        public async Task<IActionResult> Xoa(string id)
        {
            var sp = await _db.SanPhams.FindAsync(id);
            if (sp == null)
                return Json(new { ok = false, thongBao = "Không tìm thấy " + id + "." });

            int soDuAn = await _db.ChiTietDuAns.CountAsync(x => x.MaSP == id);
            if (soDuAn > 0 || await _db.ChiTietGiaoHangs.AnyAsync(x => x.MaSP == id))
                return Json(new { ok = false, thongBao = "Không thể xóa " + id + ": sản phẩm đã có trong " + soDuAn + " dự án. Có thể đặt số lượng tồn về 0 để ngừng bán." });

            _db.GioHangs.RemoveRange(_db.GioHangs.Where(x => x.MaSP == id));
            _db.SanPhams.Remove(sp);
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
