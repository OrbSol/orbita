using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Orbita.BotCommon.Extensions;
using Orbita.BotCommon.Handlers;
using Orbita.TranslationWorker.Handlers;
using Orbita.TranslationWorker.Services;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDiscordClient(builder.Configuration, connectionString);

builder.Services.AddSingleton<ReactionAddedHandler>();
builder.Services.AddSingleton<DirectMessageHandler>();
builder.Services.AddSingleton<TranslationSlashCommandHandler>();
builder.Services.AddHostedService<TranslationWorkerHostedService>();

var host = builder.Build();
host.Run();
