namespace QuanLyVLXD.Models
{
    // Cấu hình cột (tên, kiểu ô nhập, bắt buộc...) cho các trang quản lý dùng chung giao diện _AdminList.
    // Tên cột trùng với các cột trong PDM (viết thường chữ cái đầu để JavaScript đọc).
    // Dữ liệu (Rows) và các danh sách lựa chọn lấy từ SQL Server, do từng controller nạp vào.
    public static class AdminCauHinh
    {
        private static AdminField F(string key, string label, string type = "text", string kind = "text",
            bool required = false, bool inTable = true, bool inForm = true, int col = 6,
            string placeholder = "", List<AdminOption>? options = null,
            bool onlyOnAdd = false, bool lockOnEdit = false)
        {
            return new AdminField
            {
                Key = key,
                Label = label,
                Type = type,
                Kind = kind,
                Required = required,
                InTable = inTable,
                InForm = inForm,
                Col = col,
                Placeholder = placeholder,
                Options = options ?? new List<AdminOption>(),
                OnlyOnAdd = onlyOnAdd,
                LockOnEdit = lockOnEdit
            };
        }

        // ---------------- Các danh sách lựa chọn cố định ----------------
        public static List<AdminOption> LoaiDuAn() => NghiepVu.LoaiDuAn.Select(x => new AdminOption(x, x)).ToList();

        public static List<AdminOption> TrangThaiDuAn() =>
            NghiepVu.TrangThaiDuAn.Select(x => new AdminOption(x, x, NghiepVu.Css(x))).ToList();

        public static List<AdminOption> TrangThaiGiaoHang() =>
            NghiepVu.TrangThaiGiaoHang.Select(x => new AdminOption(x, x, NghiepVu.Css(x))).ToList();

        // ---------------- 1. Nhóm sản phẩm (NHOMSANPHAM) ----------------
        public static AdminListViewModel NhomSanPham() => new AdminListViewModel
        {
            Title = "Nhóm sản phẩm",
            MenuKey = "nhom",
            Description = "Các nhóm vật liệu mà cửa hàng đang kinh doanh.",
            Singular = "nhóm sản phẩm",
            KeyField = "maNhomSP",
            KeyPrefix = "NSP",
            KeyPad = 3,
            SearchHint = "Tìm theo mã hoặc tên nhóm",
            Fields = new List<AdminField>
            {
                F("maNhomSP", "Mã nhóm"),
                F("tenNhomSP", "Tên nhóm sản phẩm", required: true, col: 12, placeholder: "Ví dụ: Gạch ốp lát"),
                F("thongTinChiTiet", "Thông tin chi tiết", type: "textarea", inTable: false, col: 12,
                    placeholder: "Ứng dụng, lưu ý thi công, bảo quản... của cả nhóm (hiển thị ở trang chi tiết sản phẩm)"),
                F("soSanPham", "Số sản phẩm", kind: "number", inForm: false)
            }
        };

        // ---------------- 2. Thương hiệu (THUONGHIEU) ----------------
        public static AdminListViewModel ThuongHieu() => new AdminListViewModel
        {
            Title = "Thương hiệu",
            MenuKey = "thuonghieu",
            Description = "Các thương hiệu vật liệu đang bán tại cửa hàng, mỗi thương hiệu thuộc một nước sản xuất.",
            Singular = "thương hiệu",
            KeyField = "maThuongHieu",
            KeyPrefix = "TH",
            KeyPad = 3,
            SearchHint = "Tìm theo mã hoặc tên thương hiệu",
            Fields = new List<AdminField>
            {
                F("maThuongHieu", "Mã thương hiệu"),
                F("tenThuongHieu", "Tên thương hiệu", required: true, placeholder: "Ví dụ: Viglacera"),
                F("maNuocSX", "Nước sản xuất", type: "select", required: true),
               F("logo", "Logo thương hiệu", type: "image", inTable: false, col: 12, placeholder: "/images/thuong-hieu/"),
                F("soSanPham", "Số sản phẩm", kind: "number", inForm: false)
            }
        };

