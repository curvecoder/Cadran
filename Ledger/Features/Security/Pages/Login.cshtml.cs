using System.ComponentModel.DataAnnotations;
using Ledger.Features.Security.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Ledger.Features.Security.Pages;

[AllowAnonymous]
public class LoginModel(IAuthService authService, IStringLocalizer localizer) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Auth.EmailRequired")]
        [EmailAddress(ErrorMessage = "Auth.EmailInvalid")]
        [Display(Name = "Auth.Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Auth.PasswordRequired")]
        [DataType(DataType.Password)]
        [Display(Name = "Auth.Password")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Auth.RememberMe")]
        public bool RememberMe { get; set; }
    }

    public void OnGet(string? returnUrl = null)
    {
        if (!string.IsNullOrEmpty(ErrorMessage))
        {
            ModelState.AddModelError(string.Empty, ErrorMessage);
        }

        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        returnUrl ??= Url.Content("~/Accounts");

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await authService.LoginUserAsync(Input.Email, Input.Password, Input.RememberMe, cancellationToken);

        if (result.Succeeded)
        {
            return LocalRedirect(returnUrl);
        }

        if (result.RequiresTwoFactor)
        {
            return Redirect($"/Security/LoginWith2fa?returnUrl={Uri.EscapeDataString(returnUrl)}&rememberMe={Input.RememberMe}");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, localizer["Auth.AccountLockedOut"].Value);
            return Page();
        }

        ModelState.AddModelError(string.Empty, localizer["Auth.InvalidCredentials"].Value);
        return Page();
    }
}
