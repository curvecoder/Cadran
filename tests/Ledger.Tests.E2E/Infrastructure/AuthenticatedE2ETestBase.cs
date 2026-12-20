using Ledger.Features.Accounts.Entities;
using Ledger.Features.Security.Models;
using Ledger.Infrastructure.Data;
using Ledger.Tests.E2E.Pages;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Tests.E2E.Infrastructure;

/// <summary>
/// Base des tests E2E dont la page ciblée exige une session authentifiée.
/// </summary>
public abstract class AuthenticatedE2ETestBase(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : E2ETestBase(webFixture, playwrightFixture)
{
    /// <summary>
    /// Crée un utilisateur unique par l'IHM d'inscription, attend l'arrivée sur la liste des comptes et renvoie son adresse email.
    /// </summary>
    protected async Task<string> RegisterAndSignInAsync()
    {
        var registerPage = new RegisterPage(Page);
        await registerPage.NavigateAsync(BaseUrl);
        var uniqueEmail = $"e2e_{Guid.NewGuid():N}@Ledger.local";
        await registerPage.RegisterAsync("Utilisateur E2E", uniqueEmail, "Password123", "Password123");
        await Page.WaitForURLAsync("**/Accounts*");
        return uniqueEmail;
    }

    /// <summary>
    /// Crée un compte bancaire par l'IHM et renvoie son identifiant lu dans le lien de détail de la liste.
    /// </summary>
    protected async Task<Guid> CreateAccountAndGetIdAsync()
    {
        var createAccountPage = new CreateAccountPage(Page);
        await createAccountPage.NavigateAsync(BaseUrl);
        await createAccountPage.FillAccountNameAsync("Compte courant E2E");
        await createAccountPage.FillNewBankNameAsync("Banque E2E");
        await createAccountPage.SubmitAsync();
        await Page.WaitForURLAsync(url => !url.Contains("/CreateAccount", StringComparison.Ordinal));

        var accountsListPage = new AccountsListPage(Page);
        await accountsListPage.NavigateAsync(BaseUrl);
        return await accountsListPage.GetFirstAccountIdAsync();
    }

    /// <summary>
    /// Exécute une préparation de données directement en base pour l'utilisateur E2E, quand l'IHM n'a pas de raccourci pour la créer.
    /// </summary>
    protected async Task SeedForUserAsync(string email, Func<AppDbContext, string, Task> seed)
    {
        ArgumentNullException.ThrowIfNull(seed);
        using var scope = WebFixture.KestrelServices.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException($"Utilisateur E2E introuvable : {email}.");
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await seed(db, user.Id);
    }

    /// <summary>
    /// Ajoute sur un compte une opération de débit datée du jour pour chaque libellé, dans l'ordre donné.
    /// </summary>
    /// <returns>Les identifiants des opérations, dans l'ordre des libellés.</returns>
    protected async Task<Guid[]> SeedDebitsOfTodayAsync(string email, Guid accountId, params string[] labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        var ids = labels.Select(_ => Guid.NewGuid()).ToArray();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            for (var index = 0; index < labels.Length; index++)
            {
                db.Transactions.Add(new Transaction { Id = ids[index], UserId = userId, BankAccountId = accountId, Label = labels[index], Amount = 10m + index, Type = TransactionType.Debit, Date = DateTime.Today });
            }

            await db.SaveChangesAsync();
        });
        return ids;
    }

    /// <summary>
    /// Lit la base de l'application de test dans une portée dédiée.
    /// </summary>
    protected async Task<T> QueryDatabaseAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        using var scope = WebFixture.KestrelServices.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