        // ---------------- 3. Nước sản xuất (NUOCSANXUAT) ----------------
        public static AdminListViewModel NuocSanXuat() => new AdminListViewModel
        {
            Title = "Nước sản xuất",
            MenuKey = "nuoc",
            Description = "Quốc gia sản xuất của các thương hiệu đang bán tại cửa hàng.",
            Singular = "nước sản xuất",
            KeyField = "maNuocSX",
            KeyPrefix = "NSX",
            KeyPad = 3,
            SearchHint = "Tìm theo mã hoặc tên nước",
            Fields = new List<AdminField>
            {
                F("maNuocSX", "Mã"),
                F("tenNuocSX", "Tên nước sản xuất", required: true, col: 12, placeholder: "Ví dụ: Nhật Bản"),
                F("soThuongHieu", "Số thương hiệu", kind: "number", inForm: false)
            }
        };

        // ---------------- 4. Sản phẩm (SANPHAM) ----------------
        public static AdminListViewModel SanPham() => new AdminListViewModel
        {
            Title = "Sản phẩm",
            MenuKey = "sanpham",
            Description = "Danh sách vật liệu đang bán, giá bán và số lượng tồn kho. Tồn kho tự trừ khi một đợt giao hàng được xác nhận \"Đã giao\".",
            Singular = "sản phẩm",
            KeyField = "maSP",
            KeyPrefix = "SP",
            KeyPad = 4,
            FilterField = "maNhomSP",
            FilterLabel = "Tất cả nhóm",
            SearchHint = "Tìm theo mã hoặc tên sản phẩm",
            Fields = new List<AdminField>
            {
                F("maSP", "Mã sản phẩm"),
                F("tenSP", "Tên sản phẩm", required: true, col: 12, placeholder: "Ví dụ: Gạch ốp lát 60x60 men bóng"),
                F("maNhomSP", "Nhóm sản phẩm", type: "select", required: true),
                F("maThuongHieu", "Thương hiệu", type: "select", required: true),
                F("donViTinh", "Đơn vị tính", required: true, placeholder: "m², kg, bộ, cái..."),
                F("soLuongTon", "Số lượng tồn", type: "number", kind: "stock", required: true),
                F("giaBan", "Giá bán (₫)", type: "number", kind: "money", required: true),
                F("hinhAnh", "Hình ảnh sản phẩm", type: "image", inTable: false, col: 12, placeholder: "/images/san-pham/"),
                F("moTa", "Mô tả", type: "textarea", inTable: false, col: 12)
            }
        };

        // ---------------- 5. Dự án - đơn hàng (DUAN + Chi_Tiet_Du_An) ----------------
        // Mỗi dự án chính là một đơn hàng. Tổng tiền không phải cột của bảng: tính từ Chi_Tiet_Du_An (SoLuongBan x DonGiaBan).
        public static AdminListViewModel DuAn() => new AdminListViewModel
        {
            Title = "Dự án / đơn hàng",
            MenuKey = "duan",
            Description = "Mỗi dự án của chủ đầu tư là một đơn hàng. Xác nhận đơn sẽ kiểm tra tồn kho; trạng thái Đang giao và Hoàn thành tự cập nhật theo các đợt giao hàng.",
            Singular = "dự án",
            KeyField = "maDuAn",
            KeyPrefix = "DA",
            KeyPad = 3,
            CanDelete = false,
            FilterField = "trangThai",
            FilterLabel = "Tất cả trạng thái",
            SearchHint = "Tìm theo mã, tên dự án hoặc khách hàng",
            Fields = new List<AdminField>
            {
                F("maDuAn", "Mã dự án"),
                F("tenDuAn", "Tên dự án", required: true, col: 12, placeholder: "Ví dụ: Văn phòng công ty ABC"),
                F("maKhachHang", "Chủ đầu tư", type: "select", required: true),
                F("maNhanVien", "Nhân viên phụ trách", type: "select", inTable: false),
                F("loaiDuAn", "Loại dự án", type: "select", required: true, options: LoaiDuAn()),
                F("ngayLap", "Ngày lập", type: "date", kind: "date", inForm: false),
                F("diaChiDuAn", "Địa chỉ dự án", required: true, col: 12, inTable: false, placeholder: "Số nhà, đường, phường/xã, tỉnh/thành"),
                F("ngayBatDau", "Ngày bắt đầu", type: "date", kind: "date", inTable: false),
                F("ngayKetThuc", "Ngày kết thúc dự kiến", type: "date", kind: "date", inTable: false),
                F("chiTiet", "Vật tư (sản phẩm và số lượng)", type: "lines", inTable: false, required: true, col: 12),
                F("tongTien", "Tổng tiền", kind: "money", inForm: false),
                F("daThu", "Đã thu", kind: "money", inForm: false, inTable: false),
                F("trangThai", "Trạng thái", type: "select", kind: "badge", required: true, options: TrangThaiDuAn()),
                F("moTa", "Ghi chú", type: "textarea", inTable: false, col: 12)
            }
        };

