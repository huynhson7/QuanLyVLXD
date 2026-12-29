using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng SANPHAM
    [Table("SANPHAM")]
    public class SanPham
    {
        [Key, StringLength(15), Unicode(false)]
        public string MaSP { get; set; } = "";

        [Required, StringLength(15), Unicode(false)]
        public string MaNhomSP { get; set; } = "";

        [Required, StringLength(15), Unicode(false)]
        public string MaThuongHieu { get; set; } = "";

        [Required, StringLength(255)]
        public string TenSP { get; set; } = "";

        [Required, StringLength(50)]
        public string DonViTinh { get; set; } = "";

        public int SoLuongTon { get; set; }

        [Column(TypeName = "decimal(15,2)")]
        public decimal GiaBan { get; set; }

        [StringLength(255)]
        public string? MoTa { get; set; }

        [StringLength(255)]
        public string? HinhAnh { get; set; }

        [ForeignKey(nameof(MaNhomSP))]
        public NhomSanPham? NhomSanPham { get; set; }

        [ForeignKey(nameof(MaThuongHieu))]
        public ThuongHieu? ThuongHieu { get; set; }
    }
}
