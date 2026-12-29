namespace QuanLyVLXD.Models
{
    // Một lựa chọn trong ô chọn (select): Value là giá trị lưu vào cơ sở dữ liệu, Label là chữ hiển thị.
    // Css là lớp nhãn màu (status-...) dùng khi cột hiển thị dạng nhãn trạng thái.
    public class AdminOption
    {
        public string Value { get; set; } = "";
        public string Label { get; set; } = "";
        public string Css { get; set; } = "";

        public AdminOption() { }

        public AdminOption(string value, string label, string css = "")
        {
            Value = value;
            Label = label;
            Css = css;
        }
    }

    // Một cột dữ liệu (tương ứng một cột của bảng trong cơ sở dữ liệu).
    // Type: text, number, date, textarea, select, password, lines (kiểu ô nhập trong biểu mẫu).
    // Kind: text, number, money, date, badge, stock (cách hiển thị trong bảng).
    public class AdminField
    {
        public string Key { get; set; } = "";
        public string Label { get; set; } = "";
        public string Type { get; set; } = "text";
        public string Kind { get; set; } = "text";
        public bool Required { get; set; }
        public bool InTable { get; set; } = true;
        public bool InForm { get; set; } = true;
        public bool OnlyOnAdd { get; set; }     // chỉ hiện trong biểu mẫu khi thêm mới (ví dụ mật khẩu)
        public bool LockOnEdit { get; set; }    // khi sửa thì khóa không cho đổi (ví dụ tên đăng nhập)
        public int Col { get; set; } = 6;       // độ rộng trong biểu mẫu (6 = nửa hàng, 12 = cả hàng)
        public string Placeholder { get; set; } = "";   // kiểu "image": thư mục chứa ảnh, ví dụ /images/san-pham/
        // Kiểu "lines" (danh sách sản phẩm + số lượng, ví dụ Chi_Tiet_Du_An): giá trị dạng "SP0001:10;SP0002:5".
        // LinkKey: tên ô chọn quyết định gợi ý cho danh sách này (ví dụ chọn dự án thì gợi ý hàng còn phải giao).
        public string LinkKey { get; set; } = "";
        public List<AdminOption> Options { get; set; } = new List<AdminOption>();
    }

    // Toàn bộ thông tin để dựng một trang quản lý danh mục (bảng + tìm kiếm + thêm, sửa, xóa).
    public class AdminListViewModel
    {
        public string Title { get; set; } = "";
        public string MenuKey { get; set; } = "";
        public string Description { get; set; } = "";
        public string Singular { get; set; } = "";          // tên gọi một dòng, ví dụ "nhóm sản phẩm"
        public string KeyField { get; set; } = "";          // tên cột khóa chính
        public string KeyPrefix { get; set; } = "";         // tiền tố mã tự sinh, ví dụ "NSP"
        public int KeyPad { get; set; } = 3;                // số chữ số của phần số trong mã
        public bool CanAdd { get; set; } = true;
        public bool CanEdit { get; set; } = true;
        public bool CanDelete { get; set; } = true;
        public string FilterField { get; set; } = "";       // cột dùng cho ô lọc (nếu có)
        public string FilterLabel { get; set; } = "";
        public string SearchHint { get; set; } = "Tìm kiếm...";
        // Địa chỉ controller xử lý lưu/xóa trên máy chủ, ví dụ "/Admin/NhomSanPham".
        // Mọi trang quản lý đều đặt ApiUrl để thêm/sửa/xóa lưu thẳng vào SQL Server.
        public string ApiUrl { get; set; } = "";
        public List<AdminField> Fields { get; set; } = new List<AdminField>();
        public List<Dictionary<string, string>> Rows { get; set; } = new List<Dictionary<string, string>>();
        // Gợi ý cho ô kiểu "lines": khóa = giá trị của ô LinkKey, giá trị = (mã SP, số lượng gợi ý)
        public Dictionary<string, Dictionary<string, int>> GoiY { get; set; } = new Dictionary<string, Dictionary<string, int>>();
        // Một dòng có "_khoa" = "1" thì không sửa/xóa được; "_khoaChiTiet" = "1" thì danh sách sản phẩm chỉ xem
        // (ví dụ đợt giao đã giao, dự án đã hoàn thành)
    }
}
