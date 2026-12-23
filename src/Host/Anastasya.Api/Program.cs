using Anastasya.Modules.Identity.Infrastructure;
using Anastasya.Shared.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddSharedInfrastructure();
builder.Services.AddIdentityModule();

var app = builder.Build();

app.UseSharedErrorHandling();

app.MapHealthChecks("/health");
app.MapIdentityModule();

app.Run();
