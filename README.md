# Orbita

Multi-provider Discord translation bot with modular community features, a web dashboard, and Stripe-powered billing.

## Features

### Translation
- **Flag reactions** — react with a country flag to translate any message
- **Multi-provider** — Azure Translator, Google Cloud Translate, and DeepL with automatic smart fallback
- **Slash commands** — on-demand translation, stats, and configuration
- **Glossary** — custom term mappings per server
- **Thread & embed mode** — clean translations in threads or embedded messages
- **Quality voting** — community-driven translation feedback
- **Webhook mimicry** — translations posted under the original author's name/avatar (Pro)

### Bot Modules (pick-N)
Paid bot plans unlock a set number of feature modules. Pro tier gets all four plus premium upgrades.

| Module | Features |
|--------|----------|
| **Community** | Welcome/leave messages (embeds), starboard, reaction roles |
| **Moderation** | Auto-mod with text pattern matching, audit logging |
| **Engagement** | XP/leveling system, level rewards, custom commands |
| **Analytics** | Log channel, live translation stats, channel controls |

### Dashboard
- Guild overview with translation stats
- Per-guild settings, glossary management, and audit log
- Module selection and billing (Stripe integration)
- Admin panel for tenant management

## Architecture

```
Orbita.slnx
  src/
    Orbita.Core            Domain entities, enums, interfaces, extensions
    Orbita.Infrastructure  EF Core (SQL Server), translation services, Stripe
    Orbita.Web             ASP.NET Core MVC dashboard + landing pages
    Orbita.BotWorker       Discord.NET bot worker (handlers, slash commands)
    Orbita.Tests           xUnit + FluentAssertions test suite
```

| Layer | Key Technologies |
|-------|-----------------|
| Runtime | .NET 10 |
| Web | ASP.NET Core MVC, Bootstrap 5 |
| Bot | Discord.NET 3.x |
| Data | Entity Framework Core 10, SQL Server |
| Payments | Stripe.net |
| Resilience | Polly (HTTP retry/circuit breaker), System.Threading.RateLimiting |
| Auth | Discord OAuth2, cookie authentication |
| Tests | xUnit, FluentAssertions, EF Core InMemory |

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (local or remote)
- Discord application with OAuth2 credentials (for authentication)

### Setup

1. **Clone the repo**
   ```bash
   git clone https://github.com/<your-org>/Orbita.git
   cd Orbita
   ```

2. **Configure settings**
   ```bash
   cp src/Orbita.Web/appsettings.Example.json src/Orbita.Web/appsettings.json
   ```
   Fill in your connection string, Discord OAuth credentials, Stripe keys, and translation provider API keys.

3. **Apply migrations**
   ```bash
   dotnet ef database update --project src/Orbita.Infrastructure --startup-project src/Orbita.Web
   ```

4. **Run the web dashboard**
   ```bash
   dotnet run --project src/Orbita.Web
   ```

5. **Run the bot worker** (separate terminal)
   ```bash
   dotnet run --project src/Orbita.BotWorker
   ```

### Running Tests
```bash
dotnet test src/Orbita.Tests
```

## Configuration

All configuration lives in `appsettings.json` (gitignored). See `appsettings.Example.json` for the expected structure.

| Section | Purpose |
|---------|---------|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string |
| `Discord:ClientId` / `ClientSecret` | Discord OAuth2 app credentials |
| `Stripe:SecretKey` / `WebhookSecret` | Stripe billing integration |
| `TranslationProviders:Azure` | Azure Translator subscription key + region |
| `TranslationProviders:Google` | Google Cloud Translation API key |
| `TranslationProviders:DeepL` | DeepL API key |
| `Admin:DiscordUserIds` | Array of Discord user IDs with admin access |

## Pricing Model

Orbita uses two independent subscription categories:

- **Translation** — Free / Starter ($4.99) / Plus ($9.99) / Pro ($14.99) with tiered character limits and provider access
- **Bot Features** — Starter ($4.99, pick 1 module) / Plus ($9.99, pick 2) / Pro ($14.99, all 4 + premium upgrades)
- **Credit Packs** — one-time character packs per provider, available to all users

## License

All rights reserved.
