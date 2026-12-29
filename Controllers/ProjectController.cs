using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Controllers
{
    // Dự án của tôi: xem tiến độ các dự án trên trục thời gian, sửa thông tin hoặc hủy dự án khi còn "Mới tạo"
    [Authorize(Roles = VaiTro.KhachHang)]
    public class ProjectController : Controller
    {
        private readonly CuaHangVLXDContext _db;
        private readonly CuaHangDuLieu _duLieu;

        public ProjectController(CuaHangVLXDContext db, CuaHangDuLieu duLieu)
        {
            _db = db;
            _duLieu = duLieu;
        }

        private string MaKhach => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _duLieu.DuAnAsync(q => q.Where(d => d.MaKhachHang == MaKhach));
            return View(ds.OrderBy(d => d.NgayBatDau ?? d.NgayLap).ToList());
        }

        // Sửa thông tin dự án (chỉ khi "Mới tạo"): tên, loại, địa chỉ, ngày bắt đầu, ngày kết thúc
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sua(string maDuAn, string? tenDuAn, string? loaiDuAn, string? diaChiDuAn, DateTime? ngayBatDau, DateTime? ngayKetThuc)
        {
            var da = await _db.DuAns.FirstOrDefaultAsync(d => d.MaDuAn == maDuAn && d.MaKhachHang == MaKhach);
            if (da == null)
                return Json(new { ok = false, thongBao = "Không tìm thấy dự án " + maDuAn + "." });
            if (da.TrangThai != NghiepVu.MoiTao)
                return Json(new { ok = false, thongBao = "Dự án đã được cửa hàng xác nhận, không sửa được nữa. Vui lòng liên hệ cửa hàng." });

            tenDuAn = (tenDuAn ?? "").Trim();
            diaChiDuAn = (diaChiDuAn ?? "").Trim();
            if (tenDuAn == "" || tenDuAn.Length > 255)
                return Json(new { ok = false, thongBao = "Vui lòng nhập tên dự án (tối đa 255 ký tự)." });
            if (diaChiDuAn == "" || diaChiDuAn.Length > 255)
                return Json(new { ok = false, thongBao = "Vui lòng nhập địa chỉ công trình." });
            if (string.IsNullOrEmpty(loaiDuAn) || !NghiepVu.LoaiDuAn.Contains(loaiDuAn))
                return Json(new { ok = false, thongBao = "Vui lòng chọn loại dự án." });
            if (ngayBatDau.HasValue && ngayKetThuc.HasValue && ngayKetThuc < ngayBatDau)
                return Json(new { ok = false, thongBao = "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu." });

            da.TenDuAn = tenDuAn;
            da.LoaiDuAn = loaiDuAn;
            da.DiaChiDuAn = diaChiDuAn;
            da.NgayBatDau = ngayBatDau;
            da.NgayKetThuc = ngayKetThuc;
            await _db.SaveChangesAsync();
            return Json(new { ok = true, thongBao = "Đã lưu thông tin dự án " + maDuAn + "." });
        }
    }
}
