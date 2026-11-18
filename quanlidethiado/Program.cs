using System.Globalization;
using Microsoft.AspNetCore.Localization;
using DAL;
using BUS;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrEmpty(connectionString))
{
    DatabaseHelper.SetConnectionString(connectionString);
}

// Đăng ký tầng DAL (ADO.NET)
builder.Services.AddScoped<NguoiDungDAL>();
builder.Services.AddScoped<DanhMucDAL>();
builder.Services.AddScoped<CauHoiDAL>();
builder.Services.AddScoped<MaTranDAL>();
builder.Services.AddScoped<DeThiDAL>();

// Đăng ký tầng BUS (Nghiệp vụ)
builder.Services.AddScoped<INguoiDungBUS, NguoiDungBUS>();
builder.Services.AddScoped<IDanhMucBUS, DanhMucBUS>();
builder.Services.AddScoped<ICauHoiBUS, CauHoiBUS>();
builder.Services.AddScoped<IMaTranBUS, MaTranBUS>();
builder.Services.AddScoped<IDeThiBUS, DeThiBUS>();
builder.Services.AddScoped<IAdminBUS, AdminBUS>();
builder.Services.AddScoped<INhatKyBUS, NhatKyBUS>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddSingleton<ILoginLockoutService, LoginLockoutService>();

var app = builder.Build();

var defaultCulture = new CultureInfo("en-US");
var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(defaultCulture),
    SupportedCultures = new List<CultureInfo> { defaultCulture },
    SupportedUICultures = new List<CultureInfo> { defaultCulture }
};
app.UseRequestLocalization(localizationOptions);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
