using System.ComponentModel.DataAnnotations;
using Ledger.Features.Security.Models;
using Ledger.Features.Security.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Ledger.Features.Security.Pages;

[AllowAnonymous]
public class LoginWith2faModel(
    SignInManager<ApplicationUser> signInManager,
    IAuthService authService,
    IStringLocalizer localizer) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Auth.TwoFactorCodeRequired")]
        [StringLength(7, ErrorMessage = "Auth.TwoFactorCodeLength", MinimumLength = 6)]
        [DataType(DataType.Text)]
        [Display(Name = "Auth.TwoFactorCode")]
        public string TwoFactorCode { get; set; } = string.Empty;

        [Display(Name = "Auth.RememberMachine")]
        public bool RememberMachine { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(bool rememberMe, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        // Vérifie qu'une tentative de connexion 2FA est bien en cours
        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user == null)
        {
            return Redirect("/Security/Login");
        }

        RememberMe = rememberMe;
        ReturnUrl = returnUrl;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(bool rememberMe, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        returnUrl ??= Url.Content("~/Accounts");

        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user == null)
        {
            return Redirect("/Security/Login");
        }

        var result = await authService.TwoFactorAuthenticatorSignInAsync(
            Input.TwoFactorCode,
            rememberMe,
            Input.RememberMachine,
            cancellationToken);

        if (result.Succeeded)
        {
            return LocalRedirect(returnUrl);
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, localizer["Auth.AccountLocked"].Value);
            return Page();
        }

        ModelState.AddModelError(string.Empty, localizer["Auth.TwoFactorCodeInvalid"].Value);
        return Page();
    }
}
