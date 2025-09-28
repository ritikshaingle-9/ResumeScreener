using Microsoft.AspNetCore.Http.Features; // 👈 for upload size
using Microsoft.EntityFrameworkCore;      // 👈 for DbContext
using ResumeScreener.Data;                // 👈 for ApplicationDbContext
using ResumeScreener.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// --- Register your Resume Parser & Scorer services ---
builder.Services.AddSingleton<IResumeParser, ResumeParser>();
builder.Services.AddSingleton<IResumeScorer, ResumeScorer>();

// --- Register ApplicationDbContext ---
// Using InMemory database for testing, change to SQL Server in production
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseInMemoryDatabase("ResumeScreenerDB"));

// ✅ Allow up to 50 MB uploads (change as needed)
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 50 * 1024 * 1024; // 50 MB
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

// Map default controller route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
