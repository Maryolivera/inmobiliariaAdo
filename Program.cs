using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Agrega el soporte para controladores y vistas MVC.
builder.Services.AddControllersWithViews();

// Registra el servicio para comprobar la conexión con la base de datos.
builder.Services.AddSingleton<InmobiliariaAdo.Data.Db>();

// Registra los repositorios utilizados por la aplicación.
builder.Services.AddScoped<InmobiliariaAdo.Data.PropietarioRepositorio>();
builder.Services.AddScoped<InmobiliariaAdo.Data.InquilinoRepositorio>();
builder.Services.AddScoped<InmobiliariaAdo.Data.ContratoRepositorio>();
builder.Services.AddScoped<InmobiliariaAdo.Data.InmuebleRepositorio>();
builder.Services.AddScoped<InmobiliariaAdo.Data.PagoRepositorio>();
builder.Services.AddScoped<InmobiliariaAdo.Data.UsuarioRepositorio>();
builder.Services.AddScoped<InmobiliariaAdo.Data.TipoInmuebleRepositorio>();

// Agrega el almacenamiento en memoria necesario para las sesiones.
builder.Services.AddDistributedMemoryCache();

// Configura la duración y las propiedades de la sesión.
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Configura la autenticación mediante cookies.
builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = ".Inmobiliaria.Auth";
        options.LoginPath = "/Cuenta/Login";
        options.AccessDeniedPath = "/Cuenta/Denegado";
        options.LogoutPath = "/Cuenta/Logout";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(120);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite =
            Microsoft.AspNetCore.Http.SameSiteMode.Lax;
    });

// Configura las políticas de autorización según el rol del usuario.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        "EsAdmin",
        policy => policy.RequireRole("Administrador"));

    options.AddPolicy(
        "EsEmpleado",
        policy => policy.RequireRole(
            "Empleado",
            "Administrador"));
});

// Construye la aplicación con los servicios configurados.
var app = builder.Build();

// Configura el manejo de errores fuera del entorno de desarrollo.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Redirige las solicitudes HTTP hacia HTTPS.
app.UseHttpsRedirection();

// Permite servir archivos estáticos desde wwwroot.
app.UseStaticFiles();

// Habilita el sistema de rutas de la aplicación.
app.UseRouting();

// Habilita las sesiones antes de la autenticación y autorización.
app.UseSession();

// Habilita la identificación del usuario mediante cookies.
app.UseAuthentication();

// Habilita el control de acceso según roles y políticas.
app.UseAuthorization();

// Configura la ruta predeterminada de los controladores.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Inicia la ejecución de la aplicación.
app.Run();