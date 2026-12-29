using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng Chi_Tiet_Giao_Hang (khóa chính gồm MaGiaoHang + MaSP)
    [Table("Chi_Tiet_Giao_Hang")]
    public class ChiTietGiaoHang
    {
        [StringLength(15), Unicode(false)]
        public string MaGiaoHang { get; set; } = "";

        [StringLength(15), Unicode(false)]
        public string MaSP { get; set; } = "";

        public int? SoLuongGiao { get; set; }

        [ForeignKey(nameof(MaGiaoHang))]
        public GiaoHang? GiaoHang { get; set; }

        [ForeignKey(nameof(MaSP))]
        public SanPham? SanPham { get; set; }
    }
}
