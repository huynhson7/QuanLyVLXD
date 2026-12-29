using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Controllers
{
    public class ProductController : Controller
    {
        private readonly CuaHangDuLieu _duLieu;

        public ProductController(CuaHangDuLieu duLieu)
        {
            _duLieu = duLieu;
        }

        // Trang Danh sách sản phẩm: lọc theo nhóm, thương hiệu, nước sản xuất, khoảng giá, từ khóa và sắp xếp (truy vấn SQL)
        [HttpGet]
        public async Task<IActionResult> Index(string? nhom, List<string>? thuonghieu, List<string>? nuoc, string? gia, string? sapxep, string? tukhoa)
        {
            var thChon = (thuonghieu ?? new()).Where(x => !string.IsNullOrEmpty(x)).ToList();
            var nuocChon = (nuoc ?? new()).Where(x => !string.IsNullOrEmpty(x)).ToList();
            tukhoa = (tukhoa ?? "").Trim();

            var q = _duLieu.SanPham();
            if (!string.IsNullOrEmpty(nhom)) q = q.Where(s => s.TenNhomSP == nhom);
            if (thChon.Count > 0) q = q.Where(s => thChon.Contains(s.TenThuongHieu));
            if (nuocChon.Count > 0) q = q.Where(s => nuocChon.Contains(s.TenNuocSX));
            var kg = KhoangGia.DanhSach.FirstOrDefault(k => k.Ma == gia);
            if (kg != null)
            {
                q = q.Where(s => s.GiaBan >= kg.Tu);
                if (kg.Den != decimal.MaxValue) q = q.Where(s => s.GiaBan < kg.Den);
            }
            if (tukhoa != "") q = q.Where(s => s.TenSP.Contains(tukhoa) || s.MaSP.Contains(tukhoa));
            q = sapxep switch
            {
                "gia-tang" => q.OrderBy(s => s.GiaBan),
                "gia-giam" => q.OrderByDescending(s => s.GiaBan),
                "ten" => q.OrderBy(s => s.TenSP),
                "ton" => q.OrderBy(s => s.SoLuongTon),
                _ => q.OrderBy(s => s.MaSP)
            };

            ViewBag.NhomList = await _duLieu.NhomSanPhamAsync();
            ViewBag.ThList = await _duLieu.ThuongHieuAsync();
            ViewBag.NuocList = await _duLieu.NuocSanXuatAsync();
            return View(await q.ToListAsync());
        }

        // Trang Chi tiết sản phẩm. Địa chỉ dạng /Product/Details/SP0003
        [HttpGet]
        public async Task<IActionResult> Details(string? id)
        {
            var ma = (id ?? "").ToUpperInvariant();
            var sp = await _duLieu.TimSanPhamAsync(ma);
            ViewData["Id"] = ma;
            if (sp != null)
            {
                var nhom = await _duLieu.NhomSanPhamAsync();
                ViewBag.Nhom = nhom.FirstOrDefault(n => n.MaNhomSP == sp.MaNhomSP);
                // Sản phẩm liên quan: ưu tiên cùng nhóm
                ViewBag.LienQuan = await _duLieu.SanPham()
                    .Where(x => x.MaSP != sp.MaSP)
                    .OrderBy(x => x.MaNhomSP == sp.MaNhomSP ? 0 : 1).ThenBy(x => x.MaSP)
                    .Take(4).ToListAsync();
            }
            return View(sp);
        }
    }
}
