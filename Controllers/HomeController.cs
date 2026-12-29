using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using QuanLyVLXD.Models;

namespace QuanLyVLXD.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public IActionResult About()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Contact()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Contact(string hoTen, string soDienThoai, string email, string chuDe, string noiDung)
        {
            // Bình thường form được gửi bằng email soạn sẵn (JavaScript trong Contact.cshtml), không về tới đây.
            // Tới đây nghĩa là trình duyệt tắt JavaScript: yêu cầu CHƯA được gửi, nên không báo "đã nhận".
            TempData["ThongBao"] = "Yêu cầu chưa được gửi. Vui lòng gửi email tới thiensonhuynh58@gmail.com, nhắn Zalo hoặc gọi 0777 671 149.";
            return RedirectToAction("Contact");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        // Trang báo "Không tìm thấy" (404), được gọi tự động khi địa chỉ không tồn tại
        public IActionResult KhongTimThay()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
