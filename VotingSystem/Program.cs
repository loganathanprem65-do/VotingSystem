using Microsoft.EntityFrameworkCore;
using VotingSystem.Data;
using VotingSystem.Hubs;

var builder = WebApplication.CreateBuilder(args);

// ? Razor Pages & SignalR
builder.Services.AddRazorPages();
builder.Services.AddSignalR();

// ? PostgreSQL Database Connection
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ? CORS Policy for SignalR (Allows all)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyHeader()
               .AllowAnyMethod()
               .AllowCredentials()
               .SetIsOriginAllowed(_ => true);
    });
});

var app = builder.Build();

// ? Middleware
app.UseStaticFiles();
app.UseRouting();
app.UseCors("AllowAll");
app.UseAuthorization();

// ? Map Pages, Hubs & API Controllers
app.MapRazorPages();
app.MapHub<VoteHub>("/votingHub");
app.MapControllers(); // <-- ADD THIS LINE

app.Run();
