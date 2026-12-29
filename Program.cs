using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuanLyVLXD.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Kết nối SQL Server bằng EF Core (chuỗi kết nối "CuaHangVLXD" trong appsettings.json)
builder.Services.AddDbContext<CuaHangVLXDContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("CuaHangVLXD")));

// Các truy vấn đọc dữ liệu dùng chung (sản phẩm, dự án, doanh thu...)
builder.Services.AddScoped<CuaHangDuLieu>();

// Đăng nhập bằng cookie + phân quyền theo vai trò (không dùng ASP.NET Core Identity)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "VLXD.DangNhap";
        options.Cookie.HttpOnly = true;                       // JavaScript không đọc được cookie
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/Account/Login";                 // chưa đăng nhập thì chuyển về đây
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";   // không đủ quyền thì chuyển về đây
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        // Mỗi lần truy cập: kiểm tra tài khoản còn hoạt động và vai trò còn đúng trong CSDL
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = KiemTraPhien.KiemTraAsync
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Tạo tài khoản quản trị đầu tiên nếu bảng NHANVIEN đang trống
using (var scope = app.Services.CreateScope())
{
    try
    {
        KhoiTaoDuLieu.TaoQuanTriVienDauTien(scope.ServiceProvider.GetRequiredService<CuaHangVLXDContext>());
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Không kết nối được cơ sở dữ liệu. Kiểm tra chuỗi kết nối trong appsettings.json.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Địa chỉ không tồn tại (404) sẽ hiện trang thông báo thân thiện
app.UseStatusCodePagesWithReExecute("/Home/KhongTimThay");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();   // đọc cookie đăng nhập (phải đặt trước UseAuthorization)
app.UseAuthorization();

// Đường dẫn cho khu vực quản trị (Area Admin): /Admin, /Admin/Dashboard, ...
// Phải đặt TRƯỚC đường dẫn mặc định.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

// Đường dẫn mặc định cho phần khách hàng
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
