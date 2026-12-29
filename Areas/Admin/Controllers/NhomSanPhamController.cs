using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    // Quản lý bảng NHOMSANPHAM: xem, tìm kiếm, thêm, sửa, xóa
    [Area("Admin")]
    [Authorize(Roles = VaiTro.NoiBo)]
    public class NhomSanPhamController : Controller
    {
        private readonly CuaHangVLXDContext _db;

        public NhomSanPhamController(CuaHangVLXDContext db)
        {
            _db = db;
        }

        // Đổi một dòng dữ liệu thành dạng cột -> giá trị cho bảng trên giao diện
        private static Dictionary<string, string> Dong(NhomSanPham x, int soSanPham)
        {
            return new Dictionary<string, string>
            {
                ["maNhomSP"] = x.MaNhomSP,
                ["tenNhomSP"] = x.TenNhomSP,
                ["thongTinChiTiet"] = x.ThongTinChiTiet ?? "",
                ["soSanPham"] = soSanPham.ToString()
            };
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _db.NhomSanPhams
                .OrderBy(x => x.MaNhomSP)
                .Select(x => new { Nhom = x, SoSP = x.SanPhams.Count })
                .ToListAsync();

            // Cấu hình cột lấy từ AdminCauHinh, dữ liệu lấy từ SQL Server
            var vm = AdminCauHinh.NhomSanPham();
            vm.ApiUrl = Url.Action("Index", "NhomSanPham", new { area = "Admin" })!.TrimEnd('/');
            vm.Rows = ds.Select(d => Dong(d.Nhom, d.SoSP)).ToList();
            // Phân quyền: nhân viên chỉ xem, không thêm/sửa/xóa
            bool laQuanTri = User.IsInRole(VaiTro.QuanTriVien);
            vm.CanAdd = laQuanTri;
            vm.CanEdit = laQuanTri;
            vm.CanDelete = laQuanTri;
            return View("_AdminList", vm);
        }

        // Thêm (laThem = true) hoặc sửa một nhóm sản phẩm
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VaiTro.QuanTriVien)]   // chặn cả ở máy chủ, không chỉ ẩn nút
        public async Task<IActionResult> Luu(string? maNhomSP, string? tenNhomSP, string? thongTinChiTiet, bool laThem)
        {
            tenNhomSP = (tenNhomSP ?? "").Trim();
            thongTinChiTiet = string.IsNullOrWhiteSpace(thongTinChiTiet) ? null : thongTinChiTiet.Trim();

            if (tenNhomSP == "")
                return Json(new { ok = false, thongBao = "Vui lòng nhập tên nhóm sản phẩm." });
            if (tenNhomSP.Length > 255 || (thongTinChiTiet?.Length ?? 0) > 1000)
                return Json(new { ok = false, thongBao = "Nội dung nhập quá dài." });
            if (await _db.NhomSanPhams.AnyAsync(x => x.TenNhomSP == tenNhomSP && x.MaNhomSP != maNhomSP))
                return Json(new { ok = false, thongBao = "Đã có nhóm sản phẩm tên \"" + tenNhomSP + "\"." });

            NhomSanPham? nhom;
            if (laThem)
            {
                // Mã do máy chủ tự sinh: NSP001, NSP002...
                var maDaCo = await _db.NhomSanPhams.Select(x => x.MaNhomSP).ToListAsync();
                nhom = new NhomSanPham { MaNhomSP = MaTuDong.Tiep(maDaCo, "NSP") };
                _db.NhomSanPhams.Add(nhom);
            }
            else
            {
                nhom = await _db.NhomSanPhams.FindAsync(maNhomSP);
                if (nhom == null)
                    return Json(new { ok = false, thongBao = "Không tìm thấy nhóm " + maNhomSP + ". Có thể đã bị xóa." });
            }
            nhom.TenNhomSP = tenNhomSP;
            nhom.ThongTinChiTiet = thongTinChiTiet;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Json(new { ok = false, thongBao = "Không lưu được, vui lòng thử lại." });
            }

            int soSP = await _db.SanPhams.CountAsync(x => x.MaNhomSP == nhom.MaNhomSP);
            return Json(new { ok = true, row = Dong(nhom, soSP) });
        }

        // Xóa một nhóm sản phẩm (không cho xóa khi còn sản phẩm thuộc nhóm)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VaiTro.QuanTriVien)]   // chặn cả ở máy chủ, không chỉ ẩn nút
        public async Task<IActionResult> Xoa(string id)
        {
            var nhom = await _db.NhomSanPhams.FindAsync(id);
            if (nhom == null)
                return Json(new { ok = false, thongBao = "Không tìm thấy nhóm " + id + "." });

            int soSP = await _db.SanPhams.CountAsync(x => x.MaNhomSP == id);
            if (soSP > 0)
                return Json(new { ok = false, thongBao = "Không thể xóa " + id + ": còn " + soSP + " sản phẩm thuộc nhóm này." });

            _db.NhomSanPhams.Remove(nhom);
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
