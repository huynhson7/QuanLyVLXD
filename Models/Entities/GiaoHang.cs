using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng GIAOHANG (một đợt giao của dự án)
    [Table("GIAOHANG")]
    public class GiaoHang
    {
        [Key, StringLength(15), Unicode(false)]
        public string MaGiaoHang { get; set; } = "";

        [Required, StringLength(15), Unicode(false)]
        public string MaDuAn { get; set; } = "";

        [Column(TypeName = "datetime")]
        public DateTime NgayGiaoDuKien { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime? NgayGiaoThucTe { get; set; }

        [Required, StringLength(50)]
        public string TrangThaiGiaoHang { get; set; } = "";

        [ForeignKey(nameof(MaDuAn))]
        public DuAn? DuAn { get; set; }

        public ICollection<ChiTietGiaoHang> ChiTietGiaoHangs { get; set; } = new List<ChiTietGiaoHang>();
    }
}
