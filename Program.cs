using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using WebBanNongSanXML.Services;

var builder = WebApplication.CreateBuilder(args);

// Add MVC + UTF-8 Unicode HtmlEncoder + Session + DI Services
builder.Services.Configure<WebEncoderOptions>(options =>
{
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All);
});
builder.Services.AddControllersWithViews(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();

builder.Services.AddSingleton<DatabaseInitializer>();
builder.Services.AddScoped<SqlRepository>();
builder.Services.AddScoped<XmlHelperService>();
builder.Services.AddScoped<XmlSyncService>();
builder.Services.AddScoped<ChatbotService>();
builder.Services.AddScoped<CartService>();

var app = builder.Build();

// Tự động khởi tạo SQL Server Database & đồng bộ sẵn toàn bộ file XML vào wwwroot/xml_data/
using (var scope = app.Services.CreateScope())
{
    var dbInit = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    dbInit.EnsureDatabaseInitialized();

    var xmlSync = scope.ServiceProvider.GetRequiredService<XmlSyncService>();
    xmlSync.SyncAllDbToXml();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
