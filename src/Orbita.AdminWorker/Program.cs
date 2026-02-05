using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Orbita.BotCommon.Extensions;
using Orbita.BotCommon.Handlers;
using Orbita.AdminWorker.Handlers;
using Orbita.AdminWorker.Services;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDiscordClient(builder.Configuration, connectionString);

builder.Services.AddSingleton<GuildEventHandler>();
builder.Services.AddSingleton<AuditEventHandler>();
builder.Services.AddSingleton<AdminSlashCommandHandler>();
builder.Services.AddHostedService<AdminWorkerHostedService>();

var host = builder.Build();
host.Run();
