using System.ComponentModel.DataAnnotations;
using Ledger.Features.Settings.Services;
using Ledger.Infrastructure.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Ledger.Features.Settings.Pages;

[Authorize]
public class AppearanceModel(IUiSettingsService uiSettingsService, IStringLocalizer localizer) : PageModel
{
    public List<UiFont> Fonts { get; set; } = new();
    public UiFont ActiveFont { get; set; } = new() { Name = string.Empty, FontFamilyCss = string.Empty };
    public string ActiveFontSize { get; set; } = "14px";
    public string DefaultDisplayMode { get; set; } = "compact";
    public string DefaultPeriod { get; set; } = "current-month";
    public int TransactionsPageSize { get; set; } = UiSettingsService.DefaultTransactionsPageSize;
    public bool ShowKpiCents { get; set; } = true;
    public int DuplicateToleranceDays { get; set; } = 5;
    public int SalaryMonthStartDay { get; set; } = 1;

    [BindProperty]
    public CustomFontInputModel CustomFontInput { get; set; } = new();

    public class CustomFontInputModel
    {
        [Required(ErrorMessage = "Common.Required")]
        [StringLength(80, ErrorMessage = "Common.MaxLength")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Common.Required")]
        [StringLength(200, ErrorMessage = "Common.MaxLength")]
        public string FontFamilyCss { get; set; } = string.Empty;

        [Url(ErrorMessage = "Settings.InvalidFontUrl")]
        [StringLength(500, ErrorMessage = "Common.MaxLength")]
        public string? GoogleFontUrl { get; set; }
    }

    public Task OnGetAsync(CancellationToken cancellationToken = default)
    {
        return LoadDataAsync(cancellationToken);
    }

    private async Task LoadDataAsync(CancellationToken cancellationToken = default)
    {
        Fonts = await uiSettingsService.GetAllFontsAsync(cancellationToken);
        ActiveFont = await uiSettingsService.GetActiveFontAsync(cancellationToken);
        ActiveFontSize = await uiSettingsService.GetFontSizeAsync(cancellationToken);
        DefaultDisplayMode = await uiSettingsService.GetDefaultDisplayModeAsync(cancellationToken);
        DefaultPeriod = await uiSettingsService.GetDefaultPeriodAsync(cancellationToken);
        TransactionsPageSize = await uiSettingsService.GetTransactionsPageSizeAsync(cancellationToken);
        ShowKpiCents = await uiSettingsService.GetShowKpiCentsAsync(cancellationToken);
        DuplicateToleranceDays = await uiSettingsService.GetDuplicateToleranceDaysAsync(cancellationToken);
        SalaryMonthStartDay = await uiSettingsService.GetSalaryMonthStartDayAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostSavePreferencesAsync(Guid fontId,
        string fontSize,
        string displayMode,
        string defaultPeriod,
        int transactionsPageSize,
        bool showKpiCents,
        int duplicateToleranceDays,
        int salaryMonthStartDay = 1, CancellationToken cancellationToken = default)
    {
        await uiSettingsService.SetActiveFontAsync(fontId, cancellationToken);
        await uiSettingsService.SetFontSizeAsync(fontSize, cancellationToken);
        await uiSettingsService.SetDefaultDisplayModeAsync(displayMode, cancellationToken);
        await uiSettingsService.SetDefaultPeriodAsync(defaultPeriod, cancellationToken);
        await uiSettingsService.SetTransactionsPageSizeAsync(transactionsPageSize, cancellationToken);
        await uiSettingsService.SetShowKpiCentsAsync(showKpiCents, cancellationToken);
        await uiSettingsService.SetDuplicateToleranceDaysAsync(duplicateToleranceDays, cancellationToken);
        await uiSettingsService.SetSalaryMonthStartDayAsync(salaryMonthStartDay, cancellationToken);

        TempData["SuccessMessage"] = localizer["Settings.PreferencesSavedSuccess"].Value;
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddCustomFontAsync(CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            await LoadDataAsync(cancellationToken);
            TempData["ErrorMessage"] = localizer["Settings.FontFormInvalid"].Value;
            return Page();
        }

        await uiSettingsService.AddCustomFontAsync(
            CustomFontInput.Name,
            CustomFontInput.FontFamilyCss,
            CustomFontInput.GoogleFontUrl,
            cancellationToken);

        TempData["SuccessMessage"] = localizer["Settings.FontAddedSuccess", CustomFontInput.Name].Value;
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteFontAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (success, errorMessage) = await uiSettingsService.DeleteFontAsync(id, cancellationToken);
        if (!success)
        {
            TempData["ErrorMessage"] = errorMessage ?? localizer["Settings.FontDeleteFailed"].Value;
        }
        else
        {
            TempData["SuccessMessage"] = localizer["Settings.FontDeletedSuccess"].Value;
        }

        return RedirectToPage();
    }
}
