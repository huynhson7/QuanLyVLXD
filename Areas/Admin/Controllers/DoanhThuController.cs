using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = VaiTro.QuanTriVien)]
    public class DoanhThuController : Controller
    {
        // Trang Thống kê doanh thu theo tháng / quý / năm: doanh thu = hàng đã giao x đơn giá bán (CuaHangDuLieu.DoanhThuAsync).
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
    }
}
