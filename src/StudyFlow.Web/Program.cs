// Composition root: noi DUY NHAT duoc phep noi Web voi Infrastructure (dang ky DI).
// Moi module tu dang ky bang AddXxxModule(); Program.cs tu quet, khong sua khi them module.

using StudyFlow.Infrastructure.Modules;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHealthChecks();
builder.Services.AddStudyFlowModules(
    builder.Configuration,
    StudyFlow.Domain.AssemblyReference.Assembly,
    StudyFlow.Application.AssemblyReference.Assembly,
    StudyFlow.Infrastructure.AssemblyReference.Assembly,
    typeof(Program).Assembly);

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

// Cho WebApplicationFactory<Program> trong Integration.Tests.
public partial class Program;