        // ---------------- 6. Giao hàng (GIAOHANG + Chi_Tiet_Giao_Hang) ----------------
        // Một dự án có thể giao nhiều đợt; sản phẩm của từng đợt nằm ở Chi_Tiet_Giao_Hang.
        public static AdminListViewModel GiaoHang() => new AdminListViewModel
        {
            Title = "Giao hàng",
            MenuKey = "giaohang",
            Description = "Các đợt giao hàng của từng dự án. Khi chuyển sang \"Đã giao\", hệ thống trừ tồn kho và ghi nhận doanh thu; đợt đã giao không sửa được nữa.",
            Singular = "đợt giao hàng",
            KeyField = "maGiaoHang",
            KeyPrefix = "GH",
            KeyPad = 3,
            FilterField = "trangThaiGiaoHang",
            FilterLabel = "Tất cả trạng thái",
            SearchHint = "Tìm theo mã đợt giao hoặc mã dự án",
            Fields = new List<AdminField>
            {
                F("maGiaoHang", "Mã giao hàng"),
                F("maDuAn", "Dự án", type: "select", required: true, col: 12, lockOnEdit: true),
                F("ngayGiaoDuKien", "Ngày giao dự kiến", type: "date", kind: "date", required: true),
                F("ngayGiaoThucTe", "Ngày giao thực tế", type: "date", kind: "date"),
                F("chiTiet", "Hàng giao đợt này", type: "lines", inTable: false, required: true, col: 12),
                F("soMatHang", "Mặt hàng", kind: "number", inForm: false),
                F("trangThaiGiaoHang", "Trạng thái", type: "select", kind: "badge", required: true, options: TrangThaiGiaoHang())
            }
        };

        // ---------------- 7. Thanh toán (THANHTOAN) ----------------
        public static AdminListViewModel ThanhToan() => new AdminListViewModel
        {
            Title = "Thanh toán",
            MenuKey = "thanhtoan",
            Description = "Các lần thanh toán của từng dự án (có thể thanh toán nhiều lần). Tổng tiền đã thu không vượt quá giá trị dự án.",
            Singular = "khoản thanh toán",
            KeyField = "maThanhToan",
            KeyPrefix = "TT",
            KeyPad = 3,
            FilterField = "trangThai",
            FilterLabel = "Tất cả trạng thái",
            SearchHint = "Tìm theo mã thanh toán hoặc mã dự án",
            Fields = new List<AdminField>
            {
                F("maThanhToan", "Mã thanh toán"),
                F("maDuAn", "Dự án", type: "select", required: true, col: 12),
                F("phuongThuc", "Phương thức", type: "select", required: true, options: new List<AdminOption>
                {
                    new AdminOption("Tiền mặt", "Tiền mặt"),
                    new AdminOption("Chuyển khoản", "Chuyển khoản")
                }),
                F("soTien", "Số tiền (₫)", type: "number", kind: "money", required: true),
                F("ngayThanhToan", "Ngày thanh toán", type: "date", kind: "date", required: true),
                F("trangThai", "Trạng thái", type: "select", kind: "badge", required: true, options: new List<AdminOption>
                {
                    new AdminOption(NghiepVu.DaThanhToan, NghiepVu.DaThanhToan, "status-hoanthanh"),
                    new AdminOption(NghiepVu.ChuaThanhToan, NghiepVu.ChuaThanhToan, "status-moitao")
                })
            }
        };

