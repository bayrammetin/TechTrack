using TechTrack.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC + REST API servisleri
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

// PostgreSQL rol bağlamı ve Npgsql veri servisi
builder.Services.AddScoped<RoleContext>();
builder.Services.AddScoped<IPostgresDataService, PostgresDataService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
