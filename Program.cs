using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EgitimPlatformu.Data;
using EgitimPlatformu.Models.Entities;
using EgitimPlatformu.Services.Abstract; // Servis arayüzlerini ekleyeceðiz
using EgitimPlatformu.Services.Concrete; // Servis implementasyonlarýný ekleyeceðiz
using EgitimPlatformu.Hubs; // SignalR Hub'ýný ekleyeceðiz

var builder = WebApplication.CreateBuilder(args);

// Veritabaný baðlantý dizesini al
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Servislerin Dependency Injection (DI) ile eklenmesi

// 1. Entity Framework Core ve DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.MaxRequestBodySize = null; // Sýnýrý tamamen kaldýrýr VEYA örneðin 1GB için: 1073741824
});


// 2. ASP.NET Core Identity
builder.Services.AddIdentity<User, IdentityRole>(options => // User entity'mizi kullanacaðýz
{
    // Þifre ayarlarý
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequiredUniqueChars = 1;

    // Kilitleme ayarlarý
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // Kullanýcý ayarlarý
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false; // E-posta onayý þimdilik kapalý, istenirse açýlabilir
    options.SignIn.RequireConfirmedEmail = false;
    options.SignIn.RequireConfirmedPhoneNumber = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders(); // Þifre sýfýrlama, e-posta onayý için token üretir
//.AddDefaultUI(); // Ýsterseniz Identity'nin varsayýlan UI'ýný kullanabilirsiniz, ancak biz özel view'lar yapacaðýz.

// Cookie ayarlarý (Authentication ve Authorization için)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(30); // Oturum süresi
    options.LoginPath = "/Account/Login";         // Giriþ yapýlmamýþsa yönlendirilecek sayfa
    options.AccessDeniedPath = "/Account/AccessDenied"; // Yetkisiz eriþimde yönlendirilecek sayfa
    options.SlidingExpiration = true; // Her istekte cookie süresini uzatýr
});

// 3. MVC Servisleri (Controller ve View'lar için)
builder.Services.AddControllersWithViews(options =>
{
    // Global filtreler eklenebilir, örn: options.Filters.Add<BirFiltre>();
});

// 4. Razor Pages (Identity UI'ýn bazý kýsýmlarý için gerekebilir veya admin paneli için)
builder.Services.AddRazorPages(); // Eðer scaffold edilmiþ Identity UI sayfalarýný kullanmayacaksak bu þart deðil.

// 5. SignalR Servisi
builder.Services.AddSignalR();

// 6. Özel Servislerimiz (Ýþ mantýðý katmaný)
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPaymentService, FakePaymentService>();
builder.Services.AddScoped<IFileService, FileService>(); // Dosya yükleme iþlemleri için (video, resim)
builder.Services.AddScoped<IProgressService, ProgressService>(); 


// 7. HttpContextAccessor (Servisler içinde HttpContext'e eriþim için)
builder.Services.AddHttpContextAccessor();

// AutoMapper (Opsiyonel - Eðer kullanacaksak)
// builder.Services.AddAutoMapper(typeof(Program)); // AutoMapper profillerinin olduðu assembly

var app = builder.Build();

// HTTP Request Pipeline'ýnýn yapýlandýrýlmasý

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage(); // Geliþtirme ortamýnda detaylý hata sayfasý
    app.UseMigrationsEndPoint(); // EF Core migrationlarý için yardýmcý
}
else
{
    app.UseExceptionHandler("/Home/Error"); // Production ortamýnda genel hata sayfasý
    app.UseHsts(); // HTTP Strict Transport Security
}

app.UseHttpsRedirection(); // HTTP isteklerini HTTPS'e yönlendirir
app.UseStaticFiles(); // wwwroot klasöründeki statik dosyalara (CSS, JS, resimler) eriþimi saðlar

app.UseRouting(); // Yönlendirme middleware'i

app.UseAuthentication(); // Kimlik doðrulama middleware'i (Kimsin?)
app.UseAuthorization(); // Yetkilendirme middleware'i (Neler yapabilirsin?)

// Endpoint'lerin (Controller Action'larý, Razor Pages, Hub'lar) tanýmlanmasý
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages(); // Razor Pages için endpoint'ler (eðer kullanýlýyorsa)
app.MapHub<ChatHub>("/chathub"); // SignalR Hub endpoint'i

// Veritabanýný oluþturma ve bekleyen migration'larý uygulama (Opsiyonel - Geliþtirme kolaylýðý için)
// Bu kýsým production'da dikkatli kullanýlmalý veya kaldýrýlmalýdýr.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        context.Database.Migrate(); // Bekleyen migration'larý uygular, DB yoksa oluþturur.

        // Roller ve default admin kullanýcýsý oluþturma (Seed data)
        // Bu iþlemi ayrý bir Seeder class'ýnda yapmak daha düzenli olur.
        var userManager = services.GetRequiredService<UserManager<User>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        await AppDbInitializer.SeedRolesAsync(roleManager);
        await AppDbInitializer.SeedAdminUserAsync(userManager, roleManager, builder.Configuration);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

app.Run();