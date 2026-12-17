using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.StaticFiles;
using Website_BánNộiThất_XML.Data;
using Website_BánNộiThất_XML.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// Đăng ký tầng Data (ADO.NET) & Services (XML, Chatbot)
builder.Services.AddSingleton<DbFactories>();
builder.Services.AddScoped<Db>();
builder.Services.AddScoped<TableService>();
builder.Services.AddScoped<FurnitureRepository>();
builder.Services.AddScoped<XmlPathHelper>();
builder.Services.AddScoped<XmlDocumentService>();
builder.Services.AddScoped<XDocumentService>();
builder.Services.AddScoped<DatabaseInitService>();
builder.Services.AddScoped<DataXmlServices>();
builder.Services.AddScoped<ChatbotService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Hỗ trợ MIME type cho mô hình 3D .glb và .gltf
var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".glb"] = "model/gltf-binary";
contentTypeProvider.Mappings[".gltf"] = "model/gltf+json";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider
});

app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
