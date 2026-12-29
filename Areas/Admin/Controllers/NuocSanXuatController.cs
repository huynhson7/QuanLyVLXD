using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    // Quản lý bảng NUOCSANXUAT: xem, tìm kiếm, thêm, sửa, xóa
    [Area("Admin")]
    [Authorize(Roles = VaiTro.NoiBo)]
    public class NuocSanXuatController : Controller
    {
        private readonly CuaHangVLXDContext _db;

        public NuocSanXuatController(CuaHangVLXDContext db)
        {
            _db = db;
        }

        private static Dictionary<string, string> Dong(NuocSanXuat x, int soThuongHieu)
        {
            return new Dictionary<string, string>
            {
                ["maNuocSX"] = x.MaNuocSX,
                ["tenNuocSX"] = x.TenNuocSX,
                ["soThuongHieu"] = soThuongHieu.ToString()
            };
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _db.NuocSanXuats
                .OrderBy(x => x.MaNuocSX)
                .Select(x => new { Nuoc = x, SoTH = x.ThuongHieus.Count })
                .ToListAsync();

            var vm = AdminCauHinh.NuocSanXuat();
            vm.ApiUrl = Url.Action("Index", "NuocSanXuat", new { area = "Admin" })!.TrimEnd('/');
            vm.Rows = ds.Select(d => Dong(d.Nuoc, d.SoTH)).ToList();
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
        public async Task<IActionResult> Luu(string? maNuocSX, string? tenNuocSX, bool laThem)
        {
            tenNuocSX = (tenNuocSX ?? "").Trim();
            if (tenNuocSX == "")
                return Json(new { ok = false, thongBao = "Vui lòng nhập tên nước sản xuất." });
            if (tenNuocSX.Length > 155)
                return Json(new { ok = false, thongBao = "Tên nước quá dài." });
            if (await _db.NuocSanXuats.AnyAsync(x => x.TenNuocSX == tenNuocSX && x.MaNuocSX != maNuocSX))
                return Json(new { ok = false, thongBao = "Đã có nước sản xuất \"" + tenNuocSX + "\"." });

            NuocSanXuat? nuoc;
            if (laThem)
            {
                var maDaCo = await _db.NuocSanXuats.Select(x => x.MaNuocSX).ToListAsync();
                nuoc = new NuocSanXuat { MaNuocSX = MaTuDong.Tiep(maDaCo, "NSX") };
                _db.NuocSanXuats.Add(nuoc);
            }
            else
            {
                nuoc = await _db.NuocSanXuats.FindAsync(maNuocSX);
                if (nuoc == null)
                    return Json(new { ok = false, thongBao = "Không tìm thấy " + maNuocSX + ". Có thể đã bị xóa." });
            }
            nuoc.TenNuocSX = tenNuocSX;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Json(new { ok = false, thongBao = "Không lưu được, vui lòng thử lại." });
            }

            int soTH = await _db.ThuongHieus.CountAsync(x => x.MaNuocSX == nuoc.MaNuocSX);
            return Json(new { ok = true, row = Dong(nuoc, soTH) });
        }

        // Không cho xóa khi còn thương hiệu thuộc nước này
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VaiTro.QuanTriVien)]   // chặn cả ở máy chủ, không chỉ ẩn nút
        public async Task<IActionResult> Xoa(string id)
        {
            var nuoc = await _db.NuocSanXuats.FindAsync(id);
            if (nuoc == null)
                return Json(new { ok = false, thongBao = "Không tìm thấy " + id + "." });

            int soTH = await _db.ThuongHieus.CountAsync(x => x.MaNuocSX == id);
            if (soTH > 0)
                return Json(new { ok = false, thongBao = "Không thể xóa " + id + ": còn " + soTH + " thương hiệu thuộc nước này." });

            _db.NuocSanXuats.Remove(nuoc);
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
