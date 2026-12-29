using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Data
{
    // Lớp kết nối EF Core với cơ sở dữ liệu CUAHANGVLXD (12 bảng theo PDM).
    // CSDL đã được tạo sẵn bằng script SQL nên KHÔNG dùng Migration.
    public class CuaHangVLXDContext : DbContext
    {
        public CuaHangVLXDContext(DbContextOptions<CuaHangVLXDContext> options) : base(options)
        {
        }

        public DbSet<NhomSanPham> NhomSanPhams { get; set; }
        public DbSet<NuocSanXuat> NuocSanXuats { get; set; }
        public DbSet<ThuongHieu> ThuongHieus { get; set; }
        public DbSet<SanPham> SanPhams { get; set; }
        public DbSet<KhachHang> KhachHangs { get; set; }
        public DbSet<NhanVien> NhanViens { get; set; }
        public DbSet<DuAn> DuAns { get; set; }
        public DbSet<ChiTietDuAn> ChiTietDuAns { get; set; }
        public DbSet<ThanhToan> ThanhToans { get; set; }
        public DbSet<GiaoHang> GiaoHangs { get; set; }
        public DbSet<ChiTietGiaoHang> ChiTietGiaoHangs { get; set; }
        public DbSet<GioHang> GioHangs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Các bảng có khóa chính gồm 2 cột
            modelBuilder.Entity<ChiTietDuAn>().HasKey(x => new { x.MaDuAn, x.MaSP });
            modelBuilder.Entity<ChiTietGiaoHang>().HasKey(x => new { x.MaGiaoHang, x.MaSP });
            modelBuilder.Entity<GioHang>().HasKey(x => new { x.MaSP, x.MaKhachHang });

            // Tên đăng nhập không được trùng
            modelBuilder.Entity<KhachHang>().HasIndex(x => x.TenDangNhap).IsUnique();
            modelBuilder.Entity<NhanVien>().HasIndex(x => x.TenDangNhap).IsUnique();

            // Không cho xóa dây chuyền: phải xóa dữ liệu con trước
            foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            {
                fk.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}
