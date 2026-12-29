using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Controllers
{
    // Giỏ hàng của khách (bảng Gio_Hang: MaSP + MaKhachHang, SoLuong, NgayThem)
    [Authorize(Roles = VaiTro.KhachHang)]
    public class CartController : Controller
    {
        private readonly CuaHangVLXDContext _db;
        private readonly CuaHangDuLieu _duLieu;

        public CartController(CuaHangVLXDContext db, CuaHangDuLieu duLieu)
        {
            _db = db;
            _duLieu = duLieu;
        }

        private string MaKhach => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        // Đọc giỏ hàng của khách đang đăng nhập (dùng cả ở trang Đặt hàng)
        public static async Task<List<DongGioHangVM>> DocGioAsync(CuaHangVLXDContext db, CuaHangDuLieu duLieu, string maKhach)
        {
            var gio = await db.GioHangs.AsNoTracking().Where(g => g.MaKhachHang == maKhach)
                .OrderBy(g => g.NgayThem).ToListAsync();
            var ma = gio.Select(g => g.MaSP).ToList();
            var sp = await duLieu.SanPham().Where(s => ma.Contains(s.MaSP)).ToListAsync();
            return gio.Where(g => sp.Any(s => s.MaSP == g.MaSP))
                .Select(g => new DongGioHangVM { SP = sp.First(s => s.MaSP == g.MaSP), SoLuong = g.SoLuong ?? 1 })
                .ToList();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return View(await DocGioAsync(_db, _duLieu, MaKhach));
        }

        // Thêm sản phẩm vào giỏ: đã có thì cộng dồn số lượng, không vượt quá tồn kho
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Them(string maSP, int soLuong = 1)
        {
            var sp = await _db.SanPhams.AsNoTracking().FirstOrDefaultAsync(s => s.MaSP == maSP);
            if (sp == null)
                return Json(new { ok = false, thongBao = "Sản phẩm không còn kinh doanh." });
            if (sp.SoLuongTon <= 0)
                return Json(new { ok = false, thongBao = "\"" + sp.TenSP + "\" đã hết hàng." });
            if (soLuong < 1) soLuong = 1;

            var dong = await _db.GioHangs.FindAsync(maSP, MaKhach);
            int moi = (dong?.SoLuong ?? 0) + soLuong;
            string thongBao = "Đã thêm \"" + sp.TenSP + "\" × " + soLuong + " vào giỏ hàng.";
            if (moi > sp.SoLuongTon)
            {
                moi = sp.SoLuongTon;
                thongBao = "Giỏ hàng đã có " + moi + " " + sp.DonViTinh + " \"" + sp.TenSP + "\", bằng số lượng tồn kho hiện có.";
            }

            if (dong == null)
            {
                _db.GioHangs.Add(new GioHang { MaSP = maSP, MaKhachHang = MaKhach, SoLuong = moi, NgayThem = DateTime.Now });
            }
            else
            {
                dong.SoLuong = moi;
            }
            await _db.SaveChangesAsync();
            return Json(new { ok = true, thongBao, soMatHang = await _duLieu.SoMatHangTrongGioAsync(MaKhach) });
        }

        // Đổi số lượng một dòng (từ 1 đến số lượng tồn)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhat(string maSP, int soLuong)
        {
            var dong = await _db.GioHangs.FindAsync(maSP, MaKhach);
            var sp = await _db.SanPhams.AsNoTracking().FirstOrDefaultAsync(s => s.MaSP == maSP);
            if (sp == null)
                return Json(new { ok = false, thongBao = "Sản phẩm không còn kinh doanh." });
            soLuong = Math.Clamp(soLuong, 1, Math.Max(1, sp.SoLuongTon));
            if (dong == null)
            {
                _db.GioHangs.Add(new GioHang { MaSP = maSP, MaKhachHang = MaKhach, SoLuong = soLuong, NgayThem = DateTime.Now });
            }
            else
            {
                dong.SoLuong = soLuong;
            }
            await _db.SaveChangesAsync();
            return Json(new { ok = true, soLuong, soMatHang = await _duLieu.SoMatHangTrongGioAsync(MaKhach) });
        }

        // Xóa một dòng khỏi giỏ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Xoa(string maSP)
        {
            var dong = await _db.GioHangs.FindAsync(maSP, MaKhach);
            if (dong != null)
            {
                _db.GioHangs.Remove(dong);
                await _db.SaveChangesAsync();
            }
            return Json(new { ok = true, soMatHang = await _duLieu.SoMatHangTrongGioAsync(MaKhach) });
        }

        // Xóa toàn bộ giỏ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaTatCa()
        {
            var ds = await _db.GioHangs.Where(g => g.MaKhachHang == MaKhach).ToListAsync();
            _db.GioHangs.RemoveRange(ds);
            await _db.SaveChangesAsync();
            return Json(new { ok = true, soMatHang = 0 });
        }
    }
}
