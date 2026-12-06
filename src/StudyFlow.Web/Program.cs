// Composition root: noi DUY NHAT duoc phep noi Web voi Infrastructure (dang ky DI).
// Tu quet module (AddXxxModule) va EF Core duoc them o S0-11.

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

// Cho WebApplicationFactory<Program> trong Integration.Tests.
public partial class Program;
