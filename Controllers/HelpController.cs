using Microsoft.AspNetCore.Mvc;

namespace QuanLyVLXD.Controllers
{
    public class HelpController : Controller
    {
        // Các trang hỗ trợ khách hàng (nội dung tĩnh)
        [HttpGet]
        public IActionResult Guide() { return View(); }

        [HttpGet]
        public IActionResult Delivery() { return View(); }

        [HttpGet]
        public IActionResult Warranty() { return View(); }

        [HttpGet]
        public IActionResult Terms() { return View(); }

        // Trang Chăm sóc khách hàng: kênh liên hệ, quy trình bảo hành, đổi trả và đơn hàng của khách đang đăng nhập
        // (dữ liệu đơn đọc trong view qua CuaHangDuLieu, không thêm bảng mới)
        [HttpGet]
        public IActionResult ChamSoc() { return View(); }
    }
}
