using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Orbita.BotCommon.Extensions;
using Orbita.BotCommon.Handlers;
using Orbita.CommunityWorker.Handlers;
using Orbita.CommunityWorker.Services;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDiscordClient(builder.Configuration, connectionString);

builder.Services.AddSingleton<AutoModHandler>();
builder.Services.AddSingleton<CustomCommandHandler>();
builder.Services.AddSingleton<LevelingHandler>();
builder.Services.AddSingleton<WelcomeLeaveHandler>();
builder.Services.AddSingleton<StarboardHandler>();
builder.Services.AddSingleton<ReactionRoleHandler>();
builder.Services.AddSingleton<CommunitySlashCommandHandler>();
builder.Services.AddHostedService<CommunityWorkerHostedService>();

var host = builder.Build();
host.Run();
