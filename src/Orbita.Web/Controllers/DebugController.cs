using Microsoft.AspNetCore.Mvc;
using Orbita.Core.Interfaces;
using Orbita.Web.Models;

namespace Orbita.Web.Controllers;

public class DebugController : Controller
{
    private readonly ITranslationRouter _translationRouter;
    private readonly IHostEnvironment _env;

    public DebugController(ITranslationRouter translationRouter, IHostEnvironment env)
    {
        _translationRouter = translationRouter;
        _env = env;
    }

    [HttpGet]
    public IActionResult Translate()
    {
        if (!_env.IsDevelopment())
            return NotFound();

        return View(new DebugTranslateViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Translate(DebugTranslateViewModel model)
    {
        if (!_env.IsDevelopment())
            return NotFound();

        if (string.IsNullOrWhiteSpace(model.InputText))
        {
            ModelState.AddModelError(nameof(model.InputText), "Text is required.");
            return View(model);
        }

        var result = await _translationRouter.TranslateAsync(
            tenantId: 1,
            text: model.InputText,
            targetLanguage: model.TargetLanguage);

        model.TranslatedText = result.TranslatedText;
        model.DetectedSourceLanguage = result.DetectedSourceLanguage;
        model.Provider = result.ProviderUsed.ToString();
        model.LatencyMs = result.LatencyMs;
        model.CharacterCount = result.CharacterCount;
        model.Success = result.Success;
        model.ErrorMessage = result.ErrorMessage;

        return View(model);
    }

    [HttpGet]
    public IActionResult Dashboard()
    {
        if (!_env.IsDevelopment())
            return NotFound();

        // Set debug tenant in session so Dashboard controller works
        HttpContext.Session.SetString("TenantId", "1");
        return RedirectToAction("Index", "Dashboard");
    }
}
