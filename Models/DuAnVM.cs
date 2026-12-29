namespace QuanLyVLXD.Models
{
    // ===== ViewModel theo PDM: DUAN, Chi_Tiet_Du_An, GIAOHANG, Chi_Tiet_Giao_Hang, THANHTOAN =====
    // Được tạo từ CSDL trong Data/CuaHangDuLieu.cs

    public class ChiTietDuAnVM          // Chi_Tiet_Du_An (+ thông tin SANPHAM để hiển thị)
    {
        public string MaSP { get; set; } = "";
        public string TenSP { get; set; } = "";
        public string DonViTinh { get; set; } = "";
        public int SoLuongBan { get; set; }
        public decimal DonGiaBan { get; set; }
        public int SoLuongDaGiao { get; set; }       // tổng số đã giao (các đợt "Đã giao")
        public decimal ThanhTien => SoLuongBan * DonGiaBan;
    }

    public class ChiTietGiaoHangVM      // Chi_Tiet_Giao_Hang
    {
        public string MaSP { get; set; } = "";
        public string TenSP { get; set; } = "";
        public string DonViTinh { get; set; } = "";
        public int SoLuongGiao { get; set; }
    }

    public class GiaoHangVM             // GIAOHANG (một đợt giao)
    {
        public string MaGiaoHang { get; set; } = "";
        public string MaDuAn { get; set; } = "";
        public DateTime NgayGiaoDuKien { get; set; }
        public DateTime? NgayGiaoThucTe { get; set; }
        public string TrangThaiGiaoHang { get; set; } = NghiepVu.ChoGiao;
        public List<ChiTietGiaoHangVM> ChiTiet { get; set; } = new();
        public bool TreHen => NgayGiaoThucTe == null && NgayGiaoDuKien.Date < DateTime.Today;
    }

    public class ThanhToanVM            // THANHTOAN (một lần thanh toán)
    {
        public string MaThanhToan { get; set; } = "";
        public string MaDuAn { get; set; } = "";
        public string PhuongThuc { get; set; } = "";
        public decimal SoTien { get; set; }
        public DateTime NgayThanhToan { get; set; }
        public string TrangThai { get; set; } = "";
    }

    public class DuAnVM                 // DUAN (mỗi dự án là một đơn hàng)
    {
        public string MaDuAn { get; set; } = "";
        public string MaKhachHang { get; set; } = "";
        public string TenKhachHang { get; set; } = "";
        public string SoDienThoai { get; set; } = "";
        public string? MaNhanVien { get; set; }
        public string? TenNhanVien { get; set; }
        public string TenDuAn { get; set; } = "";
        public string LoaiDuAn { get; set; } = "";
        public string DiaChiDuAn { get; set; } = "";
        public DateTime NgayLap { get; set; }
        public DateTime? NgayBatDau { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        public string TrangThai { get; set; } = NghiepVu.MoiTao;
        public string MoTa { get; set; } = "";
        public List<ChiTietDuAnVM> ChiTiet { get; set; } = new();
        public List<GiaoHangVM> GiaoHang { get; set; } = new();
        public List<ThanhToanVM> ThanhToan { get; set; } = new();

        // Các giá trị tính ra (không phải cột của bảng)
        public decimal TongTien => ChiTiet.Sum(c => c.ThanhTien);
        public decimal DaThanhToan => ThanhToan.Where(t => t.TrangThai == NghiepVu.DaThanhToan).Sum(t => t.SoTien);
        public decimal ConLai => TrangThai == NghiepVu.DaHuy ? 0 : Math.Max(0, TongTien - DaThanhToan);
        public int PhanTramThanhToan => TongTien > 0 ? (int)Math.Min(100, Math.Round(DaThanhToan * 100 / TongTien)) : 0;
        public int SoDotDaGiao => GiaoHang.Count(g => g.TrangThaiGiaoHang == NghiepVu.DaGiao);
        public bool KhachDuocSua => TrangThai == NghiepVu.MoiTao;
        public string CssTrangThai => NghiepVu.Css(TrangThai);
    }

    // Tên trạng thái và quy tắc nghiệp vụ dùng chung cho cả trang khách và trang quản trị
    public static class NghiepVu
    {
        // Trạng thái dự án (DUAN.TrangThai)
        public const string MoiTao = "Mới tạo";
        public const string DaXacNhan = "Đã xác nhận";
        public const string DangGiao = "Đang giao";
        public const string HoanThanh = "Hoàn thành";
        public const string DaHuy = "Đã hủy";
        public static readonly string[] TrangThaiDuAn = { MoiTao, DaXacNhan, DangGiao, HoanThanh, DaHuy };

        // Trạng thái giao hàng (GIAOHANG.TrangThaiGiaoHang)
        public const string ChoGiao = "Chờ giao";
        public const string DaGiao = "Đã giao";
        public static readonly string[] TrangThaiGiaoHang = { ChoGiao, DangGiao, DaGiao };

        // Trạng thái thanh toán (THANHTOAN.TrangThai)
        public const string ChuaThanhToan = "Chưa thanh toán";
        public const string DaThanhToan = "Đã thanh toán";

        // Cửa hàng chỉ bán theo dự án: mỗi đơn hàng là một dự án thuộc một trong các loại sau
        public static readonly string[] LoaiDuAn = { "Văn phòng", "Trường học", "Khách sạn", "Cửa hàng", "Sửa chữa nhỏ" };

        public static string IconLoai(string loai) => loai switch
        {
            "Văn phòng" => "bi-building",
            "Trường học" => "bi-mortarboard",
            "Khách sạn" => "bi-door-closed",
            "Cửa hàng" => "bi-shop",
            "Sửa chữa nhỏ" => "bi-tools",
            _ => "bi-house"
        };

        // Trạng thái tài khoản
        public const string HoatDong = "Hoạt động";
        public const string DaKhoa = "Đã khóa";

        public static string Css(string trangThai) => trangThai switch
        {
            MoiTao or ChoGiao or ChuaThanhToan => "status-moitao",
            DaXacNhan => "status-daxacnhan",
            DangGiao => "status-danggiao",
            HoanThanh or DaGiao or DaThanhToan or HoatDong or "Đang làm việc" => "status-hoanthanh",
            DaHuy or DaKhoa or "Đã nghỉ việc" => "status-dahuy",
            _ => "status-moitao"
        };

        // Phần trăm thay đổi so với kỳ trước (null khi kỳ trước bằng 0)
        public static decimal? TangGiam(decimal nay, decimal truoc) => truoc == 0 ? null : Math.Round((nay - truoc) * 100 / truoc, 1);
    }
}
