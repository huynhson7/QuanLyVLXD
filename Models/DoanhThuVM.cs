namespace QuanLyVLXD.Models
{
    // Số liệu doanh thu cho Dashboard và trang Thống kê doanh thu.
    // Doanh thu ghi nhận khi hàng ĐÃ GIAO: SoLuongGiao (Chi_Tiet_Giao_Hang) x DonGiaBan (Chi_Tiet_Du_An),
    // tính theo tháng của NgayGiaoThucTe (Data/CuaHangDuLieu.DoanhThuAsync).
    public class DoanhThuNhomVM { public string MaNhomSP { get; set; } = ""; public string TenNhomSP { get; set; } = ""; public decimal GiaTri { get; set; } }
    public class DoanhThuSanPhamVM { public string MaSP { get; set; } = ""; public string TenSP { get; set; } = ""; public string DonViTinh { get; set; } = ""; public int SoLuongBan { get; set; } public decimal GiaTri { get; set; } }

    public class DoanhThuNamVM
    {
        public int Nam { get; set; }
        public int SoDuAn { get; set; }                    // số dự án hoàn thành trong năm
        public decimal[] Thang { get; set; } = new decimal[12];
        public List<DoanhThuNhomVM> Nhom { get; set; } = new();
        public List<DoanhThuSanPhamVM> Top { get; set; } = new();

        public decimal Tong => Thang.Sum();
        public decimal[] Quy => Enumerable.Range(0, 4).Select(q => Thang.Skip(q * 3).Take(3).Sum()).ToArray();
    }
}
