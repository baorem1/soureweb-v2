using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;
using WebKhoaHoc.Services.Logging;

var builder = WebApplication.CreateBuilder(args);

// 1. Cấu hình Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddOpenApi();

// 2. Đăng ký Email Service và MoMo Service
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IMobileRegistrationService, MobileRegistrationService>();
builder.Services.AddScoped<IMobileLoginService, MobileLoginService>();
builder.Services.AddScoped<IMobileGoogleLoginService, MobileGoogleLoginService>();
builder.Services.AddScoped<IMobileCourseCatalogService, MobileCourseCatalogService>();
builder.Services.AddScoped<IMobileOrderService, MobileOrderService>();
builder.Services.AddScoped<IMobileProfileService, MobileProfileService>();
builder.Services.AddScoped<IMobileSupportService, MobileSupportService>();
builder.Services.AddScoped<IMobileAccessTokenService, MobileAccessTokenService>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<PasswordResetOtpHasher>();
builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
builder.Services.AddScoped<IChungChiService, ChungChiService>();
builder.Services.AddScoped<ThongBaoService>();
builder.Services.AddScoped<WebAuditLogWriter>();
builder.Services.AddScoped<WebAuditLogMiddleware>();
builder.Services.AddScoped<PayOSService>();
builder.Services.AddScoped<MaGiamGiaRedemptionService>();
builder.Services.AddScoped<ILuatAIService, LuatAIService>();
builder.Services.AddHttpClient<MoMoService>();
builder.Services.AddHttpClient<IAdminAgentService, GeminiAdminAgentService>(client =>
    client.Timeout = TimeSpan.FromSeconds(45));
builder.Services.AddHttpClient<IFacebookPagePostService, FacebookPagePostService>(client =>
    client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddScoped<IGraduationImageComposer, GraduationImageComposer>();
builder.Services.AddHttpClient("GraduationAvatar", client =>
    client.Timeout = TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false
    });
builder.Services.AddHostedService<FacebookPagePostPublisher>();

// Đăng ký Chatbot OpenRouter
builder.Services.AddHttpClient<IChatbotService, OpenRouterChatbotService>();
builder.Services.AddHttpClient<IMessengerChatbotService, GroqMessengerChatbotService>(client =>
    client.Timeout = TimeSpan.FromSeconds(45));
builder.Services.AddHttpClient<IFacebookMessengerService, FacebookMessengerService>(client =>
    client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.Configure<YouTubeOAuthOptions>(
    builder.Configuration.GetSection(YouTubeOAuthOptions.SectionName));
builder.Services.AddHttpClient("YouTube", client =>
    client.Timeout = TimeSpan.FromMinutes(30));
builder.Services.AddHttpClient<IYouTubeGeminiReplyService, GeminiYouTubeReplyService>(client =>
    client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddScoped<IYouTubeAdminService, YouTubeAdminService>();
builder.Services.AddHostedService<YouTubeAutoReplyWorker>();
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
    options.SignIn.RequireConfirmedEmail = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// 6. CẤU HÌNH ĐĂNG NHẬP GOOGLE
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
var authenticationBuilder = builder.Services.AddAuthentication();
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authenticationBuilder.AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.BackchannelTimeout = TimeSpan.FromSeconds(30);
        options.BackchannelHttpHandler = new SocketsHttpHandler
        {
            ConnectCallback = async (context, cancellationToken) =>
            {
                var client = new TcpClient(AddressFamily.InterNetwork);
                try
                {
                    await client.ConnectAsync(
                        context.DnsEndPoint.Host,
                        context.DnsEndPoint.Port,
                        cancellationToken);
                    return client.GetStream();
                }
                catch
                {
                    client.Dispose();
                    throw;
                }
            }
        };

        options.Events.OnCreatingTicket = (context) =>
        {
            if (context.User.TryGetProperty("picture", out var picture))
            {
                context.Identity?.AddClaim(new Claim("picture", picture.GetString() ?? string.Empty));
            }
            return Task.CompletedTask;
        };

        options.Events.OnRemoteFailure = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("GoogleAuthentication");
            logger.LogError(context.Failure, "Google remote authentication failed.");

            context.HandleResponse();
            context.Response.Redirect(
                context.Request.PathBase.Add("/Auth/GoogleLoginFailed").ToString());
            return Task.CompletedTask;
        };
    });
}

