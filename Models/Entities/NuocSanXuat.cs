using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanLyVLXD.Models
{
    // Bảng NUOCSANXUAT
    [Table("NUOCSANXUAT")]
    public class NuocSanXuat
    {
        [Key, StringLength(15), Unicode(false)]
        public string MaNuocSX { get; set; } = "";

        [Required, StringLength(155)]
        public string TenNuocSX { get; set; } = "";

        public ICollection<ThuongHieu> ThuongHieus { get; set; } = new List<ThuongHieu>();
    }
}
