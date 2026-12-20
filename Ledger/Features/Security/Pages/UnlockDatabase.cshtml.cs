using System.ComponentModel.DataAnnotations;
using Ledger.Features.Security.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Ledger.Features.Security.Pages;

/// <summary>
/// Page de déverrouillage de la base de données chiffrée par SQLCipher.
/// </summary>
[AllowAnonymous]
public class UnlockDatabaseModel(IDatabaseEncryptionService encryptionService, IStringLocalizer localizer) : PageModel
{
    [BindProperty]
    [Required(ErrorMessage = "DbEnc.PassphraseRequired")]
    [DataType(DataType.Password)]
    public string Passphrase { get; set; } = string.Empty;

    [BindProperty]
    public bool RememberOnDevice { get; set; } = true;

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? ErrorMessage { get; set; }

    public IActionResult OnGet()
    {
        if (!encryptionService.IsDatabaseLocked())
        {
            return LocalRedirect("~/Accounts");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(Passphrase))
        {
            ErrorMessage = localizer["DbEnc.PassphraseRequired"].Value;
            return Page();
        }

        var success = await encryptionService.UnlockDatabaseAsync(Passphrase, RememberOnDevice);
        if (!success)
        {
            ErrorMessage = localizer["DbEnc.PassphraseIncorrect"].Value;
            return Page();
        }

        if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) && !ReturnUrl.StartsWith("/Security/UnlockDatabase", StringComparison.OrdinalIgnoreCase))
        {
            return LocalRedirect(ReturnUrl);
        }

        return LocalRedirect("~/Accounts");
    }
}
