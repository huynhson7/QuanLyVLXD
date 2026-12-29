using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    // Quản lý các đợt giao hàng (GIAOHANG + Chi_Tiet_Giao_Hang).
    // Khi một đợt chuyển sang "Đã giao": trừ tồn kho trong cùng một giao dịch, ghi ngày giao thực tế,
    // rồi cập nhật trạng thái dự án (Đang giao / Hoàn thành). Đợt đã giao không sửa, không xóa được.
    // Quản trị viên: thêm, sửa, xóa đợt chưa giao. Nhân viên bán hàng: thêm, sửa (không xóa).
    [Area("Admin")]
    [Authorize(Roles = VaiTro.NoiBo)]
    public class GiaoHangController : Controller
    {
        private readonly CuaHangVLXDContext _db;

        public GiaoHangController(CuaHangVLXDContext db)
        {
            _db = db;
        }

        private static string Ngay(DateTime? d) => d?.ToString("yyyy-MM-dd") ?? "";

        private static Dictionary<string, string> Dong(GiaoHang g)
        {
            bool daGiao = g.TrangThaiGiaoHang == NghiepVu.DaGiao;
            return new Dictionary<string, string>
            {
                ["maGiaoHang"] = g.MaGiaoHang,
                ["maDuAn"] = g.MaDuAn,
                ["ngayGiaoDuKien"] = Ngay(g.NgayGiaoDuKien),
                ["ngayGiaoThucTe"] = Ngay(g.NgayGiaoThucTe),
                ["chiTiet"] = NghiepVuDonHang.GhiDanhSach(g.ChiTietGiaoHangs.OrderBy(c => c.MaSP).Select(c => (c.MaSP, c.SoLuongGiao ?? 0))),
                ["soMatHang"] = g.ChiTietGiaoHangs.Count.ToString(),
                ["trangThaiGiaoHang"] = g.TrangThaiGiaoHang,
                ["_khoa"] = daGiao ? "1" : "",
                ["_khoaChiTiet"] = daGiao ? "1" : ""
            };
        }

        // Số lượng còn phải lên lịch giao của từng sản phẩm = số lượng đặt - tổng các đợt giao khác của dự án
        private async Task<Dictionary<string, int>> ConPhaiGiaoAsync(string maDuAn, string? boQuaMaGiaoHang)
        {
            var dat = await _db.ChiTietDuAns.AsNoTracking().Where(c => c.MaDuAn == maDuAn)
                .ToDictionaryAsync(c => c.MaSP, c => c.SoLuongBan ?? 0);
            var daLich = await _db.ChiTietGiaoHangs.AsNoTracking()
                .Where(c => c.GiaoHang!.MaDuAn == maDuAn && c.MaGiaoHang != boQuaMaGiaoHang)
                .GroupBy(c => c.MaSP).Select(g => new { g.Key, SL = g.Sum(c => c.SoLuongGiao ?? 0) })
                .ToDictionaryAsync(x => x.Key, x => x.SL);
            return dat.ToDictionary(x => x.Key, x => x.Value - daLich.GetValueOrDefault(x.Key));
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _db.GiaoHangs.AsNoTracking().Include(g => g.ChiTietGiaoHangs)
                .OrderByDescending(g => g.NgayGiaoDuKien).ThenByDescending(g => g.MaGiaoHang).ToListAsync();

            var vm = AdminCauHinh.GiaoHang();
            vm.ApiUrl = Url.Action("Index", "GiaoHang", new { area = "Admin" })!.TrimEnd('/');

            // Dự án: chỉ dự án đã xác nhận / đang giao mới lập đợt giao được; dự án khác vẫn có trong danh sách để hiện tên
            var duAn = await _db.DuAns.AsNoTracking().OrderByDescending(d => d.MaDuAn)
                .Select(d => new { d.MaDuAn, d.TenDuAn, d.TrangThai }).ToListAsync();
            vm.Fields.First(f => f.Key == "maDuAn").Options = duAn
                .Where(d => d.TrangThai == NghiepVu.DaXacNhan || d.TrangThai == NghiepVu.DangGiao || ds.Any(g => g.MaDuAn == d.MaDuAn))
                .Select(d => new AdminOption(d.MaDuAn, d.MaDuAn + " - " + d.TenDuAn +
                    (d.TrangThai == NghiepVu.DaXacNhan || d.TrangThai == NghiepVu.DangGiao ? "" : " (" + d.TrangThai.ToLower() + ")"), ""))
                .ToList();

            var dongVatTu = vm.Fields.First(f => f.Key == "chiTiet");
            dongVatTu.LinkKey = "maDuAn";
            dongVatTu.Options = await _db.SanPhams.OrderBy(x => x.MaSP)
                .Select(x => new AdminOption(x.MaSP, x.MaSP + " · " + x.TenSP + " (" + x.DonViTinh + ", tồn " + x.SoLuongTon + ")", "")).ToListAsync();

            // Gợi ý hàng còn phải giao của từng dự án đang thực hiện (tự điền khi chọn dự án)
            foreach (var d in duAn.Where(d => d.TrangThai == NghiepVu.DaXacNhan || d.TrangThai == NghiepVu.DangGiao))
            {
                vm.GoiY[d.MaDuAn] = (await ConPhaiGiaoAsync(d.MaDuAn, null)).Where(x => x.Value > 0).ToDictionary(x => x.Key, x => x.Value);
            }

            vm.Rows = ds.Select(Dong).ToList();
            vm.CanAdd = true;
            vm.CanEdit = true;
            vm.CanDelete = User.IsInRole(VaiTro.QuanTriVien);   // nhân viên không xóa đợt giao
            return View("_AdminList", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Luu(string? maGiaoHang, string? maDuAn, DateTime? ngayGiaoDuKien, DateTime? ngayGiaoThucTe,
            string? chiTiet, string? trangThaiGiaoHang, bool laThem)
        {
            if (string.IsNullOrEmpty(trangThaiGiaoHang) || !NghiepVu.TrangThaiGiaoHang.Contains(trangThaiGiaoHang))
                return Loi("Vui lòng chọn trạng thái giao hàng.");
            if (ngayGiaoDuKien == null)
                return Loi("Vui lòng nhập ngày giao dự kiến.");

            GiaoHang? gh;
            if (laThem)
            {
                gh = new GiaoHang();
            }
            else
            {
                gh = await _db.GiaoHangs.Include(g => g.ChiTietGiaoHangs).FirstOrDefaultAsync(g => g.MaGiaoHang == maGiaoHang);
                if (gh == null)
                    return Loi("Không tìm thấy đợt giao " + maGiaoHang + ".");
                if (gh.TrangThaiGiaoHang == NghiepVu.DaGiao)
                    return Loi("Đợt " + gh.MaGiaoHang + " đã giao và đã trừ tồn kho, không sửa được.");
                maDuAn = gh.MaDuAn;   // không đổi dự án của đợt giao đã lập
            }

            var da = await _db.DuAns.AsNoTracking().FirstOrDefaultAsync(d => d.MaDuAn == maDuAn);
            if (da == null)
                return Loi("Vui lòng chọn dự án.");
            if (da.TrangThai != NghiepVu.DaXacNhan && da.TrangThai != NghiepVu.DangGiao)
                return Loi("Chỉ lập đợt giao cho dự án đã xác nhận hoặc đang giao (dự án " + da.MaDuAn + " đang \"" + da.TrangThai + "\").");
            if (ngayGiaoDuKien.Value.Date < da.NgayLap.Date)
                return Loi("Ngày giao dự kiến không được trước ngày lập dự án (" + da.NgayLap.ToString("dd/MM/yyyy") + ").");

            // Hàng giao đợt này: phải thuộc dự án và không vượt số lượng còn phải giao
            var hang = NghiepVuDonHang.DocDanhSach(chiTiet);
            if (hang == null || hang.Count == 0)
                return Loi("Vui lòng chọn hàng giao (số lượng từ 1, mỗi sản phẩm chọn một lần).");
            var conLai = await ConPhaiGiaoAsync(da.MaDuAn, laThem ? null : gh.MaGiaoHang);
            foreach (var h in hang)
            {
                if (!conLai.ContainsKey(h.Key))
                    return Loi("Sản phẩm " + h.Key + " không có trong dự án " + da.MaDuAn + ".");
                if (h.Value > conLai[h.Key])
                    return Loi("Sản phẩm " + h.Key + " chỉ còn " + Math.Max(0, conLai[h.Key]) + " chưa lên lịch giao.");
            }

            // Ngày giao thực tế chỉ có khi đã giao
            bool daGiao = trangThaiGiaoHang == NghiepVu.DaGiao;
            if (daGiao)
            {
                ngayGiaoThucTe ??= DateTime.Today;
                if (ngayGiaoThucTe.Value.Date > DateTime.Today)
                    return Loi("Ngày giao thực tế không được sau hôm nay.");
                if (ngayGiaoThucTe.Value.Date < da.NgayLap.Date)
                    return Loi("Ngày giao thực tế không được trước ngày lập dự án.");
            }
            else
            {
                ngayGiaoThucTe = null;
            }

            // Lưu trong một giao dịch: đợt giao + chi tiết + trừ tồn kho + trạng thái dự án
            await using var giaoDich = await _db.Database.BeginTransactionAsync();
            if (laThem)
            {
                var maDaCo = await _db.GiaoHangs.Select(x => x.MaGiaoHang).ToListAsync();
                gh.MaGiaoHang = MaTuDong.Tiep(maDaCo, "GH");
                gh.MaDuAn = da.MaDuAn;
                _db.GiaoHangs.Add(gh);
            }
            else
            {
                _db.ChiTietGiaoHangs.RemoveRange(gh.ChiTietGiaoHangs);
            }
            gh.NgayGiaoDuKien = ngayGiaoDuKien.Value;
            gh.NgayGiaoThucTe = ngayGiaoThucTe;
            gh.TrangThaiGiaoHang = trangThaiGiaoHang;
            await _db.SaveChangesAsync();
            foreach (var h in hang)
            {
                _db.ChiTietGiaoHangs.Add(new ChiTietGiaoHang { MaGiaoHang = gh.MaGiaoHang, MaSP = h.Key, SoLuongGiao = h.Value });
            }
            await _db.SaveChangesAsync();

            if (daGiao)
            {
                // Trừ tồn kho: câu UPDATE có điều kiện SoLuongTon >= số giao nên không bao giờ âm kho,
                // kể cả khi hai người cùng giao một lúc
                foreach (var h in hang)
                {
                    int soDong = await _db.SanPhams
                        .Where(s => s.MaSP == h.Key && s.SoLuongTon >= h.Value)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.SoLuongTon, x => x.SoLuongTon - h.Value));
                    if (soDong == 0)
                    {
                        await giaoDich.RollbackAsync();
                        var sp = await _db.SanPhams.AsNoTracking().FirstAsync(s => s.MaSP == h.Key);
                        return Loi("Không đủ tồn kho để giao " + sp.TenSP + ": cần " + h.Value + ", còn " + sp.SoLuongTon + " " + sp.DonViTinh + ".");
                    }
                }
            }
            await NghiepVuDonHang.CapNhatTrangThaiDuAnAsync(_db, da.MaDuAn);
            await giaoDich.CommitAsync();

            var moi = await _db.GiaoHangs.AsNoTracking().Include(g => g.ChiTietGiaoHangs).FirstAsync(g => g.MaGiaoHang == gh.MaGiaoHang);
            return Json(new { ok = true, row = Dong(moi) });
        }

        // Xóa đợt giao chưa giao (chỉ quản trị viên)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VaiTro.QuanTriVien)]
        public async Task<IActionResult> Xoa(string id)
        {
            var gh = await _db.GiaoHangs.Include(g => g.ChiTietGiaoHangs).FirstOrDefaultAsync(g => g.MaGiaoHang == id);
            if (gh == null)
                return Loi("Không tìm thấy đợt giao " + id + ".");
            if (gh.TrangThaiGiaoHang == NghiepVu.DaGiao)
                return Loi("Đợt " + id + " đã giao và đã trừ tồn kho, không xóa được.");

            await using var giaoDich = await _db.Database.BeginTransactionAsync();
            _db.ChiTietGiaoHangs.RemoveRange(gh.ChiTietGiaoHangs);
            _db.GiaoHangs.Remove(gh);
            await _db.SaveChangesAsync();
            await NghiepVuDonHang.CapNhatTrangThaiDuAnAsync(_db, gh.MaDuAn);
            await giaoDich.CommitAsync();
            return Json(new { ok = true });
        }

        private JsonResult Loi(string thongBao) => Json(new { ok = false, thongBao });
    }
}
