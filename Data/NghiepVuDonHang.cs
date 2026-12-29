using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Data
{
    // Các quy tắc nghiệp vụ dùng chung cho dự án (đơn hàng), giao hàng và thanh toán
    public static class NghiepVuDonHang
    {
        // Đọc chuỗi "SP0001:10;SP0002:5" (gửi lên từ ô danh sách vật tư) thành (mã SP, số lượng).
        // Trả về null nếu sai định dạng, số lượng không hợp lệ hoặc một sản phẩm xuất hiện hai lần.
        public static Dictionary<string, int>? DocDanhSach(string? chuoi)
        {
            var kq = new Dictionary<string, int>();
            foreach (var phan in (chuoi ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = phan.Split(':');
                if (p.Length != 2 || !int.TryParse(p[1], out int sl) || sl < 1 || sl > 1000000) return null;
                var ma = p[0].Trim();
                if (ma == "" || kq.ContainsKey(ma)) return null;
                kq[ma] = sl;
            }
            return kq;
        }

        public static string GhiDanhSach(IEnumerable<(string MaSP, int SoLuong)> ds) =>
            string.Join(";", ds.Select(x => x.MaSP + ":" + x.SoLuong));

        // Kiểm tra tồn kho có đủ cho phần hàng CÒN PHẢI GIAO của dự án (dùng khi xác nhận dự án).
        // Trả về câu báo lỗi, hoặc null nếu đủ hàng.
        public static async Task<string?> KiemTraTonKhoAsync(CuaHangVLXDContext db, IEnumerable<(string MaSP, int SoLuong)> canGiao)
        {
            var ds = canGiao.Where(x => x.SoLuong > 0).ToList();
            var ma = ds.Select(x => x.MaSP).ToList();
            var ton = await db.SanPhams.AsNoTracking().Where(s => ma.Contains(s.MaSP))
                .ToDictionaryAsync(s => s.MaSP, s => (s.TenSP, s.SoLuongTon, s.DonViTinh));
            var thieu = ds.Where(x => !ton.ContainsKey(x.MaSP) || ton[x.MaSP].SoLuongTon < x.SoLuong)
                .Select(x => ton.TryGetValue(x.MaSP, out var t)
                    ? $"{t.TenSP} (cần {x.SoLuong}, tồn {t.SoLuongTon} {t.DonViTinh})"
                    : x.MaSP + " (không còn kinh doanh)")
                .ToList();
            return thieu.Count == 0 ? null : "Không đủ hàng trong kho: " + string.Join("; ", thieu) + ".";
        }

        // Cập nhật trạng thái dự án theo các đợt giao (gọi sau khi thêm/sửa/xóa đợt giao):
        // - Đã giao đủ mọi sản phẩm  -> "Hoàn thành"
        // - Có đợt "Đang giao" hoặc "Đã giao" -> "Đang giao"
        // - Còn lại (chỉ có đợt "Chờ giao" hoặc chưa có đợt nào) -> "Đã xác nhận"
        // Dự án "Mới tạo" hoặc "Đã hủy" không bị đổi.
        public static async Task CapNhatTrangThaiDuAnAsync(CuaHangVLXDContext db, string maDuAn)
        {
            var da = await db.DuAns
                .Include(d => d.ChiTietDuAns)
                .Include(d => d.GiaoHangs).ThenInclude(g => g.ChiTietGiaoHangs)
                .FirstOrDefaultAsync(d => d.MaDuAn == maDuAn);
            if (da == null || da.TrangThai == NghiepVu.MoiTao || da.TrangThai == NghiepVu.DaHuy) return;

            var daGiao = da.GiaoHangs.Where(g => g.TrangThaiGiaoHang == NghiepVu.DaGiao)
                .SelectMany(g => g.ChiTietGiaoHangs)
                .GroupBy(c => c.MaSP).ToDictionary(g => g.Key, g => g.Sum(c => c.SoLuongGiao ?? 0));
            bool giaoDu = da.ChiTietDuAns.Count > 0 && da.ChiTietDuAns.All(c => daGiao.GetValueOrDefault(c.MaSP) >= (c.SoLuongBan ?? 0));

            if (giaoDu)
                da.TrangThai = NghiepVu.HoanThanh;
            else if (da.GiaoHangs.Any(g => g.TrangThaiGiaoHang == NghiepVu.DangGiao || g.TrangThaiGiaoHang == NghiepVu.DaGiao))
                da.TrangThai = NghiepVu.DangGiao;
            else
                da.TrangThai = NghiepVu.DaXacNhan;
            await db.SaveChangesAsync();
        }
    }
}