        // ---------------- 8. Khách hàng (KHACHHANG) ----------------
        public static AdminListViewModel KhachHang() => new AdminListViewModel
        {
            Title = "Khách hàng",
            MenuKey = "khachhang",
            Description = "Tài khoản của khách hàng (chủ đầu tư). Tài khoản bị khóa sẽ không đăng nhập và đặt hàng được.",
            Singular = "khách hàng",
            KeyField = "maKhachHang",
            KeyPrefix = "KH",
            KeyPad = 3,
            CanDelete = false,
            FilterField = "trangThai",
            FilterLabel = "Tất cả trạng thái",
            SearchHint = "Tìm theo tên, tên đăng nhập hoặc số điện thoại",
            Fields = new List<AdminField>
            {
                F("maKhachHang", "Mã khách hàng"),
                F("hoVaTen", "Họ và tên", required: true, placeholder: "Nguyễn Văn A"),
                F("tenDangNhap", "Tên đăng nhập", required: true, lockOnEdit: true),
                F("soDienThoai", "Số điện thoại", required: true, placeholder: "09xx xxx xxx"),
                F("trangThai", "Trạng thái", type: "select", kind: "badge", required: true, options: new List<AdminOption>
                {
                    new AdminOption(NghiepVu.HoatDong, NghiepVu.HoatDong, "status-hoanthanh"),
                    new AdminOption(NghiepVu.DaKhoa, NghiepVu.DaKhoa, "status-dahuy")
                }),
                F("soDuAn", "Số dự án", kind: "number", inForm: false),
                F("diaChi", "Địa chỉ", required: true, col: 12, inTable: false),
                F("matKhau", "Mật khẩu ban đầu", type: "password", inTable: false, onlyOnAdd: true, required: true, placeholder: "Tối thiểu 6 ký tự")
            }
        };

        // ---------------- 9. Nhân viên (NHANVIEN) ----------------
        public static AdminListViewModel NhanVien() => new AdminListViewModel
        {
            Title = "Nhân viên",
            MenuKey = "nhanvien",
            Description = "Tài khoản của quản trị viên và nhân viên bán hàng.",
            Singular = "nhân viên",
            KeyField = "maNhanVien",
            KeyPrefix = "NV",
            KeyPad = 3,
            CanDelete = false,
            FilterField = "vaiTro",
            FilterLabel = "Tất cả vai trò",
            SearchHint = "Tìm theo tên, tên đăng nhập hoặc số điện thoại",
            Fields = new List<AdminField>
            {
                F("maNhanVien", "Mã nhân viên"),
                F("tenNhanVien", "Họ và tên", required: true, placeholder: "Trần Thị B"),
                F("tenDangNhap", "Tên đăng nhập", required: true, lockOnEdit: true),
                F("soDienThoai", "Số điện thoại", placeholder: "09xx xxx xxx"),
                F("vaiTro", "Vai trò", type: "select", required: true, options: new List<AdminOption>
                {
                    new AdminOption("Quản trị viên", "Quản trị viên"),
                    new AdminOption("Nhân viên bán hàng", "Nhân viên bán hàng")
                }),
                F("trangThai", "Trạng thái", type: "select", kind: "badge", required: true, options: new List<AdminOption>
                {
                    new AdminOption("Đang làm việc", "Đang làm việc", "status-hoanthanh"),
                    new AdminOption("Đã nghỉ việc", "Đã nghỉ việc", "status-dahuy")
                }),
                F("diaChiNV", "Địa chỉ", col: 12, inTable: false),
                F("matKhau", "Mật khẩu ban đầu", type: "password", inTable: false, onlyOnAdd: true, placeholder: "Tối thiểu 6 ký tự")
            }
        };
    }
}
