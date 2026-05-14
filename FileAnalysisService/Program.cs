using Microsoft.EntityFrameworkCore;
using FileAnalysisService.Data;
using FileAnalysisService.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "File Analysis Service API", Version = "v1" });
});

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Services
builder.Services.AddScoped<IAnalysisService, AnalysisService>();
builder.Services.AddHttpClient();

// Configuration
builder.Services.Configure<FileStoringServiceOptions>(
    builder.Configuration.GetSection("FileStoringService"));

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var dataPath = Path.Combine(app.Environment.ContentRootPath, "data");
    if (!Directory.Exists(dataPath))
    {
        Directory.CreateDirectory(dataPath);
    }
    dbContext.Database.EnsureCreated();
}

app.Run();

