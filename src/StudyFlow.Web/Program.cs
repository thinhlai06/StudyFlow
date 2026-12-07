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

// Production (va moi moi truong khac Development) hien trang loi than thien, khong lo stack trace.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/loi/500");
}

app.UseStatusCodePagesWithReExecute("/loi/{0}");
app.UseStaticFiles();
app.UseRouting();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

// Cho WebApplicationFactory<Program> trong Integration.Tests.
public partial class Program;
