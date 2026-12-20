using System.ComponentModel.DataAnnotations;
using Ledger.Features.Security.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Ledger.Features.Security.Pages;

/// <summary>
/// Page de gestion et configuration du chiffrement global SQLite (SQLCipher).
/// Accessible uniquement aux utilisateurs authentifiés.
/// </summary>
[Authorize]
public class DatabaseEncryptionModel(IDatabaseEncryptionService encryptionService, IStringLocalizer localizer) : PageModel
{
    public bool IsEncrypted { get; private set; }
    public bool IsRememberOnDevice { get; private set; }

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [BindProperty]
    public EncryptInputModel EncryptInput { get; set; } = new();

    [BindProperty]
    public ChangePassphraseInputModel ChangePassphraseInput { get; set; } = new();

    [BindProperty]
    public DecryptInputModel DecryptInput { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken = default)
    {
        IsEncrypted = encryptionService.IsDatabaseEncrypted();
        IsRememberOnDevice = await encryptionService.IsRememberOnDeviceEnabledAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostEncryptAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(EncryptInput.NewPassphrase) || EncryptInput.NewPassphrase.Length < 8)
        {
            ErrorMessage = localizer["DbEnc.PassphraseTooShort"].Value;
            return RedirectToPage();
        }

        if (!string.Equals(EncryptInput.NewPassphrase, EncryptInput.ConfirmPassphrase, StringComparison.Ordinal))
        {
            ErrorMessage = localizer["DbEnc.PassphraseMismatch"].Value;
            return RedirectToPage();
        }

        var (success, error) = await encryptionService.EncryptDatabaseAsync(EncryptInput.NewPassphrase, EncryptInput.RememberOnDevice);
        if (success)
        {
            StatusMessage = localizer["DbEnc.EncryptSuccess"].Value;
        }
        else
        {
            ErrorMessage = error ?? localizer["DbEnc.EncryptFailed"].Value;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostChangePassphraseAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ChangePassphraseInput.CurrentPassphrase))
        {
            ErrorMessage = localizer["DbEnc.CurrentPassphraseRequired"].Value;
            return RedirectToPage();
        }

        if (string.IsNullOrWhiteSpace(ChangePassphraseInput.NewPassphrase) || ChangePassphraseInput.NewPassphrase.Length < 8)
        {
            ErrorMessage = localizer["DbEnc.NewPassphraseTooShort"].Value;
            return RedirectToPage();
        }

        if (!string.Equals(ChangePassphraseInput.NewPassphrase, ChangePassphraseInput.ConfirmPassphrase, StringComparison.Ordinal))
        {
            ErrorMessage = localizer["DbEnc.NewPassphraseMismatch"].Value;
            return RedirectToPage();
        }

        var (success, error) = await encryptionService.ChangePassphraseAsync(
            ChangePassphraseInput.CurrentPassphrase,
            ChangePassphraseInput.NewPassphrase,
            ChangePassphraseInput.RememberOnDevice);

        if (success)
        {
            StatusMessage = localizer["DbEnc.RekeySuccess"].Value;
        }
        else
        {
            ErrorMessage = error ?? localizer["DbEnc.RekeyFailed"].Value;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleRememberAsync(bool remember, CancellationToken cancellationToken = default)
    {
        await encryptionService.SetRememberOnDeviceAsync(remember);
        StatusMessage = remember
            ? localizer["DbEnc.RememberEnabled"].Value
            : localizer["DbEnc.RememberRevoked"].Value;

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDecryptAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(DecryptInput.CurrentPassphrase))
        {
            ErrorMessage = localizer["DbEnc.CurrentPassphraseRequiredToDecrypt"].Value;
            return RedirectToPage();
        }

        var (success, error) = await encryptionService.DecryptDatabaseToPlainAsync(DecryptInput.CurrentPassphrase);
        if (success)
        {
            StatusMessage = localizer["DbEnc.DecryptSuccess"].Value;
        }
        else
        {
            ErrorMessage = error ?? localizer["DbEnc.DecryptFailed"].Value;
        }

        return RedirectToPage();
    }

    public class EncryptInputModel
    {
        [Required]
        [DataType(DataType.Password)]
        public string NewPassphrase { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string ConfirmPassphrase { get; set; } = string.Empty;

        public bool RememberOnDevice { get; set; } = true;
    }

    public class ChangePassphraseInputModel
    {
        [Required]
        [DataType(DataType.Password)]
        public string CurrentPassphrase { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string NewPassphrase { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string ConfirmPassphrase { get; set; } = string.Empty;

        public bool RememberOnDevice { get; set; } = true;
    }

    public class DecryptInputModel
    {
        [Required]
        [DataType(DataType.Password)]
        public string CurrentPassphrase { get; set; } = string.Empty;
    }
}
