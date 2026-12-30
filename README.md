# Website quản lý cửa hàng vật liệu xây dựng

Đồ án chuyên ngành, Khoa Công nghệ Thông tin, Trường Kỹ thuật và Công nghệ.

- Sinh viên thực hiện: Huỳnh Thiên Sơn
- MSSV: 110123235
- Lớp: DA23TTA
- Giảng viên hướng dẫn: TS. Nguyễn Trần Diễm Hạnh
- Email: thiensonhuynh58@gmail.com
- Điện thoại: 0777 671 149

## Giới thiệu

Website giúp cửa hàng vật liệu xây dựng giới thiệu sản phẩm và quản lý việc bán hàng theo từng dự án của khách hàng. Mỗi dự án là một đơn hàng, có thể giao hàng và thanh toán nhiều lần.

## Chức năng

Khách hàng:

- Đăng ký, đăng nhập, đổi thông tin tài khoản
- Xem, tìm kiếm và lọc sản phẩm
- Thêm sản phẩm vào giỏ hàng, đặt hàng theo dự án
- Theo dõi tình trạng giao hàng và thanh toán của dự án

Nhân viên bán hàng:

- Xem danh mục, sản phẩm và khách hàng
- Thêm, sửa dự án và đợt giao hàng
- Ghi nhận khoản thanh toán mới

Quản trị viên:

- Quản lý sản phẩm, nhóm sản phẩm, thương hiệu, nước sản xuất
- Quản lý khách hàng, nhân viên, dự án, giao hàng, thanh toán
- Xem thống kê doanh thu theo quý, theo năm

## Công nghệ sử dụng

- C#, ASP.NET Core MVC (.NET 8)
- Entity Framework Core 8
- SQL Server
- Bootstrap 5, JavaScript, Chart.js

## Tổ chức thư mục

- `thesis`: tài liệu của đồ án
  - `doc`: báo cáo và đề cương dạng Word
  - `pdf`: báo cáo dạng PDF
  - `abs`: slide báo cáo
- `Areas`, `Controllers`, `Data`, `Models`, `Views`, `wwwroot`: mã nguồn website
- `CUAHANGVLXD.bak`, `SqlVLXD.sql`: cơ sở dữ liệu

## Cách chạy

1. Cài Visual Studio 2022 (có .NET 8), SQL Server 2022 và SQL Server Management Studio.
2. Tạo cơ sở dữ liệu `CUAHANGVLXD` theo một trong hai cách:
   - Cách 1 (có sẵn dữ liệu): phục hồi file `CUAHANGVLXD.bak`. Trong SQL Server Management Studio, bấm chuột phải vào Databases, chọn Restore Database, chọn Device rồi chọn file này. Cần SQL Server 2022 trở lên.
   - Cách 2 (chưa có dữ liệu): mở file `SqlVLXD.sql` rồi bấm Execute để tạo các bảng.
3. Mở file `QuanLyVLXD.sln` bằng Visual Studio.
4. Mở `appsettings.json`, sửa phần `Server=` trong chuỗi kết nối thành tên SQL Server trên máy của bạn.
5. Chọn profile `https` rồi bấm F5. Website chạy ở địa chỉ `https://localhost:7009`, trang quản trị ở `https://localhost:7009/Admin`.

Nếu tạo cơ sở dữ liệu theo cách 2, lần chạy đầu tiên website tự tạo tài khoản quản trị viên: tên đăng nhập `admin`, mật khẩu `Admin@123`. Nên đổi mật khẩu sau khi đăng nhập.
