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

// Güvenlik başlıkları (clickjacking ve MIME sniffing koruması)
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

// REST API CSRF koruması: başka bir siteden tarayıcı üzerinden gelen veri değiştiren istekler reddedilir.
// (MVC formları zaten AntiForgery token kullanır. curl/Postman gibi istemciler etkilenmez.)
app.Use(async (context, next) =>
{
    var request = context.Request;
    var isSafeMethod = HttpMethods.IsGet(request.Method)
        || HttpMethods.IsHead(request.Method)
        || HttpMethods.IsOptions(request.Method);

    if (!isSafeMethod && request.Path.StartsWithSegments("/api"))
    {
        var fetchSite = request.Headers["Sec-Fetch-Site"].ToString();
        var origin = request.Headers.Origin.ToString();

        var crossSite = fetchSite.Length > 0 && fetchSite is not ("same-origin" or "none");
        var foreignOrigin = origin.Length > 0
            && !string.Equals(origin, $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase);

        if (crossSite || foreignOrigin)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }

    await next();
});

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
