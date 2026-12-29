using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng Chi_Tiet_Du_An (khóa chính gồm MaDuAn + MaSP, khai báo trong CuaHangVLXDContext)
    [Table("Chi_Tiet_Du_An")]
    public class ChiTietDuAn
    {
        [StringLength(15), Unicode(false)]
        public string MaDuAn { get; set; } = "";

        [StringLength(15), Unicode(false)]
        public string MaSP { get; set; } = "";

        public int? SoLuongBan { get; set; }

        [Column(TypeName = "decimal(15,2)")]
        public decimal? DonGiaBan { get; set; }

        [ForeignKey(nameof(MaDuAn))]
        public DuAn? DuAn { get; set; }

        [ForeignKey(nameof(MaSP))]
        public SanPham? SanPham { get; set; }
    }
}
