using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using DontKnowProjectAPI.Data;
using DontKnowProjectServices;






var builder = WebApplication.CreateBuilder(args);



// -----------------------------
// Database (Oracle MySQL Provider)
// ถ้าใช้ Pomelo ให้เปลี่ยนเป็น UseMySql(...) + ServerVersion.AutoDetect
// -----------------------------
builder.Services.AddDbContext<AppDBContext>(options =>
    options.UseMySQL(builder.Configuration.GetConnectionString("DefaultConnection")!));

// -----------------------------
// Controllers + JSON (กัน loop จาก navigation)
// -----------------------------
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

// ----------------------------- 
// CORS สำหรับ React (Vite) ที่ localhost:5173
// -----------------------------
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()); // เผื่อกรณีต้องส่งคุกกี้/credentials
});

// -----------------------------
// Multipart/Form (จำกัดขนาดอัปโหลด)
// -----------------------------
builder.Services.Configure<FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 20L * 1024 * 1024; // 20 MB
});

// (ทางเลือก) ปรับ Kestrel limit ให้รับ body ใหญ่ขึ้นเวลาทดสอบ local
builder.WebHost.ConfigureKestrel(opts =>
{
    opts.Limits.MaxRequestBodySize = 20L * 1024 * 1024; // 20 MB
});

// -----------------------------
// Response Caching (ใช้ร่วมกับ [ResponseCache] ที่ GetImage)
// -----------------------------
builder.Services.AddResponseCaching();

// -----------------------------
// Authentication (JWT)
// -----------------------------
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "guy",
            ValidAudience = "guy",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes("THIS_is_a_very_strong_SECRET_key@2025!!!"))
        };
    });


// -----------------------------
// Swagger + Bearer Auth
// -----------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "DontKnow", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: 'Bearer {token}'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme, Id = "Bearer"
                },
                Scheme = "Bearer",
                Name = "Authorization",
                In = ParameterLocation.Header
            },
            new List<string>()
        }
    });
});

builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();




var app = builder.Build();



using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDBContext>();
    Console.WriteLine("=== DB INFO ===");
    Console.WriteLine($"Provider : {db.Database.ProviderName}");
    Console.WriteLine($"ConnStr  : {db.Database.GetDbConnection().ConnectionString}");
    Console.WriteLine("================");
    await db.Database.MigrateAsync(); // apply migrations อัตโนมัติ
}


// -----------------------------
// Middlewares
// -----------------------------
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();            // serve swagger.json
    app.UseSwaggerUI(c =>        // serve swagger UI
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "DontKnow v1");
        c.RoutePrefix = "swagger";
    });
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();        // เผื่ออนาคตมี static (เช่นโลโก้ ฯลฯ)

app.UseRouting();

app.UseCors("AllowReactApp");

app.UseAuthentication();
app.UseAuthorization();

app.UseResponseCaching();    // ให้มีผลกับ [ResponseCache]

app.MapControllers();

// ถ้าไม่ได้ใช้ MVC view route สามารถตัด block นี้ออกได้
// app.MapControllerRoute(
//     name: "default",
//     pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
