using FerreCompara.Api.Middlewares;
using FerreCompara.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Supabase;
using System.Text;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Configurar CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy => 
        policy.SetIsOriginAllowed(origin => true) // Permitir cualquier origen localmente
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

// 2. Configurar Cliente Supabase
var supabaseUrl = builder.Configuration["Supabase:Url"];
var supabaseKey = builder.Configuration["Supabase:ServiceRoleKey"];

var supabaseOptions = new SupabaseOptions
{
    AutoRefreshToken = true
};

builder.Services.AddScoped<Supabase.Client>(_ => 
    new Supabase.Client(supabaseUrl!, supabaseKey, supabaseOptions));

// 3. Configurar JWT de Supabase
var jwtSecret = builder.Configuration["Supabase:JwtSecret"];
var key = Encoding.ASCII.GetBytes(jwtSecret ?? "");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.IncludeErrorDetails = true; // Para ver por qué falla en el header WWW-Authenticate
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Console.WriteLine($"❌ Falló la autenticación: {context.Exception.Message}");
                return Task.CompletedTask;
            }
        };
    });

// 4. Inyección de Dependencias
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IStoreService, StoreService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IExcelParserService, ExcelParserService>();
builder.Services.AddScoped<IColumnMapperService, ColumnMapperService>();
builder.Services.AddScoped<ICatalogUploadService, CatalogUploadService>();
builder.Services.AddScoped<IPedidoService, PedidoService>();

// 5. Controladores y OpenAPI (Nueva versión de Swagger)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Angular espera camelCase: minPrice, maxPrice, etc.
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseCors("AllowAngular");

// Middleware Global de Errores
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

// Orden crítico
// app.UseAuthentication();
// app.UseAuthorization();

app.MapControllers();

app.Run();
