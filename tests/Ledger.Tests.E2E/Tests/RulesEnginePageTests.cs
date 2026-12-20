using AwesomeAssertions;
using Ledger.Features.Categories.Entities;
using Ledger.Features.RulesEngine.Entities;
using Ledger.Tests.E2E.Infrastructure;
using Ledger.Tests.E2E.Pages;
using Microsoft.AspNetCore.Http;
using static Microsoft.Playwright.Assertions;

namespace Ledger.Tests.E2E.Tests;

/// <summary>
/// Test E2E de chargement de la page RulesEngine.
/// </summary>
[Collection(E2ETestCollection.Name)]
public sealed class RulesEnginePageTests(AppWebTestFixture webFixture, PlaywrightFixture playwrightFixture)
    : AuthenticatedE2ETestBase(webFixture, playwrightFixture)
{
    [Fact]
    public async Task RulesEnginePage_WhenLoaded_DisplaysMainContent()
    {
        // Arrange
        await RegisterAndSignInAsync();
        var page = new RulesEnginePage(Page);

        // Act
        var response = await page.NavigateAsync(BaseUrl);

        // Assert
        response.Should().NotBeNull();
        response.Status.Should().Be(StatusCodes.Status200OK);
        await Expect(page.MainHeading).ToBeVisibleAsync();
    }

    [Fact]
    public async Task RulesPage_WhenInterfaceIsInEnglish_ShowsGuideAndFormInEnglish()
    {
        // Arrange
        await RegisterAndSignInAsync();
        await Page.GotoAsync($"{BaseUrl}/SetLanguage?culture=en&returnUrl=%2FRulesEngine");
        var page = new RulesEnginePage(Page);

        // Act
        await page.OpenGuideAndCreateFormAsync();

        // Assert
        await Expect(page.GuideHeading).ToHaveTextAsync("Practical guide: create categorization rules easily");
        await Expect(page.CreateRuleSubmit).ToHaveTextAsync("Create rule");
        await Expect(page.CreateRuleMinAmountLabel).ToHaveTextAsync("Minimum amount");
    }

    [Fact]
    public async Task EditRule_WhenListIsFiltered_KeepsFilterAndShowsEditedRule()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var carrefourId = Guid.NewGuid();
        var spotifyId = Guid.NewGuid();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            var category = new Category { Id = Guid.NewGuid(), UserId = userId, Name = "Courses E2E" };
            db.Categories.Add(category);
            db.CategorizationRules.AddRange(
                new CategorizationRule { Id = carrefourId, UserId = userId, Name = "Carrefour E2E", Pattern = "(?i)CARREFOUR", TargetCategoryId = category.Id, Priority = 10, IsActive = true },
                new CategorizationRule { Id = spotifyId, UserId = userId, Name = "Spotify E2E", Pattern = "(?i)SPOTIFY", TargetCategoryId = category.Id, Priority = 20, IsActive = true });
            await db.SaveChangesAsync();
        });
        var page = new RulesEnginePage(Page);
        await page.NavigateAsync(BaseUrl);
        await page.SearchInput.FillAsync("carrefour");
        await Expect(page.RuleRow(spotifyId)).ToBeHiddenAsync();

        // Act
        await page.EditRuleNameAsync(carrefourId, "Carrefour Market E2E");

        // Assert
        await Expect(page.RuleRow(carrefourId)).ToContainTextAsync("Carrefour Market E2E");
        await Expect(page.SearchInput).ToHaveValueAsync("carrefour");
        await Expect(page.RuleRow(spotifyId)).ToBeHiddenAsync();
        await Expect(page.RuleRow(carrefourId)).ToBeInViewportAsync();
        Page.Url.Should().Contain("q=carrefour").And.EndWith($"#rule-{carrefourId}");
    }

    [Fact]
    public async Task EditRule_WhenRenamedOutsideTheFilter_StillShowsEditedRule()
    {
        // Arrange
        var email = await RegisterAndSignInAsync();
        var ruleId = Guid.NewGuid();
        await SeedForUserAsync(email, async (db, userId) =>
        {
            var category = new Category { Id = Guid.NewGuid(), UserId = userId, Name = "Courses E2E" };
            db.Categories.Add(category);
            db.CategorizationRules.Add(new CategorizationRule { Id = ruleId, UserId = userId, Name = "Carrefour E2E", Pattern = "(?i)CARREFOUR", TargetCategoryId = category.Id, Priority = 10, IsActive = true });
            await db.SaveChangesAsync();
        });
        var page = new RulesEnginePage(Page);
        await page.NavigateAsync(BaseUrl);
        await page.SearchInput.FillAsync("carrefour e2e");

        // Act
        await page.EditRuleNameAsync(ruleId, "Hypermarché du centre");

        // Assert
        await Expect(page.SearchInput).ToHaveValueAsync("carrefour e2e");
        await Expect(page.RuleRow(ruleId)).ToBeVisibleAsync();
        await Expect(page.RuleRow(ruleId)).ToContainTextAsync("Hypermarché du centre");
    }
}
