using System.Globalization;

namespace QuanLyVLXD.Models
{
    // ViewModel một sản phẩm hiển thị ở phía khách hàng.
    // Được tạo từ truy vấn SANPHAM join NHOMSANPHAM, THUONGHIEU, NUOCSANXUAT (Data/CuaHangDuLieu.cs).
    public class SanPhamVM
    {
        public string MaSP { get; set; } = "";
        public string TenSP { get; set; } = "";
        public string MaNhomSP { get; set; } = "";
        public string TenNhomSP { get; set; } = "";
        public string MaThuongHieu { get; set; } = "";
        public string TenThuongHieu { get; set; } = "";
        public string TenNuocSX { get; set; } = "";
        public string DonViTinh { get; set; } = "";
        public int SoLuongTon { get; set; }
        public decimal GiaBan { get; set; }
        public string MoTa { get; set; } = "";
        public string HinhAnh { get; set; } = "";

        // Ngưỡng cảnh báo tồn kho thấp (dùng chung cho trang khách và trang quản trị)
        public const int NguongTonThap = 50;

        public bool TonThap => SoLuongTon > 0 && SoLuongTon <= NguongTonThap;
        public bool HetHang => SoLuongTon <= 0;

        // Ảnh minh họa của nhóm sản phẩm (dùng khi sản phẩm chưa có ảnh thật)
        public string AnhNhom => AnhNhomSP(MaNhomSP);

        // Ảnh sản phẩm: cột HinhAnh chỉ ghi tên file (ví dụ sp0001.jpg) thì ảnh nằm ở wwwroot/images/san-pham/.
        // Chưa có ảnh thì dùng ảnh minh họa của nhóm.
        public string AnhHienThi =>
            string.IsNullOrWhiteSpace(HinhAnh) ? AnhNhom
            : HinhAnh.StartsWith("/") || HinhAnh.StartsWith("http") ? HinhAnh
            : "/images/san-pham/" + HinhAnh;

        // true khi sản phẩm có ảnh thật (không phải hình minh họa nhóm)
        public bool CoAnhThat => !string.IsNullOrWhiteSpace(HinhAnh);

        public static string AnhNhomSP(string maNhomSP)
        {
            // Có sẵn hình vẽ cho NSP001 đến NSP007, nhóm thêm sau dùng hình chung
            var file = "/images/nhom/" + maNhomSP.ToLower() + ".svg";
            return System.Text.RegularExpressions.Regex.IsMatch(maNhomSP, "^NSP00[1-7]$") ? file : "/images/nhom/nsp001.svg";
        }
    }

    // ViewModel một nhóm sản phẩm (NHOMSANPHAM) kèm số sản phẩm
    public class NhomSanPhamVM
    {
        public string MaNhomSP { get; set; } = "";
        public string TenNhomSP { get; set; } = "";
        public string ThongTinChiTiet { get; set; } = "";
        public int SoSanPham { get; set; }
        public string Anh => SanPhamVM.AnhNhomSP(MaNhomSP);
    }

    // ViewModel một thương hiệu (THUONGHIEU) kèm tên nước sản xuất
    public class ThuongHieuVM
    {
        public string MaThuongHieu { get; set; } = "";
        public string TenThuongHieu { get; set; } = "";
        public string TenNuocSX { get; set; } = "";
        public string Logo { get; set; } = "";
    }

    // Các khoảng giá trong bộ lọc trang Sản phẩm
    public class KhoangGia
    {
        public string Ma { get; set; } = "";
        public string Ten { get; set; } = "";
        public decimal Tu { get; set; }
        public decimal Den { get; set; }

        public static readonly List<KhoangGia> DanhSach = new()
        {
            new KhoangGia { Ma = "duoi100",  Ten = "Dưới 100.000 ₫",        Tu = 0m,       Den = 100000m },
            new KhoangGia { Ma = "100-500",  Ten = "100.000 – 500.000 ₫",   Tu = 100000m,  Den = 500000m },
            new KhoangGia { Ma = "500-2000", Ten = "500.000 – 2.000.000 ₫", Tu = 500000m,  Den = 2000000m },
            new KhoangGia { Ma = "tren2000", Ten = "Trên 2.000.000 ₫",      Tu = 2000000m, Den = decimal.MaxValue }
        };
    }

    // Định dạng số và tiền kiểu Việt Nam: 185.000 ₫
    public static class DinhDang
    {
        public static readonly CultureInfo VI = new CultureInfo("vi-VN");
        public static string Tien(decimal so) => so.ToString("N0", VI) + " ₫";
        public static string So(decimal so) => so.ToString("N0", VI);
    }
}

namespace QuanLyVLXD.Models
{
    // Một dòng giỏ hàng (Gio_Hang) hoặc một dòng vật tư khi đặt hàng
    public class DongGioHangVM
    {
        public SanPhamVM SP { get; set; } = new SanPhamVM();
        public int SoLuong { get; set; }
        public decimal ThanhTien => SP.GiaBan * SoLuong;
    }
}
