# Orbita — Phase 6: Credentials & Testing

## Current Pricing (Updated)

| Plan | Price | Chars/mo | Providers | Provider Caps |
|------|-------|----------|-----------|---------------|
| Free | $0 | 15K (once) | Azure | — |
| Basic | $3.99/mo | 100K | Azure | — |
| Pro | $11.99/mo | 400K | Azure + Google | Google 125K |
| Elite | $19.99/mo | 900K | Azure + Google + DeepL | Google 175K, DeepL 50K |

### Credit Packs
| Provider | Starter (100K) | Growth (500K) | Enterprise (2M) |
|----------|---------------|---------------|-----------------|
| Azure | $3.99 | $14.99 | $49.99 |
| Google | $5.99 | $19.99 | $69.99 |
| DeepL | $6.99 | $24.99 | $89.99 |

## Prerequisites
- Discord account re-enabled and working

---

## Step 1: Discord Setup
1. Go to https://discord.com/developers/applications
2. Create new application named "Orbita"
3. Collect three values:
   - **Application ID** (General Information page) → `Web/appsettings.json` → `Discord:ClientId`
   - **Client Secret** (OAuth2 page, reset if needed) → `Web/appsettings.json` → `Discord:ClientSecret`
   - **Bot Token** (Bot page, reset token) → `BotWorker/appsettings.json` → `Discord:BotToken`
4. OAuth2 → Add redirect URL: `https://localhost:5001/signin-discord`
5. Bot → Enable Privileged Gateway Intents:
   - Server Members Intent
   - Message Content Intent
6. Generate bot invite URL with scopes: `bot`, `applications.commands`
   - Permissions: Send Messages, Manage Webhooks, Read Message History, Add Reactions

## Step 2: Azure Translator
1. Go to https://portal.azure.com
2. Create resource: **Translator** (Cognitive Services)
3. Pricing tier: **F0 (Free)** — 2M chars/month
4. Once created, go to Keys and Endpoint
5. Copy **Key 1** and **Region**
6. Set in BOTH appsettings.json:
   ```json
   "TranslationProviders": {
     "Azure": {
       "SubscriptionKey": "<Key 1>",
       "Region": "<region, e.g. eastus>"
     }
   }
   ```

## Step 3: DeepL API
1. Go to https://www.deepl.com/pro-api
2. Sign up for **DeepL API Free** — 500K chars/month
3. Go to account → API keys → copy key
4. Set in BOTH appsettings.json:
   ```json
   "TranslationProviders": {
     "DeepL": {
       "ApiKey": "<your-key>",
       "UseFreeApi": true
     }
   }
   ```

## Step 4: Google Cloud Translate
1. Go to https://console.cloud.google.com
2. Create or select a project
3. Enable **Cloud Translation API**
4. Go to APIs & Services → Credentials → Create API Key
5. (Optional) Restrict key to Cloud Translation API only
6. Set in BOTH appsettings.json:
   ```json
   "TranslationProviders": {
     "Google": {
       "ApiKey": "<your-key>"
     }
   }
   ```

## Step 5: Testing Checklist

### Web App
- [ ] `dotnet run` the Web project
- [ ] Navbar shows Home, Features, Pricing, Setup, (Dashboard if logged in)
- [ ] `/Home/Features` renders feature cards + comparison table
- [ ] `/Home/Pricing` renders 4 plan cards + credit pack grid
- [ ] `/Home/Setup` renders 3-step guide + FAQ
- [ ] `/Home/Error` renders styled error page with request ID
- [ ] Discord OAuth login works (redirects, creates session)
- [ ] `/api/metrics/usage` returns JSON with tenant plan/credit data
- [ ] `/api/metrics/translations?days=30` returns provider-grouped stats
- [ ] `/api/metrics/errors?limit=50` returns recent error logs

### BotWorker
- [ ] `dotnet run` the BotWorker project
- [ ] Bot connects and logs guild count
- [ ] Slash commands registered (check Discord client for /orbita-* commands)
- [ ] `/orbita-help` responds with usage guide embed
- [ ] `/orbita-setup` shows server configuration embed
- [ ] `/orbita-stats` shows plan usage + credit balances
- [ ] `/orbita-language` shows current default language
- [ ] `/orbita-language code:es` updates default language

### Translation Providers
- [ ] React with 🇫🇷 on a message → Azure translates to French
- [ ] React with 🇩🇪 on a message → translation appears via webhook
- [ ] React with 🇯🇵 on a message → Japanese translation works
- [ ] TranslationLog entry created in database after each translation
- [ ] If Azure key missing/invalid → returns error gracefully, no crash
- [ ] If rate limited (429) → logged and returns failure result
- [ ] Fallback routing works (if provider fails, tries next on Pro/Elite plans)
