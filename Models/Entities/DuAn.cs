using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng DUAN (mỗi dự án là một đơn hàng)
    [Table("DUAN")]
    public class DuAn
    {
        [Key, StringLength(15), Unicode(false)]
        public string MaDuAn { get; set; } = "";

        [Required, StringLength(15), Unicode(false)]
        public string MaKhachHang { get; set; } = "";

        [StringLength(15), Unicode(false)]
        public string? MaNhanVien { get; set; }

        [Required, StringLength(255)]
        public string TenDuAn { get; set; } = "";

        [StringLength(255)]
        public string? LoaiDuAn { get; set; }

        [Required, StringLength(255)]
        public string DiaChiDuAn { get; set; } = "";

        [Column(TypeName = "datetime")]
        public DateTime NgayLap { get; set; } = DateTime.Now;

        [Column(TypeName = "datetime")]
        public DateTime? NgayBatDau { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime? NgayKetThuc { get; set; }

        [Required, StringLength(50)]
        public string TrangThai { get; set; } = "";

        [StringLength(255)]
        public string? MoTa { get; set; }

        [ForeignKey(nameof(MaKhachHang))]
        public KhachHang? KhachHang { get; set; }

        [ForeignKey(nameof(MaNhanVien))]
        public NhanVien? NhanVien { get; set; }

        public ICollection<ChiTietDuAn> ChiTietDuAns { get; set; } = new List<ChiTietDuAn>();
        public ICollection<ThanhToan> ThanhToans { get; set; } = new List<ThanhToan>();
        public ICollection<GiaoHang> GiaoHangs { get; set; } = new List<GiaoHang>();
    }
}
