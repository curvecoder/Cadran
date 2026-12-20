using System.ComponentModel.DataAnnotations;
using Ledger.Features.Security.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ledger.Features.Security.Pages;

[AllowAnonymous]
public class RegisterModel(IAuthService authService) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Auth.FullNameRequired")]
        [Display(Name = "Auth.FullName")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Auth.EmailRequired")]
        [EmailAddress(ErrorMessage = "Auth.EmailInvalid")]
        [Display(Name = "Auth.Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Auth.PasswordRequired")]
        [StringLength(100, ErrorMessage = "Auth.PasswordMinLength", MinimumLength = 8)]
        [DataType(DataType.Password)]
        [Display(Name = "Auth.Password")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Auth.ConfirmPassword")]
        [Compare("Password", ErrorMessage = "Auth.PasswordMismatch")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        returnUrl ??= Url.Content("~/Accounts");

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await authService.RegisterUserAsync(Input.Email, Input.Password, Input.FullName, cancellationToken);
        if (result.Succeeded)
        {
            // Auto login after registration
            await authService.LoginUserAsync(Input.Email, Input.Password, rememberMe: false, cancellationToken);
            return LocalRedirect(returnUrl);
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return Page();
    }
}
