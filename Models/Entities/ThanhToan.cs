using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng THANHTOAN (một dự án có thể thanh toán nhiều đợt)
    [Table("THANHTOAN")]
    public class ThanhToan
    {
        [Key, StringLength(15), Unicode(false)]
        public string MaThanhToan { get; set; } = "";

        [Required, StringLength(15), Unicode(false)]
        public string MaDuAn { get; set; } = "";

        [Required, StringLength(50)]
        public string PhuongThuc { get; set; } = "";

        [Column(TypeName = "decimal(15,2)")]
        public decimal SoTien { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime NgayThanhToan { get; set; } = DateTime.Now;

        [StringLength(50)]
        public string? TrangThai { get; set; }

        [ForeignKey(nameof(MaDuAn))]
        public DuAn? DuAn { get; set; }
    }
}
