using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    // Ghi nhận các lần thanh toán của dự án (THANHTOAN, một dự án trả nhiều lần).
    // Chỉ ghi nhận trạng thái thanh toán, không kết nối cổng thanh toán.
    // Quản trị viên: thêm, sửa, xóa. Nhân viên bán hàng: chỉ ghi nhận khoản thu mới.
    [Area("Admin")]
    [Authorize(Roles = VaiTro.NoiBo)]
    public class ThanhToanController : Controller
    {
        private readonly CuaHangVLXDContext _db;

        public ThanhToanController(CuaHangVLXDContext db)
        {
            _db = db;
        }

        private static Dictionary<string, string> Dong(ThanhToan t)
        {
            return new Dictionary<string, string>
            {
                ["maThanhToan"] = t.MaThanhToan,
                ["maDuAn"] = t.MaDuAn,
                ["phuongThuc"] = t.PhuongThuc,
                ["soTien"] = t.SoTien.ToString("0.##", CultureInfo.InvariantCulture),
                ["ngayThanhToan"] = t.NgayThanhToan.ToString("yyyy-MM-dd"),
                ["trangThai"] = t.TrangThai ?? NghiepVu.DaThanhToan
            };
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _db.ThanhToans.AsNoTracking().OrderByDescending(t => t.NgayThanhToan).ThenByDescending(t => t.MaThanhToan).ToListAsync();

            var vm = AdminCauHinh.ThanhToan();
            vm.ApiUrl = Url.Action("Index", "ThanhToan", new { area = "Admin" })!.TrimEnd('/');

            // Dự án kèm giá trị và số tiền còn phải thu, để người nhập dễ đối chiếu
            var duAn = await _db.DuAns.AsNoTracking().OrderByDescending(d => d.MaDuAn).Select(d => new
            {
                d.MaDuAn,
                d.TenDuAn,
                d.TrangThai,
                Tong = d.ChiTietDuAns.Sum(c => (c.SoLuongBan ?? 0) * (c.DonGiaBan ?? 0)),
                DaThu = d.ThanhToans.Where(t => t.TrangThai == NghiepVu.DaThanhToan).Sum(t => t.SoTien)
            }).ToListAsync();
            vm.Fields.First(f => f.Key == "maDuAn").Options = duAn
                .Where(d => (d.TrangThai != NghiepVu.MoiTao && d.TrangThai != NghiepVu.DaHuy) || ds.Any(t => t.MaDuAn == d.MaDuAn))
                .Select(d => new AdminOption(d.MaDuAn, d.MaDuAn + " - " + d.TenDuAn + " (còn " + DinhDang.Tien(Math.Max(0, d.Tong - d.DaThu)) + ")", ""))
                .ToList();

            vm.Rows = ds.Select(Dong).ToList();
            bool laQuanTri = User.IsInRole(VaiTro.QuanTriVien);
            vm.CanAdd = true;
            vm.CanEdit = laQuanTri;     // nhân viên chỉ ghi nhận khoản thu mới, không sửa/xóa khoản đã ghi
            vm.CanDelete = laQuanTri;
            return View("_AdminList", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Luu(string? maThanhToan, string? maDuAn, string? phuongThuc, decimal? soTien,
            DateTime? ngayThanhToan, string? trangThai, bool laThem)
        {
            if (!laThem && !User.IsInRole(VaiTro.QuanTriVien))
                return Loi("Nhân viên chỉ được ghi nhận khoản thu mới.");
            if (phuongThuc != "Tiền mặt" && phuongThuc != "Chuyển khoản")
                return Loi("Vui lòng chọn phương thức thanh toán.");
            if (trangThai != NghiepVu.DaThanhToan && trangThai != NghiepVu.ChuaThanhToan)
                return Loi("Vui lòng chọn trạng thái.");
            if (soTien == null || soTien <= 0 || soTien > 9999999999999m)
                return Loi("Số tiền phải lớn hơn 0.");
            if (ngayThanhToan == null)
                return Loi("Vui lòng nhập ngày thanh toán.");
            // Khoản đã thu thì ngày thu không thể ở tương lai (khoản chưa thu được ghi ngày dự kiến)
            if (trangThai == NghiepVu.DaThanhToan && ngayThanhToan.Value.Date > DateTime.Today)
                return Loi("Khoản đã thanh toán không thể có ngày sau hôm nay (" + DateTime.Today.ToString("dd/MM/yyyy") + ").");

            ThanhToan? tt;
            if (laThem)
            {
                var maDaCo = await _db.ThanhToans.Select(x => x.MaThanhToan).ToListAsync();
                tt = new ThanhToan { MaThanhToan = MaTuDong.Tiep(maDaCo, "TT") };
                _db.ThanhToans.Add(tt);
            }
            else
            {
                tt = await _db.ThanhToans.FindAsync(maThanhToan);
                if (tt == null)
                    return Loi("Không tìm thấy khoản thanh toán " + maThanhToan + ".");
            }

            var da = await _db.DuAns.AsNoTracking().FirstOrDefaultAsync(d => d.MaDuAn == maDuAn);
            if (da == null)
                return Loi("Vui lòng chọn dự án.");
            if (da.TrangThai == NghiepVu.MoiTao || da.TrangThai == NghiepVu.DaHuy)
                return Loi("Chỉ ghi nhận thanh toán cho dự án đã xác nhận (dự án " + da.MaDuAn + " đang \"" + da.TrangThai + "\").");
            if (ngayThanhToan.Value.Date < da.NgayLap.Date)
                return Loi("Ngày thanh toán không được trước ngày lập dự án (" + da.NgayLap.ToString("dd/MM/yyyy") + ").");

            // Tổng các khoản (kể cả khoản này) không vượt giá trị dự án
            decimal tong = await _db.ChiTietDuAns.Where(c => c.MaDuAn == da.MaDuAn).SumAsync(c => (c.SoLuongBan ?? 0) * (c.DonGiaBan ?? 0));
            decimal khac = await _db.ThanhToans.Where(t => t.MaDuAn == da.MaDuAn && t.MaThanhToan != tt.MaThanhToan).SumAsync(t => t.SoTien);
            if (khac + soTien.Value > tong)
                return Loi("Số tiền vượt giá trị dự án. Dự án " + da.MaDuAn + " chỉ còn " + DinhDang.Tien(Math.Max(0, tong - khac)) + " chưa ghi nhận.");

            tt.MaDuAn = da.MaDuAn;
            tt.PhuongThuc = phuongThuc;
            tt.SoTien = soTien.Value;
            tt.NgayThanhToan = ngayThanhToan.Value;
            tt.TrangThai = trangThai;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Loi("Không lưu được, vui lòng thử lại.");
            }
            return Json(new { ok = true, row = Dong(tt) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VaiTro.QuanTriVien)]
        public async Task<IActionResult> Xoa(string id)
        {
            var tt = await _db.ThanhToans.FindAsync(id);
            if (tt == null)
                return Loi("Không tìm thấy khoản thanh toán " + id + ".");
            _db.ThanhToans.Remove(tt);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        private JsonResult Loi(string thongBao) => Json(new { ok = false, thongBao });
    }
}
