using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng NHANVIEN (quản trị viên, nhân viên bán hàng)
    [Table("NHANVIEN")]
    public class NhanVien
    {
        [Key, StringLength(15), Unicode(false)]
        public string MaNhanVien { get; set; } = "";

        [Required, StringLength(50), Unicode(false)]
        public string TenDangNhap { get; set; } = "";

        // Lưu mật khẩu đã băm, không lưu mật khẩu gốc
        [Required, StringLength(255), Unicode(false)]
        public string MatKhau { get; set; } = "";

        [Required, StringLength(155)]
        public string TenNhanVien { get; set; } = "";

        [StringLength(15), Unicode(false)]
        public string? SoDienThoai { get; set; }

        [StringLength(255)]
        public string? DiaChiNV { get; set; }

        [Required, StringLength(155)]
        public string VaiTro { get; set; } = "";

        [StringLength(50)]
        public string? TrangThai { get; set; }

        public ICollection<DuAn> DuAns { get; set; } = new List<DuAn>();
    }
}
