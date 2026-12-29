using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = VaiTro.NoiBo)]
    public class DashboardController : Controller
    {
        // Trang Tổng quan: việc cần xử lý, tồn kho thấp, tiến độ giao, công nợ; doanh thu chỉ quản trị viên thấy.
        // Số liệu đọc từ CSDL ngay trong view (Areas/Admin/Views/Dashboard/Index.cshtml, qua CuaHangDuLieu).
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
    }
}