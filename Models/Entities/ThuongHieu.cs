using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng THUONGHIEU
    [Table("THUONGHIEU")]
    public class ThuongHieu
    {
        [Key, StringLength(15), Unicode(false)]
        public string MaThuongHieu { get; set; } = "";

        [Required, StringLength(15), Unicode(false)]
        public string MaNuocSX { get; set; } = "";

        [Required, StringLength(100)]
        public string TenThuongHieu { get; set; } = "";

        [StringLength(255)]
        public string? Logo { get; set; }

        [ForeignKey(nameof(MaNuocSX))]
        public NuocSanXuat? NuocSanXuat { get; set; }

        public ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
    }
}