var mobileJwtSecret = builder.Configuration["MobileAuth:JwtSecret"];
if (!string.IsNullOrWhiteSpace(mobileJwtSecret) &&
    Encoding.UTF8.GetByteCount(mobileJwtSecret) >= 32)
{
    var mobileJwtIssuer = builder.Configuration["MobileAuth:Issuer"] ?? MobileAuthDefaults.Issuer;
    var mobileJwtAudience = builder.Configuration["MobileAuth:Audience"] ?? MobileAuthDefaults.Audience;
    var mobileSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(mobileJwtSecret));

    authenticationBuilder.AddJwtBearer(MobileAuthDefaults.BearerScheme, options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = mobileSigningKey,
            ValidateIssuer = true,
            ValidIssuer = mobileJwtIssuer,
            ValidateAudience = true,
            ValidAudience = mobileJwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
}

// Cấu hình đường dẫn khi chưa đăng nhập
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/";
    options.AccessDeniedPath = "/Home/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
});

builder.Services.AddControllersWithViews();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.KnownProxies.Add(IPAddress.Loopback);
    options.KnownProxies.Add(IPAddress.IPv6Loopback);

    foreach (var configuredProxy in builder.Configuration
                 .GetSection("ForwardedHeaders:KnownProxies")
                 .Get<string[]>() ?? [])
    {
        if (!IPAddress.TryParse(configuredProxy, out var proxyAddress))
        {
            throw new InvalidOperationException(
                $"ForwardedHeaders:KnownProxies contains an invalid IP address: '{configuredProxy}'.");
        }

        options.KnownProxies.Add(proxyAddress);
    }
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = "Bạn thao tác quá nhanh. Vui lòng chờ rồi thử lại." },
            cancellationToken);
    };

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var path = context.Request.Path;
        var isChatRequest =
            (HttpMethods.IsPost(context.Request.Method) &&
                (path.Equals("/Support/send", StringComparison.OrdinalIgnoreCase) ||
                 path.Equals("/Support/send-image", StringComparison.OrdinalIgnoreCase) ||
                 path.Equals("/Support/new", StringComparison.OrdinalIgnoreCase))) ||
            (HttpMethods.IsGet(context.Request.Method) &&
                path.Equals("/Support/current", StringComparison.OrdinalIgnoreCase));

        if (!isChatRequest)
            return RateLimitPartition.GetNoLimiter("not-support-chat");

        var remoteIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(remoteIp, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    options.AddPolicy("support-chat", context =>
    {
        context.Session.SetString("support-chat", "1");
        return RateLimitPartition.GetFixedWindowLimiter(context.Session.Id, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 8,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    options.AddPolicy("auth-email", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("mobile-support-chat", context =>
    {
        var userKey = context.User.FindFirst("sub")?.Value ??
            context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
            context.Connection.RemoteIpAddress?.ToString() ??
            "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            userKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});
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

    if (!await dbContext.LuatAIs.AnyAsync())
    {
        dbContext.LuatAIs.AddRange(
            new LuatAI
            {
                TenLuat = "Giọng điệu",
                PhamVi = "Mọi hội thoại",
                ThuTuUuTien = 10,
                NoiDung = "Trả lời bằng tiếng Việt, lịch sự, ngắn gọn, thân thiện và dễ hiểu."
            },
            new LuatAI
            {
                TenLuat = "Phạm vi hỗ trợ",
                PhamVi = "CSKH",
                ThuTuUuTien = 20,
                NoiDung = "Chỉ tư vấn về khóa học, đăng ký, thanh toán, học tập và chính sách của website."
            },
            new LuatAI
            {
                TenLuat = "Chuyển nhân viên",
                PhamVi = "CSKH",
                ThuTuUuTien = 30,
                NoiDung = "Nếu khách yêu cầu hoàn tiền, khiếu nại hoặc câu hỏi vượt phạm vi, hãy xin lỗi, giải thích ngắn gọn và đề nghị chuyển nhân viên."
            });
        await dbContext.SaveChangesAsync();
    }

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    var usersWithoutLockout = await dbContext.Users
        .Where(user => !user.LockoutEnabled)
        .ToListAsync();
    if (usersWithoutLockout.Count > 0)
    {
        foreach (var user in usersWithoutLockout)
        {
            user.LockoutEnabled = true;
        }
        await dbContext.SaveChangesAsync();
    }

    string[] roleNames = { "Admin", "Student" };
    foreach (var roleName in roleNames)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    var adminEmail = app.Configuration["InitialAdmin:Email"];
    var adminPassword = app.Configuration["InitialAdmin:Password"];
    if (app.Environment.IsDevelopment() &&
        string.IsNullOrWhiteSpace(adminEmail) &&
        string.IsNullOrWhiteSpace(adminPassword))
    {
        adminEmail = "admin@edutech.com";
        adminPassword = "Admin@123";
    }

    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            var newAdmin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                HoTen = "Quản Trị Viên",
                AnhDaiDien = "",
                NgayTao = DateTime.Now,
                EmailConfirmed = true
            };

            var createAdminResult = await userManager.CreateAsync(newAdmin, adminPassword);
            if (!createAdminResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không tạo được tài khoản Admin khởi tạo: {string.Join("; ", createAdminResult.Errors.Select(error => error.Description))}");
            }

            adminUser = newAdmin;
        }

        if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            var addAdminRoleResult = await userManager.AddToRoleAsync(adminUser, "Admin");
            if (!addAdminRoleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không gán được quyền Admin cho tài khoản khởi tạo: {string.Join("; ", addAdminRoleResult.Errors.Select(error => error.Description))}");
            }
        }
    }
    else if (!string.IsNullOrWhiteSpace(adminEmail) || !string.IsNullOrWhiteSpace(adminPassword))
    {
        throw new InvalidOperationException("Phải cấu hình đồng thời InitialAdmin:Email và InitialAdmin:Password.");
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

    if (app.Environment.IsDevelopment())
    {
        var demoEmail = "student@edutech.com";
        var demoUser = await userManager.FindByEmailAsync(demoEmail);
        if (demoUser == null)
        {
            demoUser = new ApplicationUser { UserName = demoEmail, Email = demoEmail, HoTen = "Học viên mẫu", AnhDaiDien = "", EmailConfirmed = true, NgayTao = DateTime.Now };
            var result = await userManager.CreateAsync(demoUser, "Student@123");
            if (result.Succeeded)
                await userManager.AddToRoleAsync(demoUser, "Student");
            else
                app.Logger.LogWarning("Không tạo được tài khoản học viên mẫu: {Errors}", string.Join("; ", result.Errors.Select(error => error.Description)));
        }
        if (demoUser != null && khoaHocMau != null && !await dbContext.DangKyKhoaHocs.AnyAsync(d => d.UserId == demoUser.Id && d.KhoaHocId == khoaHocMau.Id))
        {
            dbContext.DangKyKhoaHocs.Add(new DangKyKhoaHoc { UserId = demoUser.Id, KhoaHocId = khoaHocMau.Id });
            await dbContext.SaveChangesAsync();
        }
    }
}

// Cấu hình HTTP request pipeline.
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/uploads/khoahoc/videos", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<WebAuditLogMiddleware>();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Run();