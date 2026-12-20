using System.Text.Json;
using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Accounts.Services;

namespace Ledger.Tests.Accounts;

public sealed class CategoryUpdateResponseFactoryTests
{
    [Fact]
    public void Create_WhenCategoryIsNull_UsesGivenUncategorizedLabel()
    {
        // Arrange
        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            UserId = "test-user-id",
            Date = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified),
            Amount = 10m,
            Label = "SANS CATEGORIE",
            Type = TransactionType.Debit
        };

        // Act
        var response = CategoryUpdateResponseFactory.Create(transaction, null, null, null, null, "Uncategorized");

        // Assert
        var json = JsonSerializer.SerializeToElement(response);
        json.GetProperty("categoryName").GetString().Should().Be("Uncategorized");
    }
}
