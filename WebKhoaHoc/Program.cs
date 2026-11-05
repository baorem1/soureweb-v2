using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Cấu hình Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Đăng ký Email Service và MoMo Service
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddHttpClient<MoMoService>();
builder.Services.AddHttpClient<IAdminAgentService, AzureAdminAgentService>();

// Đăng ký Chatbot OpenRouter
builder.Services.AddHttpClient<IChatbotService, OpenRouterChatbotService>();
builder.Services.AddHttpClient<IMessengerChatbotService, GroqMessengerChatbotService>(client =>
    client.Timeout = TimeSpan.FromSeconds(45));
builder.Services.AddHttpClient<IFacebookMessengerService, FacebookMessengerService>(client =>
    client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<SupportReplyProcessor>();
builder.Services.AddSingleton<SupportReplyQueue>();
builder.Services.AddSingleton<ISupportReplyQueue>(services => services.GetRequiredService<SupportReplyQueue>());
builder.Services.AddHostedService<SupportReplyQueue>(services => services.GetRequiredService<SupportReplyQueue>());

// 3. Đăng ký Background Service (Máy quét đơn treo)
builder.Services.AddHostedService<DonHangTreoCleaner>();

// 4. Cấu hình Session
builder.Services.AddSession(options => {
    options.IdleTimeout = TimeSpan.FromMinutes(15);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// 5. CẤU HÌNH IDENTITY
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options => {
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// 6. CẤU HÌNH ĐĂNG NHẬP GOOGLE
builder.Services.AddAuthentication()
.AddGoogle(options =>
{
    options.ClientId = builder.Configuration["Authentication:Google:ClientId"];
    options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
    options.BackchannelTimeout = TimeSpan.FromMinutes(2);

    options.Events.OnCreatingTicket = (context) =>
    {
        if (context.User.TryGetProperty("picture", out var picture))
        {
            context.Identity?.AddClaim(new Claim("picture", picture.GetString()));
        }
        return Task.CompletedTask;
    };
});

// Cấu hình đường dẫn khi chưa đăng nhập
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/";
    options.AccessDeniedPath = "/Home/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
});

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient("FacebookAttachment", client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false
});

var app = builder.Build();

// =========================================================================
// TỰ ĐỘNG TẠO ROLE VÀ TÀI KHOẢN ADMIN MẪU
// =========================================================================
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    string[] roleNames = { "Admin", "Student" };
    foreach (var roleName in roleNames)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    // Tạo Admin mẫu
    var adminEmail = "admin@edutech.com";
    var adminPassword = "Admin@123";

    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        var newAdmin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            HoTen = "Quản Trị Viên Tối Cao",
            AnhDaiDien = "",
            NgayTao = DateTime.Now,
            EmailConfirmed = true
        };

        var createAdminResult = await userManager.CreateAsync(newAdmin, adminPassword);
        if (createAdminResult.Succeeded)
        {
            await userManager.AddToRoleAsync(newAdmin, "Admin");
        }
    }

    // Dữ liệu mẫu để có thể kiểm thử lộ trình học tuần tự ngay sau khi chạy ứng dụng.
    var danhMucMau = await dbContext.DanhMucs.FirstOrDefaultAsync(d => d.TenDanhMuc == "Lập trình Web");
    if (danhMucMau == null)
    {
        danhMucMau = new DanhMuc { TenDanhMuc = "Lập trình Web", MoTa = "Các khóa học phát triển website", HienThi = true };
        dbContext.DanhMucs.Add(danhMucMau);
        await dbContext.SaveChangesAsync();
    }

    var giangVienMau = await dbContext.GiangViens.FirstOrDefaultAsync(g => g.Email == "giangvien.mau@edutech.com");
    if (giangVienMau == null)
    {
        giangVienMau = new GiangVien { HoTen = "Nguyễn Minh Anh", Email = "giangvien.mau@edutech.com", MoTa = "Giảng viên lập trình Web" };
        dbContext.GiangViens.Add(giangVienMau);
        await dbContext.SaveChangesAsync();
    }

    var khoaHocMau = await dbContext.KhoaHocs
        .Include(k => k.ChuongHocs)
        .ThenInclude(c => c.BaiHocs)
        .FirstOrDefaultAsync(k => k.Slug == "html-css-co-ban-mau");
    if (khoaHocMau == null)
    {
        khoaHocMau = new KhoaHoc
        {
            TenKhoaHoc = "HTML & CSS cơ bản - Học theo lộ trình",
            Slug = "html-css-co-ban-mau",
            MoTaNgan = "Thực hành xây dựng giao diện website từ số 0.",
            MoTaChiTiet = "Khóa học mẫu gồm 2 chương và 6 bài học. Người học phải hoàn thành từng bài trước khi mở bài tiếp theo.",
            GiaGoc = 499000,
            GiaKhuyenMai = 0,
            CapDo = CapDoKhoaHoc.CoBan,
            ThoiLuong = 150,
            TrangThai = true,
            NoiBat = true,
            LaMienPhi = false,
            DanhMucId = danhMucMau.Id,
            GiangVienId = giangVienMau.Id
        };
        khoaHocMau.ChuongHocs = new List<ChuongHoc>
        {
            new ChuongHoc { TenChuong = "Chương 1: Nền tảng HTML", ThuTu = 1, BaiHocs = new List<BaiHoc>
            {
                new BaiHoc { TieuDe = "Bài 1: Làm quen với HTML", ThuTu = 1, ThoiLuong = 20, HocThu = true, VideoUrl = "https://www.youtube.com/watch?v=UB1O30fR-EE", NoiDung = "Tìm hiểu cấu trúc cơ bản của một trang HTML." },
                new BaiHoc { TieuDe = "Bài 2: Các thẻ HTML thông dụng", ThuTu = 2, ThoiLuong = 25, VideoUrl = "https://www.youtube.com/watch?v=salY_Sm6mv4", NoiDung = "Thực hành các thẻ tiêu đề, đoạn văn, liên kết và hình ảnh." },
                new BaiHoc { TieuDe = "Bài 3: Tạo biểu mẫu", ThuTu = 3, ThoiLuong = 25, VideoUrl = "https://www.youtube.com/watch?v=fNcJuPIZ2WE", NoiDung = "Tạo form đăng ký đơn giản với HTML." }
            }},
            new ChuongHoc { TenChuong = "Chương 2: Trang trí với CSS", ThuTu = 2, BaiHocs = new List<BaiHoc>
            {
                new BaiHoc { TieuDe = "Bài 4: CSS selector và màu sắc", ThuTu = 1, ThoiLuong = 25, VideoUrl = "https://www.youtube.com/watch?v=1PnVor36_40", NoiDung = "Áp dụng selector và màu sắc cho trang web." },
                new BaiHoc { TieuDe = "Bài 5: Bố cục Flexbox", ThuTu = 2, ThoiLuong = 30, VideoUrl = "https://www.youtube.com/watch?v=fYq5PXgSsbE", NoiDung = "Sắp xếp thành phần giao diện bằng Flexbox." },
                new BaiHoc { TieuDe = "Bài 6: Bài tập tổng kết", ThuTu = 3, ThoiLuong = 25, VideoUrl = "https://www.youtube.com/watch?v=OXGznpKZ_sA", NoiDung = "Xây dựng landing page hoàn chỉnh từ kiến thức đã học." }
            }}
        };
        dbContext.KhoaHocs.Add(khoaHocMau);
        await dbContext.SaveChangesAsync();
    }

    // Tài khoản mẫu đã sở hữu khóa học để kiểm thử đầy đủ chức năng tiến độ.
    var demoEmail = "student@edutech.com";
    var demoUser = await userManager.FindByEmailAsync(demoEmail);
    if (demoUser == null)
    {
        demoUser = new ApplicationUser { UserName = demoEmail, Email = demoEmail, HoTen = "Học viên mẫu", AnhDaiDien = "", EmailConfirmed = true, NgayTao = DateTime.Now };
        var result = await userManager.CreateAsync(demoUser, "Student@123");
        if (result.Succeeded) await userManager.AddToRoleAsync(demoUser, "Student");
    }
    if (demoUser != null && khoaHocMau != null && !await dbContext.DangKyKhoaHocs.AnyAsync(d => d.UserId == demoUser.Id && d.KhoaHocId == khoaHocMau.Id))
    {
        dbContext.DangKyKhoaHocs.Add(new DangKyKhoaHoc { UserId = demoUser.Id, KhoaHocId = khoaHocMau.Id });
        await dbContext.SaveChangesAsync();
    }
}

// Cấu hình HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();