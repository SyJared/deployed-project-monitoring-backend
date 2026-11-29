using BackgroundServices;
using Data;
using DeploymentChecksInterface;
using Microsoft.EntityFrameworkCore;
using ProjectInterface;
using SDKInterface;
using Security;
using SDKServices;
using Services;
using UserInterfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);
builder.Services.AddControllers();

// Sign-in (JWT) and the rules for who may call what. Every endpoint needs a signed-in user
// unless it is marked [AllowAnonymous].
builder.Services.AddAppJwtAuthentication(builder.Configuration);
builder.Services.AddAppAuthorization();
builder.Services.AddScoped<IProjectAccessService, ProjectAccessService>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddHttpClient<
    IDeploymentChecksService,
    DeploymentChecksService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(15);
    });
builder.Services.AddHostedService<DeploymentMonitoringWorker>();


builder.Services.AddScoped<
    IDeploymentReportService,
    DeploymentReportService>();

builder.Services.AddScoped<IHeartbeatService, HeartbeatService>();
builder.Services.AddGitHubIntegration();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();