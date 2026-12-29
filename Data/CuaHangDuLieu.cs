using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Data
{
    // Các truy vấn đọc dữ liệu dùng chung cho trang khách hàng và trang quản trị.
    // Đăng ký trong Program.cs (AddScoped), controller và view nhận qua constructor hoặc @inject.
    public class CuaHangDuLieu
    {
        private readonly CuaHangVLXDContext _db;

        public CuaHangDuLieu(CuaHangVLXDContext db)
        {
            _db = db;
        }

        // ================= SẢN PHẨM, DANH MỤC =================

        // SANPHAM join NHOMSANPHAM, THUONGHIEU, NUOCSANXUAT (chưa chạy truy vấn, còn lọc/sắp xếp tiếp được)
        public IQueryable<SanPhamVM> SanPham()
        {
            return _db.SanPhams.AsNoTracking().Select(s => new SanPhamVM
            {
                MaSP = s.MaSP,
                TenSP = s.TenSP,
                MaNhomSP = s.MaNhomSP,
                TenNhomSP = s.NhomSanPham!.TenNhomSP,
                MaThuongHieu = s.MaThuongHieu,
                TenThuongHieu = s.ThuongHieu!.TenThuongHieu,
                TenNuocSX = s.ThuongHieu!.NuocSanXuat!.TenNuocSX,
                DonViTinh = s.DonViTinh,
                SoLuongTon = s.SoLuongTon,
                GiaBan = s.GiaBan,
                MoTa = s.MoTa ?? "",
                HinhAnh = s.HinhAnh ?? ""
            });
        }

        public Task<SanPhamVM?> TimSanPhamAsync(string maSP)
        {
            return SanPham().FirstOrDefaultAsync(s => s.MaSP == maSP);
        }

        public Task<List<NhomSanPhamVM>> NhomSanPhamAsync()
        {
            return _db.NhomSanPhams.AsNoTracking().OrderBy(n => n.MaNhomSP).Select(n => new NhomSanPhamVM
            {
                MaNhomSP = n.MaNhomSP,
                TenNhomSP = n.TenNhomSP,
                ThongTinChiTiet = n.ThongTinChiTiet ?? "",
                SoSanPham = n.SanPhams.Count
            }).ToListAsync();
        }

        public Task<List<ThuongHieuVM>> ThuongHieuAsync()
        {
            return _db.ThuongHieus.AsNoTracking().OrderBy(t => t.TenThuongHieu).Select(t => new ThuongHieuVM
            {
                MaThuongHieu = t.MaThuongHieu,
                TenThuongHieu = t.TenThuongHieu,
                TenNuocSX = t.NuocSanXuat!.TenNuocSX,
                Logo = t.Logo ?? ""
            }).ToListAsync();
        }

        public Task<List<string>> NuocSanXuatAsync()
        {
            return _db.NuocSanXuats.AsNoTracking().OrderBy(n => n.TenNuocSX).Select(n => n.TenNuocSX).ToListAsync();
        }

        // Sản phẩm được đặt nhiều nhất (theo Chi_Tiet_Du_An, bỏ đơn đã hủy); chưa có đơn thì lấy sản phẩm mới nhất
        public async Task<List<SanPhamVM>> SanPhamBanChayAsync(int soLuong)
        {
            var maBanChay = await _db.ChiTietDuAns.AsNoTracking()
                .Where(c => c.DuAn!.TrangThai != NghiepVu.DaHuy)
                .GroupBy(c => c.MaSP)
                .OrderByDescending(g => g.Sum(c => c.SoLuongBan ?? 0))
                .Select(g => g.Key).Take(soLuong).ToListAsync();

            var ds = await SanPham().Where(s => maBanChay.Contains(s.MaSP)).ToListAsync();
            ds = ds.OrderBy(s => maBanChay.IndexOf(s.MaSP)).ToList();
            if (ds.Count < soLuong)
            {
                var them = await SanPham().Where(s => !maBanChay.Contains(s.MaSP))
                    .OrderByDescending(s => s.MaSP).Take(soLuong - ds.Count).ToListAsync();
                ds.AddRange(them);
            }
            return ds;
        }

        // Đường dẫn logo thương hiệu: cột Logo ghi tên file trong wwwroot/images/thuong-hieu/.
        // Để trống thì đoán theo tên thương hiệu viết liền không dấu (ví dụ "Hòa Phát" -> hoaphat.png).
        public static string DuongDanLogo(ThuongHieuVM th)
        {
            if (!string.IsNullOrWhiteSpace(th.Logo))
                return th.Logo.StartsWith("/") ? th.Logo : "/images/thuong-hieu/" + th.Logo;
            return "/images/thuong-hieu/" + KhongDau(th.TenThuongHieu).Replace(" ", "").ToLower() + ".png";
        }

        public static string KhongDau(string s)
        {
            var sb = new StringBuilder();
            foreach (var c in s.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC).Replace('đ', 'd').Replace('Đ', 'D');
        }

        // ================= GIỎ HÀNG =================

        public Task<int> SoMatHangTrongGioAsync(string maKhachHang)
        {
            return _db.GioHangs.CountAsync(g => g.MaKhachHang == maKhachHang);
        }

        // ================= DỰ ÁN (ĐƠN HÀNG) =================

        // Đọc dự án kèm chi tiết, các đợt giao, các lần thanh toán và đổi sang DuAnVM
        public async Task<List<DuAnVM>> DuAnAsync(Func<IQueryable<DuAn>, IQueryable<DuAn>>? loc = null)
        {
            IQueryable<DuAn> q = _db.DuAns.AsNoTracking()
                .Include(d => d.KhachHang)
                .Include(d => d.NhanVien)
                .Include(d => d.ChiTietDuAns).ThenInclude(c => c.SanPham)
                .Include(d => d.GiaoHangs).ThenInclude(g => g.ChiTietGiaoHangs).ThenInclude(c => c.SanPham)
                .Include(d => d.ThanhToans)
                .AsSplitQuery();
            if (loc != null) q = loc(q);
            var ds = await q.ToListAsync();
            return ds.Select(DoiSangVM).ToList();
        }

        public async Task<DuAnVM?> TimDuAnAsync(string maDuAn, string? maKhachHang = null)
        {
            var ds = await DuAnAsync(q => q.Where(d => d.MaDuAn == maDuAn && (maKhachHang == null || d.MaKhachHang == maKhachHang)));
            return ds.FirstOrDefault();
        }

        public static DuAnVM DoiSangVM(DuAn d)
        {
            // Số lượng đã giao của từng sản phẩm (chỉ tính các đợt "Đã giao")
            var daGiao = d.GiaoHangs.Where(g => g.TrangThaiGiaoHang == NghiepVu.DaGiao)
                .SelectMany(g => g.ChiTietGiaoHangs)
                .GroupBy(c => c.MaSP).ToDictionary(g => g.Key, g => g.Sum(c => c.SoLuongGiao ?? 0));

            return new DuAnVM
            {
                MaDuAn = d.MaDuAn,
                MaKhachHang = d.MaKhachHang,
                TenKhachHang = d.KhachHang?.HoVaTen ?? "",
                SoDienThoai = d.KhachHang?.SoDienThoai ?? "",
                MaNhanVien = d.MaNhanVien,
                TenNhanVien = d.NhanVien?.TenNhanVien,
                TenDuAn = d.TenDuAn,
                LoaiDuAn = d.LoaiDuAn ?? "",
                DiaChiDuAn = d.DiaChiDuAn,
                NgayLap = d.NgayLap,
                NgayBatDau = d.NgayBatDau,
                NgayKetThuc = d.NgayKetThuc,
                TrangThai = d.TrangThai,
                MoTa = d.MoTa ?? "",
                ChiTiet = d.ChiTietDuAns.OrderBy(c => c.MaSP).Select(c => new ChiTietDuAnVM
                {
                    MaSP = c.MaSP,
                    TenSP = c.SanPham?.TenSP ?? c.MaSP,
                    DonViTinh = c.SanPham?.DonViTinh ?? "",
                    SoLuongBan = c.SoLuongBan ?? 0,
                    DonGiaBan = c.DonGiaBan ?? 0,
                    SoLuongDaGiao = daGiao.GetValueOrDefault(c.MaSP)
                }).ToList(),
                GiaoHang = d.GiaoHangs.OrderBy(g => g.NgayGiaoDuKien).ThenBy(g => g.MaGiaoHang).Select(g => new GiaoHangVM
                {
                    MaGiaoHang = g.MaGiaoHang,
                    MaDuAn = g.MaDuAn,
                    NgayGiaoDuKien = g.NgayGiaoDuKien,
                    NgayGiaoThucTe = g.NgayGiaoThucTe,
                    TrangThaiGiaoHang = g.TrangThaiGiaoHang,
                    ChiTiet = g.ChiTietGiaoHangs.OrderBy(c => c.MaSP).Select(c => new ChiTietGiaoHangVM
                    {
                        MaSP = c.MaSP,
                        TenSP = c.SanPham?.TenSP ?? c.MaSP,
                        DonViTinh = c.SanPham?.DonViTinh ?? "",
                        SoLuongGiao = c.SoLuongGiao ?? 0
                    }).ToList()
                }).ToList(),
                ThanhToan = d.ThanhToans.OrderBy(t => t.NgayThanhToan).Select(t => new ThanhToanVM
                {
                    MaThanhToan = t.MaThanhToan,
                    MaDuAn = t.MaDuAn,
                    PhuongThuc = t.PhuongThuc,
                    SoTien = t.SoTien,
                    NgayThanhToan = t.NgayThanhToan,
                    TrangThai = t.TrangThai ?? ""
                }).ToList()
            };
        }

        // ================= DOANH THU =================
        // Ghi nhận doanh thu khi hàng đã giao cho khách (chuẩn mực kế toán VAS 14):
        // mỗi dòng Chi_Tiet_Giao_Hang của đợt "Đã giao" = SoLuongGiao x DonGiaBan (Chi_Tiet_Du_An), theo NgayGiaoThucTe.
        public async Task<List<DoanhThuNamVM>> DoanhThuAsync()
        {
            var dong = await (from ct in _db.ChiTietGiaoHangs.AsNoTracking()
                              join gh in _db.GiaoHangs on ct.MaGiaoHang equals gh.MaGiaoHang
                              join cd in _db.ChiTietDuAns on new { gh.MaDuAn, ct.MaSP } equals new { cd.MaDuAn, cd.MaSP }
                              join sp in _db.SanPhams on ct.MaSP equals sp.MaSP
                              where gh.TrangThaiGiaoHang == NghiepVu.DaGiao && gh.NgayGiaoThucTe != null
                              select new
                              {
                                  Ngay = gh.NgayGiaoThucTe!.Value,
                                  ct.MaSP,
                                  sp.TenSP,
                                  sp.DonViTinh,
                                  sp.MaNhomSP,
                                  TenNhomSP = sp.NhomSanPham!.TenNhomSP,
                                  SoLuong = ct.SoLuongGiao ?? 0,
                                  GiaTri = (ct.SoLuongGiao ?? 0) * (cd.DonGiaBan ?? 0)
                              }).ToListAsync();

            // Dự án hoàn thành: tính vào năm của lần giao cuối cùng
            var hoanThanh = await _db.DuAns.AsNoTracking()
                .Where(d => d.TrangThai == NghiepVu.HoanThanh)
                .Select(d => d.GiaoHangs.Max(g => g.NgayGiaoThucTe))
                .ToListAsync();

            int namNay = DateTime.Today.Year;
            var cacNam = dong.Select(x => x.Ngay.Year).Append(namNay).Append(namNay - 1).Distinct().OrderByDescending(n => n).ToList();

            return cacNam.Select(nam =>
            {
                var trongNam = dong.Where(x => x.Ngay.Year == nam).ToList();
                var vm = new DoanhThuNamVM
                {
                    Nam = nam,
                    SoDuAn = hoanThanh.Count(n => n.HasValue && n.Value.Year == nam)
                };
                foreach (var x in trongNam) vm.Thang[x.Ngay.Month - 1] += x.GiaTri;
                vm.Nhom = trongNam.GroupBy(x => new { x.MaNhomSP, x.TenNhomSP })
                    .Select(g => new DoanhThuNhomVM { MaNhomSP = g.Key.MaNhomSP, TenNhomSP = g.Key.TenNhomSP, GiaTri = g.Sum(x => x.GiaTri) })
                    .OrderByDescending(n => n.GiaTri).ToList();
                vm.Top = trongNam.GroupBy(x => new { x.MaSP, x.TenSP, x.DonViTinh })
                    .Select(g => new DoanhThuSanPhamVM { MaSP = g.Key.MaSP, TenSP = g.Key.TenSP, DonViTinh = g.Key.DonViTinh, SoLuongBan = g.Sum(x => x.SoLuong), GiaTri = g.Sum(x => x.GiaTri) })
                    .OrderByDescending(t => t.GiaTri).Take(5).ToList();
                return vm;
            }).ToList();
        }
    }
}
