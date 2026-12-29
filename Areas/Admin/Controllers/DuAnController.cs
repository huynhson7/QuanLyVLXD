using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    // Quản lý dự án / đơn hàng (DUAN + Chi_Tiet_Du_An).
    // Quản trị viên và nhân viên: lập đơn tại quầy, xác nhận (kiểm tra tồn kho), phân công, cập nhật, hủy. Không xóa dự án.
    [Area("Admin")]
    [Authorize(Roles = VaiTro.NoiBo)]
    public class DuAnController : Controller
    {
        private readonly CuaHangVLXDContext _db;
        private readonly CuaHangDuLieu _duLieu;

        public DuAnController(CuaHangVLXDContext db, CuaHangDuLieu duLieu)
        {
            _db = db;
            _duLieu = duLieu;
        }

        private static string Ngay(DateTime? d) => d?.ToString("yyyy-MM-dd") ?? "";
        private static string So(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        private static Dictionary<string, string> Dong(DuAnVM d)
        {
            bool khoa = d.TrangThai == NghiepVu.HoanThanh || d.TrangThai == NghiepVu.DaHuy;
            return new Dictionary<string, string>
            {
                ["maDuAn"] = d.MaDuAn,
                ["tenDuAn"] = d.TenDuAn,
                ["maKhachHang"] = d.MaKhachHang,
                ["maNhanVien"] = d.MaNhanVien ?? "",
                ["loaiDuAn"] = d.LoaiDuAn,
                ["ngayLap"] = Ngay(d.NgayLap),
                ["diaChiDuAn"] = d.DiaChiDuAn,
                ["ngayBatDau"] = Ngay(d.NgayBatDau),
                ["ngayKetThuc"] = Ngay(d.NgayKetThuc),
                ["chiTiet"] = NghiepVuDonHang.GhiDanhSach(d.ChiTiet.Select(c => (c.MaSP, c.SoLuongBan))),
                ["tongTien"] = So(d.TongTien),
                ["daThu"] = So(d.DaThanhToan),
                ["trangThai"] = d.TrangThai,
                ["moTa"] = d.MoTa,
                ["_khoa"] = khoa ? "1" : "",
                ["_khoaChiTiet"] = d.TrangThai == NghiepVu.MoiTao ? "" : "1"   // chỉ sửa vật tư khi chưa xác nhận
            };
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ds = await _duLieu.DuAnAsync();
            var vm = AdminCauHinh.DuAn();
            vm.ApiUrl = Url.Action("Index", "DuAn", new { area = "Admin" })!.TrimEnd('/');

            vm.Fields.First(f => f.Key == "maKhachHang").Options = await _db.KhachHangs.OrderBy(x => x.HoVaTen)
                .Select(x => new AdminOption(x.MaKhachHang, x.HoVaTen + " (" + x.MaKhachHang + ")", "")).ToListAsync();
            var nv = new List<AdminOption> { new AdminOption("", "Chưa phân công") };
            nv.AddRange(await _db.NhanViens.Where(x => x.TrangThai != "Đã nghỉ việc").OrderBy(x => x.TenNhanVien)
                .Select(x => new AdminOption(x.MaNhanVien, x.TenNhanVien + " (" + x.MaNhanVien + ")", "")).ToListAsync());
            vm.Fields.First(f => f.Key == "maNhanVien").Options = nv;
            vm.Fields.First(f => f.Key == "chiTiet").Options = await _db.SanPhams.OrderBy(x => x.MaSP)
                .Select(x => new AdminOption(x.MaSP, x.MaSP + " · " + x.TenSP + " (" + x.DonViTinh + ", tồn " + x.SoLuongTon + ")", "")).ToListAsync();

            vm.Rows = ds.OrderByDescending(d => d.NgayLap).Select(Dong).ToList();
            vm.CanAdd = true;
            vm.CanEdit = true;
            vm.CanDelete = false;   // không xóa dự án, chỉ chuyển "Đã hủy"
            return View("_AdminList", vm);
        }

        // Thêm (lập đơn tại quầy) hoặc sửa một dự án
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Luu(string? maDuAn, string? tenDuAn, string? maKhachHang, string? maNhanVien, string? loaiDuAn,
            string? diaChiDuAn, DateTime? ngayBatDau, DateTime? ngayKetThuc, string? chiTiet, string? trangThai, string? moTa, bool laThem)
        {
            tenDuAn = (tenDuAn ?? "").Trim();
            diaChiDuAn = (diaChiDuAn ?? "").Trim();
            moTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
            maNhanVien = string.IsNullOrWhiteSpace(maNhanVien) ? null : maNhanVien;
            var maDangNhap = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // ----- Kiểm tra dữ liệu chung -----
            if (tenDuAn == "" || tenDuAn.Length > 255)
                return Loi("Vui lòng nhập tên dự án (tối đa 255 ký tự).");
            if (diaChiDuAn == "" || diaChiDuAn.Length > 255)
                return Loi("Vui lòng nhập địa chỉ dự án (tối đa 255 ký tự).");
            if ((moTa?.Length ?? 0) > 255)
                return Loi("Ghi chú tối đa 255 ký tự.");
            if (string.IsNullOrEmpty(loaiDuAn) || !NghiepVu.LoaiDuAn.Contains(loaiDuAn))
                return Loi("Vui lòng chọn loại dự án.");
            if (ngayBatDau.HasValue && ngayKetThuc.HasValue && ngayKetThuc < ngayBatDau)
                return Loi("Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.");
            if (string.IsNullOrEmpty(trangThai) || !NghiepVu.TrangThaiDuAn.Contains(trangThai))
                return Loi("Vui lòng chọn trạng thái.");
            if (maNhanVien != null && !await _db.NhanViens.AnyAsync(x => x.MaNhanVien == maNhanVien && x.TrangThai != "Đã nghỉ việc"))
                return Loi("Nhân viên phụ trách không hợp lệ hoặc đã nghỉ việc.");

            var vatTu = NghiepVuDonHang.DocDanhSach(chiTiet);
            if (vatTu == null)
                return Loi("Danh sách vật tư không hợp lệ (số lượng từ 1, mỗi sản phẩm chọn một lần).");
            var maVatTu = vatTu.Keys.ToList();
            var sanPham = await _db.SanPhams.AsNoTracking().Where(s => maVatTu.Contains(s.MaSP)).ToDictionaryAsync(s => s.MaSP);

            DuAn? da;
            if (laThem)
            {
                // ----- Lập đơn mới tại quầy -----
                if (trangThai != NghiepVu.MoiTao && trangThai != NghiepVu.DaXacNhan)
                    return Loi("Đơn mới chỉ chọn trạng thái \"Mới tạo\" hoặc \"Đã xác nhận\".");
                if (string.IsNullOrEmpty(maKhachHang) || !await _db.KhachHangs.AnyAsync(x => x.MaKhachHang == maKhachHang && x.TrangThai != NghiepVu.DaKhoa))
                    return Loi("Vui lòng chọn chủ đầu tư (tài khoản không bị khóa).");
                if (vatTu.Count == 0)
                    return Loi("Vui lòng chọn ít nhất một sản phẩm.");
                if (sanPham.Count != vatTu.Count)
                    return Loi("Có sản phẩm không còn kinh doanh, vui lòng tải lại trang.");
                if (trangThai == NghiepVu.DaXacNhan)
                {
                    var thieu = await NghiepVuDonHang.KiemTraTonKhoAsync(_db, vatTu.Select(v => (v.Key, v.Value)));
                    if (thieu != null) return Loi(thieu);
                }

                var maDaCo = await _db.DuAns.Select(x => x.MaDuAn).ToListAsync();
                da = new DuAn
                {
                    MaDuAn = MaTuDong.Tiep(maDaCo, "DA"),
                    MaKhachHang = maKhachHang,
                    MaNhanVien = maNhanVien ?? maDangNhap,   // người lập đơn tại quầy phụ trách luôn nếu chưa chọn
                    NgayLap = DateTime.Now,
                    TrangThai = trangThai
                };
                _db.DuAns.Add(da);
                foreach (var v in vatTu)
                {
                    _db.ChiTietDuAns.Add(new ChiTietDuAn { MaDuAn = da.MaDuAn, MaSP = v.Key, SoLuongBan = v.Value, DonGiaBan = sanPham[v.Key].GiaBan });
                }
            }
            else
            {
                // ----- Sửa dự án -----
                da = await _db.DuAns.Include(d => d.ChiTietDuAns).Include(d => d.GiaoHangs).ThenInclude(g => g.ChiTietGiaoHangs)
                    .Include(d => d.ThanhToans).FirstOrDefaultAsync(d => d.MaDuAn == maDuAn);
                if (da == null)
                    return Loi("Không tìm thấy dự án " + maDuAn + ".");
                if (da.TrangThai == NghiepVu.HoanThanh || da.TrangThai == NghiepVu.DaHuy)
                    return Loi("Dự án " + da.TrangThai.ToLower() + ", không sửa được nữa.");
                if (string.IsNullOrEmpty(maKhachHang) || !await _db.KhachHangs.AnyAsync(x => x.MaKhachHang == maKhachHang))
                    return Loi("Vui lòng chọn chủ đầu tư.");
                if (maKhachHang != da.MaKhachHang && da.TrangThai != NghiepVu.MoiTao)
                    return Loi("Chỉ đổi chủ đầu tư khi dự án còn \"Mới tạo\".");

                // Vật tư chỉ sửa được khi chưa xác nhận; giữ đơn giá đã chốt của sản phẩm cũ, sản phẩm mới lấy giá hiện tại
                if (da.TrangThai == NghiepVu.MoiTao)
                {
                    if (vatTu.Count == 0)
                        return Loi("Vui lòng chọn ít nhất một sản phẩm.");
                    if (sanPham.Count != vatTu.Count)
                        return Loi("Có sản phẩm không còn kinh doanh, vui lòng tải lại trang.");
                    foreach (var cu in da.ChiTietDuAns.ToList())
                    {
                        if (!vatTu.ContainsKey(cu.MaSP)) _db.ChiTietDuAns.Remove(cu);
                    }
                    foreach (var v in vatTu)
                    {
                        var cu = da.ChiTietDuAns.FirstOrDefault(c => c.MaSP == v.Key);
                        if (cu != null) cu.SoLuongBan = v.Value;
                        else _db.ChiTietDuAns.Add(new ChiTietDuAn { MaDuAn = da.MaDuAn, MaSP = v.Key, SoLuongBan = v.Value, DonGiaBan = sanPham[v.Key].GiaBan });
                    }
                }

                // Chuyển trạng thái
                if (trangThai != da.TrangThai)
                {
                    if (trangThai == NghiepVu.DangGiao || trangThai == NghiepVu.HoanThanh)
                        return Loi("Trạng thái \"" + trangThai + "\" tự cập nhật theo các đợt giao hàng, không chọn tay.");
                    if (trangThai == NghiepVu.MoiTao && (da.TrangThai != NghiepVu.DaXacNhan || da.GiaoHangs.Count > 0))
                        return Loi("Chỉ đưa về \"Mới tạo\" khi dự án đã xác nhận nhưng chưa lập đợt giao nào.");
                    if (trangThai == NghiepVu.DaXacNhan)
                    {
                        if (da.TrangThai != NghiepVu.MoiTao)
                            return Loi("Dự án đang giao hàng, trạng thái tự cập nhật theo giao hàng.");
                        var thieu = await NghiepVuDonHang.KiemTraTonKhoAsync(_db, vatTu.Select(v => (v.Key, v.Value)));
                        if (thieu != null) return Loi(thieu);
                        maNhanVien ??= maDangNhap;   // người xác nhận phụ trách nếu chưa phân công
                    }
                    if (trangThai == NghiepVu.DaHuy)
                    {
                        if (da.GiaoHangs.Any(g => g.TrangThaiGiaoHang != NghiepVu.ChoGiao))
                            return Loi("Không hủy được: dự án đã có đợt đang giao hoặc đã giao.");
                        if (da.ThanhToans.Any(t => t.TrangThai == NghiepVu.DaThanhToan))
                            return Loi("Không hủy được: dự án đã có khoản thanh toán. Vui lòng xử lý hoàn tiền trước.");
                        // Các đợt giao còn "Chờ giao" chỉ là kế hoạch: xóa cùng lúc hủy dự án
                        foreach (var g in da.GiaoHangs.ToList())
                        {
                            _db.ChiTietGiaoHangs.RemoveRange(g.ChiTietGiaoHangs);
                            _db.GiaoHangs.Remove(g);
                        }
                        _db.ThanhToans.RemoveRange(da.ThanhToans);   // chỉ còn các khoản "Chưa thanh toán"
                    }
                    da.TrangThai = trangThai;
                }
                da.MaKhachHang = maKhachHang;
                da.MaNhanVien = maNhanVien;
            }

            da.TenDuAn = tenDuAn;
            da.LoaiDuAn = loaiDuAn;
            da.DiaChiDuAn = diaChiDuAn;
            da.NgayBatDau = ngayBatDau;
            da.NgayKetThuc = ngayKetThuc;
            da.MoTa = moTa;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Loi("Không lưu được, vui lòng thử lại.");
            }

            var moi = await _duLieu.TimDuAnAsync(da.MaDuAn);
            return Json(new { ok = true, row = Dong(moi!) });
        }

        private JsonResult Loi(string thongBao) => Json(new { ok = false, thongBao });
    }
}
