using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng NHOMSANPHAM
    [Table("NHOMSANPHAM")]
    public class NhomSanPham
    {
        [Key, StringLength(15), Unicode(false)]
        public string MaNhomSP { get; set; } = "";

        [Required, StringLength(255)]
        public string TenNhomSP { get; set; } = "";

        [StringLength(1000)]
        public string? ThongTinChiTiet { get; set; }

        public ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
    }
}
