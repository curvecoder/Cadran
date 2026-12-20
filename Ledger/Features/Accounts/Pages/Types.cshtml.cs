using System.ComponentModel.DataAnnotations;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Accounts.Services;
using Ledger.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Ledger.Features.Accounts.Pages;

[Authorize]
public class TypesModel(
    IAccountTypeService accountTypeService,
    AppDbContext dbContext,
    Ledger.Infrastructure.Configuration.ILocalizedEntityService localizedEntityService,
    IStringLocalizer localizer) : PageModel
{
    public List<TypeItemViewModel> AccountTypes { get; set; } = new();

    public class TypeItemViewModel
    {
        public CustomAccountType Type { get; set; } = new() { Name = string.Empty, Code = string.Empty, UserId = string.Empty };
        public string LocalizedName { get; set; } = string.Empty;
        public int AccountCount { get; set; }
    }

    [BindProperty]
    public TypeInputModel Input { get; set; } = new();

    public class TypeInputModel
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = "Common.Required")]
        [StringLength(100, ErrorMessage = "Common.MaxLength")]
        public string Name { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "Common.MaxLength")]
        public string? Code { get; set; }

        [StringLength(250, ErrorMessage = "Common.MaxLength")]
        public string? Description { get; set; }

        public AccountCategoryGroup CategoryGroup { get; set; } = AccountCategoryGroup.Savings;

        [Required(ErrorMessage = "Common.Required")]
        [RegularExpression("^#([A-Fa-f0-9]{6}|[A-Fa-f0-9]{3})$", ErrorMessage = "Common.InvalidHexColor")]
        public string ColorHex { get; set; } = "#0dcaf0";

        [Required(ErrorMessage = "Common.Required")]
        public string IconName { get; set; } = "bi-piggy-bank";
    }

    public async Task OnGetAsync(CancellationToken cancellationToken = default)
    {
        var allTypes = await accountTypeService.GetAllAccountTypesAsync(cancellationToken);

        // Compter les comptes liés à chaque type
        var counts = await dbContext.BankAccounts
            .Where(a => a.CustomAccountTypeId != null)
            .GroupBy(a => a.CustomAccountTypeId)
            .Select(g => new { TypeId = g.Key ?? Guid.Empty, Count = g.Count() })
            .ToDictionaryAsync(g => g.TypeId, g => g.Count, cancellationToken);

        var currentLang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        var translations = await localizedEntityService.GetTranslationsAsync(
            "CustomAccountType",
            allTypes.Select(t => t.Id),
            "Name",
            currentLang,
            cancellationToken);

        AccountTypes = allTypes.Select(t => new TypeItemViewModel
        {
            Type = t,
            LocalizedName = translations.TryGetValue(t.Id, out var localized) && !string.IsNullOrWhiteSpace(localized) ? localized : t.Name,
            AccountCount = counts.TryGetValue(t.Id, out var count) ? count : 0
        }).ToList();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            await OnGetAsync(cancellationToken);
            return Page();
        }

        var currentLang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        Guid targetId;
        if (Input.Id.HasValue && Input.Id.Value != Guid.Empty)
        {
            var existing = await accountTypeService.GetByIdAsync(Input.Id.Value, cancellationToken);
            if (existing == null)
            {
                TempData["ErrorMessage"] = localizer["AccountTypes.NotFound"].Value;
                return RedirectToPage();
            }

            if (string.Equals(currentLang, "fr", StringComparison.Ordinal))
            {
                existing.Name = Input.Name.Trim();
            }
            existing.Code = Input.Code?.Trim();
            existing.Description = Input.Description?.Trim();
            existing.CategoryGroup = Input.CategoryGroup;
            existing.ColorHex = Input.ColorHex.Trim();
            existing.IconName = Input.IconName.Trim();

            await accountTypeService.UpdateAsync(existing, cancellationToken);
            targetId = existing.Id;
            TempData["SuccessMessage"] = localizer["AccountTypes.UpdatedSuccess", Input.Name.Trim()].Value;
        }
        else
        {
            var newType = new CustomAccountType
            {
                UserId = string.Empty,
                Name = Input.Name.Trim(),
                Code = Input.Code?.Trim(),
                Description = Input.Description?.Trim(),
                CategoryGroup = Input.CategoryGroup,
                ColorHex = Input.ColorHex.Trim(),
                IconName = Input.IconName.Trim(),
                IsSystem = false
            };

            await accountTypeService.CreateAsync(newType, cancellationToken);
            targetId = newType.Id;
            TempData["SuccessMessage"] = localizer["AccountTypes.CreatedSuccess", newType.Name].Value;
        }

        // Sauvegarde de la traduction pour la langue courante
        await localizedEntityService.SetTranslationAsync("CustomAccountType", targetId, "Name", currentLang, Input.Name.Trim(), cancellationToken);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (success, errorMessage) = await accountTypeService.DeleteAsync(id, cancellationToken);
        if (!success)
        {
            TempData["ErrorMessage"] = errorMessage ?? localizer["AccountTypes.DeleteFailed"].Value;
        }
        else
        {
            TempData["SuccessMessage"] = localizer["AccountTypes.DeletedSuccess"].Value;
        }

        return RedirectToPage();
    }
}
