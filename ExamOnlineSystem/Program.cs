using ExamOnlineSystem.Business.Service;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Middlewares;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages()
    .AddRazorRuntimeCompilation();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IKhoaService, KhoaService>();
builder.Services.AddScoped<INamHocService, NamHocService>();
builder.Services.AddScoped<ILopHocPhanService, LopHocPhanService>();
builder.Services.AddScoped<IBoMonService, BoMonService>();
builder.Services.AddScoped<IHocPhanService, HocPhanService>();
builder.Services.AddScoped<ILopService, LopService>();
builder.Services.AddScoped<ISinhVienService, SinhVienService>();
builder.Services.AddScoped<IDanhMucCauHoiService, DanhMucCauHoiService>();
builder.Services.AddScoped<ICauHoiService, CauHoiService>();
builder.Services.AddScoped<IMucDoKhoService, MucDoKhoService>();
builder.Services.AddScoped<IDeThiService, DeThiService>();
builder.Services.AddScoped<IGiaoVienService, GiaoVienService>();
builder.Services.AddScoped<ILichThiService, LichThiService>();
builder.Services.AddScoped<IKyThiService, KyThiService>();
builder.Services.AddScoped<IDanhMucThiService, DanhMucThiService>();
builder.Services.AddScoped<IChamThiService, ChamThiService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPhanQuyenService, PhanQuyenService>();
builder.Services.AddScoped<IKetQuaThiService, KetQuaThiService>();
builder.Services.AddScoped<IThongKeService, ThongKeService>();
builder.Services.AddSingleton<NguoiDungOnlineTracker>();
// Bảo mật: cảnh báo truy cập bất thường, đăng nhập thất bại, chặn IP
builder.Services.Configure<GiamSatIpOptions>(builder.Configuration.GetSection("GiamSatIp"));
builder.Services.AddSingleton<GiamSatIpTracker>();
builder.Services.AddSingleton<DanhSachChanIp>();
builder.Services.AddScoped<IBaoMatService, BaoMatService>();
builder.Services.AddHostedService<ExamOnlineSystem.Services.LuuCanhBaoIpService>();
builder.Services.AddScoped<ILamBaiService, LamBaiService>();
builder.Services.AddHostedService<ExamOnlineSystem.Services.DongBaiHetGioService>();
// Giám sát thi: tín hiệu từ trang làm bài, nhật ký, ảnh webcam
builder.Services.AddScoped<IGiamSatService, GiamSatService>();
builder.Services.AddSingleton<ExamOnlineSystem.Services.AnhGiamSatStorage>();
builder.Services.AddHostedService<ExamOnlineSystem.Services.TheoDoiKetNoiService>();
builder.Services.AddSingleton<ExamOnlineSystem.Services.HinhAnhCauHoiStorage>();
// Cổng sinh viên: thông báo (tự sinh từ dữ liệu thi) và ảnh đại diện
builder.Services.AddScoped<IThongBaoService, ThongBaoService>();
builder.Services.AddHostedService<ExamOnlineSystem.Services.ThongBaoThiService>();
builder.Services.AddSingleton<ExamOnlineSystem.Services.AnhDaiDienStorage>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ExamOnlineSystem.Services.CongSinhVienContext>();
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequiredUniqueChars = 1;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
// Quên mật khẩu: liên kết đặt lại chỉ dùng được trong 1 giờ (mặc định 1 ngày)
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
    options.TokenLifespan = TimeSpan.FromHours(1));
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<HangDoiEmail>();
builder.Services.AddHostedService<GuiEmailService>();
// Mỗi quyền cấu hình được là một policy trùng tên mã quyền (xem Utility/Quyen.cs)
builder.Services.AddAuthorization(options =>
{
    foreach (var quyen in Quyen.TatCa)
    {
        options.AddPolicy(quyen.Ma, policy => policy.RequireAuthenticatedUser()
            .RequireAssertion(context => context.User.CoQuyen(quyen.Ma)));
    }
});
// Kiểm tra lại security stamp mỗi phút: khóa tài khoản / đổi vai trò có hiệu lực gần như ngay
// (mặc định 30 phút, tài khoản bị khóa vẫn dùng được trang trong suốt thời gian đó)
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));
// Trang đăng nhập nằm trong Area Identity (mặc định của Identity là /Account/Login)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Customer/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// IP bị chặn dừng lại ngay tại đây
app.UseMiddleware<ChanIpMiddleware>();

app.UseHttpsRedirection();
app.UseRouting();

// Đếm request để cảnh báo (sau UseRouting để biết request có gọi tới action hay không)
app.UseMiddleware<GiamSatIpMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

// Theo dõi người đang online (Admin > Thống kê > Người dùng online)
app.UseMiddleware<NguoiDungOnlineMiddleware>();
// Ghi lượt truy cập để thống kê (Admin > Thống kê > Lượt truy cập)
app.UseMiddleware<WebsiteVisitMiddleware>();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{area=Customer}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


// Tạo vai trò + tài khoản Admin mặc định nếu chưa có
await DbInitializer.SeedAsync(app.Services);

app.Run();