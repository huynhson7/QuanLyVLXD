using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng Gio_Hang (khóa chính gồm MaSP + MaKhachHang)
    [Table("Gio_Hang")]
    public class GioHang
    {
        [StringLength(15), Unicode(false)]
        public string MaSP { get; set; } = "";

        [StringLength(15), Unicode(false)]
        public string MaKhachHang { get; set; } = "";

        public int? SoLuong { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime? NgayThem { get; set; } = DateTime.Now;

        [ForeignKey(nameof(MaSP))]
        public SanPham? SanPham { get; set; }

        [ForeignKey(nameof(MaKhachHang))]
        public KhachHang? KhachHang { get; set; }
    }
}
