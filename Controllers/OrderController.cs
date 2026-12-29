using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Controllers
{
    // Đặt hàng và theo dõi đơn hàng của khách. Cửa hàng chỉ bán theo dự án: mỗi đơn hàng là một DUAN.
    [Authorize(Roles = VaiTro.KhachHang)]
    public class OrderController : Controller
    {
        private readonly CuaHangVLXDContext _db;
        private readonly CuaHangDuLieu _duLieu;

        public OrderController(CuaHangVLXDContext db, CuaHangDuLieu duLieu)
        {
            _db = db;
            _duLieu = duLieu;
        }

        private string MaKhach => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        // Các dòng vật tư sẽ đặt: "Mua ngay" (1 sản phẩm) hoặc toàn bộ giỏ hàng
        private async Task<List<DongGioHangVM>> VatTuDatAsync(string? sp, int soluong)
        {
            if (!string.IsNullOrEmpty(sp))
            {
                var s = await _duLieu.TimSanPhamAsync(sp);
                return s == null ? new List<DongGioHangVM>() : new List<DongGioHangVM> { new DongGioHangVM { SP = s, SoLuong = Math.Max(1, soluong) } };
            }
            return await CartController.DocGioAsync(_db, _duLieu, MaKhach);
        }

        // Trang Đặt hàng: khách nhập thông tin dự án (DUAN) và xác nhận các sản phẩm
        [HttpGet]
        public async Task<IActionResult> Checkout(string? sp, int soluong = 1)
        {
            var vatTu = await VatTuDatAsync(sp, soluong);
            if (vatTu.Count == 0)
            {
                TempData["Loi"] = "Giỏ hàng đang trống, hãy chọn sản phẩm trước khi đặt hàng.";
                return RedirectToAction("Index", "Cart");
            }
            ViewBag.MuaNgay = string.IsNullOrEmpty(sp) ? null : vatTu[0].SP.MaSP;
            ViewBag.Khach = await _db.KhachHangs.AsNoTracking().FirstAsync(k => k.MaKhachHang == MaKhach);
            return View(vatTu);
        }

        // Lưu đơn hàng: tạo DUAN (trạng thái "Mới tạo") + Chi_Tiet_Du_An (đơn giá = giá bán hiện tại),
        // rồi xóa các sản phẩm đã đặt khỏi giỏ. Tồn kho chưa trừ: chỉ trừ khi cửa hàng giao hàng.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(string? TenDuAn, string? LoaiDuAn, string? DiaChiDuAn,
            DateTime? NgayBatDau, DateTime? NgayKetThuc, string? MoTa, string? MaSPMuaNgay, int SoLuongMuaNgay = 1)
        {
            var vatTu = await VatTuDatAsync(MaSPMuaNgay, SoLuongMuaNgay);
            TenDuAn = (TenDuAn ?? "").Trim();
            DiaChiDuAn = (DiaChiDuAn ?? "").Trim();
            MoTa = string.IsNullOrWhiteSpace(MoTa) ? null : MoTa.Trim();

            string? loi = null;
            if (vatTu.Count == 0) loi = "Không có sản phẩm nào để đặt.";
            else if (TenDuAn == "" || TenDuAn.Length > 255) loi = "Vui lòng nhập tên dự án (tối đa 255 ký tự).";
            else if (string.IsNullOrEmpty(LoaiDuAn) || !NghiepVu.LoaiDuAn.Contains(LoaiDuAn)) loi = "Vui lòng chọn loại dự án.";
            else if (DiaChiDuAn == "" || DiaChiDuAn.Length > 255) loi = "Vui lòng nhập địa chỉ công trình.";
            else if (MoTa != null && MoTa.Length > 255) loi = "Ghi chú tối đa 255 ký tự.";
            else if (NgayBatDau.HasValue && NgayBatDau.Value.Date < DateTime.Today) loi = "Ngày bắt đầu không được trước hôm nay.";
            else if (NgayBatDau.HasValue && NgayKetThuc.HasValue && NgayKetThuc < NgayBatDau) loi = "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.";
            else
            {
                var hetHang = vatTu.FirstOrDefault(v => v.SoLuong > v.SP.SoLuongTon);
                if (hetHang != null)
                    loi = "\"" + hetHang.SP.TenSP + "\" chỉ còn " + hetHang.SP.SoLuongTon + " " + hetHang.SP.DonViTinh + " trong kho.";
            }
            if (loi != null)
            {
                TempData["Loi"] = loi;
                return RedirectToAction("Checkout", new { sp = MaSPMuaNgay, soluong = SoLuongMuaNgay });
            }

            var maDaCo = await _db.DuAns.Select(d => d.MaDuAn).ToListAsync();
            var duAn = new DuAn
            {
                MaDuAn = MaTuDong.Tiep(maDaCo, "DA"),
                MaKhachHang = MaKhach,
                TenDuAn = TenDuAn,
                LoaiDuAn = LoaiDuAn,
                DiaChiDuAn = DiaChiDuAn,
                NgayLap = DateTime.Now,
                NgayBatDau = NgayBatDau,
                NgayKetThuc = NgayKetThuc,
                TrangThai = NghiepVu.MoiTao,
                MoTa = MoTa
            };
            _db.DuAns.Add(duAn);
            foreach (var v in vatTu)
            {
                _db.ChiTietDuAns.Add(new ChiTietDuAn { MaDuAn = duAn.MaDuAn, MaSP = v.SP.MaSP, SoLuongBan = v.SoLuong, DonGiaBan = v.SP.GiaBan });
            }
            // Đặt từ giỏ thì xóa các dòng đã đặt khỏi giỏ
            if (string.IsNullOrEmpty(MaSPMuaNgay))
            {
                var ma = vatTu.Select(v => v.SP.MaSP).ToList();
                _db.GioHangs.RemoveRange(_db.GioHangs.Where(g => g.MaKhachHang == MaKhach && ma.Contains(g.MaSP)));
            }
            await _db.SaveChangesAsync();   // SaveChanges chạy trong một giao dịch: lưu đủ cả 3 bảng hoặc không lưu gì
            return RedirectToAction("Success", new { id = duAn.MaDuAn });
        }

        // Trang Đặt hàng thành công
        [HttpGet]
        public async Task<IActionResult> Success(string id)
        {
            var da = await _duLieu.TimDuAnAsync(id, MaKhach);
            if (da == null) return RedirectToAction("Index");
            return View(da);
        }

        // Trang Đơn hàng của tôi: các dự án (đơn hàng) của khách
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _duLieu.DuAnAsync(q => q.Where(d => d.MaKhachHang == MaKhach));
            return View(ds.OrderByDescending(d => d.NgayLap).ToList());
        }

        // Trang Chi tiết đơn hàng. Địa chỉ dạng /Order/Details/DA002 (chỉ xem được đơn của mình)
        [HttpGet]
        public async Task<IActionResult> Details(string? id)
        {
            ViewData["Id"] = (id ?? "").ToUpperInvariant();
            return View(await _duLieu.TimDuAnAsync(id ?? "", MaKhach));
        }

        // Khách hủy đơn: chỉ được hủy khi đơn còn "Mới tạo" (cửa hàng chưa xác nhận)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Huy(string id)
        {
            var da = await _db.DuAns.FirstOrDefaultAsync(d => d.MaDuAn == id && d.MaKhachHang == MaKhach);
            if (da == null)
                return Json(new { ok = false, thongBao = "Không tìm thấy dự án " + id + "." });
            if (da.TrangThai != NghiepVu.MoiTao)
                return Json(new { ok = false, thongBao = "Dự án đã được cửa hàng xác nhận nên không tự hủy được. Vui lòng liên hệ cửa hàng." });
            da.TrangThai = NghiepVu.DaHuy;
            da.MoTa = Cat(((da.MoTa ?? "") + " Khách hủy ngày " + DateTime.Now.ToString("dd/MM/yyyy") + ".").Trim(), 255);
            await _db.SaveChangesAsync();
            return Json(new { ok = true, thongBao = "Đã hủy dự án " + id + "." });
        }

        private static string Cat(string s, int max) => s.Length <= max ? s : s.Substring(0, max);
    }
}
