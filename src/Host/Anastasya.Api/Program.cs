using Anastasya.Modules.Identity.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddIdentityModule();

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapIdentityModule();

app.Run();
