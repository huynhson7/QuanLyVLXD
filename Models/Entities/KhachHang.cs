using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng KHACHHANG (chủ đầu tư)
    [Table("KHACHHANG")]
    public class KhachHang
    {
        [Key, StringLength(15), Unicode(false)]
        public string MaKhachHang { get; set; } = "";

        [Required, StringLength(50), Unicode(false)]
        public string TenDangNhap { get; set; } = "";

        // Lưu mật khẩu đã băm, không lưu mật khẩu gốc
        [Required, StringLength(255), Unicode(false)]
        public string MatKhau { get; set; } = "";

        [Required, StringLength(155)]
        public string HoVaTen { get; set; } = "";

        [Required, StringLength(15), Unicode(false)]
        public string SoDienThoai { get; set; } = "";

        [Required, StringLength(155)]
        public string DiaChi { get; set; } = "";

        [StringLength(50)]
        public string? TrangThai { get; set; }

        public ICollection<DuAn> DuAns { get; set; } = new List<DuAn>();
    }
}
