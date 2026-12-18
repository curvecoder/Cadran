using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Recurring.Entities;
using Ledger.Features.Recurring.Services;
using Ledger.Infrastructure.Data;
using Ledger.Tests.Fixtures;
using Microsoft.Data.Sqlite;

namespace Ledger.Tests.Recurring;

public sealed class MatchingRecurringExpenseProviderTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly MatchingRecurringExpenseProvider _provider;
    private readonly Guid _accountId = Guid.NewGuid();
    private readonly Guid _transactionId = Guid.NewGuid();

    public MatchingRecurringExpenseProviderTests()
    {
        (_context, _connection) = TestDbContextFactory.Create();
        _provider = new MatchingRecurringExpenseProvider(_context, new RecurringExpenseService(_context, TimeProvider.System));

        var bank = new Bank { Id = Guid.NewGuid(), UserId = "test-user-id", Name = "Banque" };
        _context.Banks.Add(bank);
        _context.BankAccounts.Add(new BankAccount { Id = _accountId, UserId = "test-user-id", BankId = bank.Id, Name = "Courant" });
        _context.Transactions.Add(new Transaction
        {
            Id = _transactionId,
            UserId = "test-user-id",
            BankAccountId = _accountId,
            Label = "PRLV SEPA NETFLIX COM",
            Amount = 13.49m,
            Type = TransactionType.Debit,
            Date = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Unspecified)
        });
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private RecurringExpense AddExpense(string name, string pattern, decimal amount, bool isActive = true)
    {
        var expense = new RecurringExpense
        {
            Id = Guid.NewGuid(),
            UserId = "test-user-id",
            Name = name,
            Pattern = pattern,
            ExpectedAmount = amount,
            ExpectedDayOfMonth = 5,
            Notes = "Abonnement",
            IsActive = isActive
        };
        _context.RecurringExpenses.Add(expense);
        _context.SaveChanges();
        return expense;
    }

    [Fact]
    public async Task ListForTransactionAsync_WhenActiveExpensesMatch_ReturnsClosestAmountFirstWithEditableFields()
    {
        var family = AddExpense("Netflix famille", "NETFLIX", 14.00m);
        var standard = AddExpense("Netflix", "NETFLIX", 13.49m);
        AddExpense("Spotify", "SPOTIFY", 10.99m);
        AddExpense("Ancien Netflix", "NETFLIX", 13.49m, isActive: false);

        var expenses = await _provider.ListForTransactionAsync(_transactionId);

        expenses.Select(e => e.Id).Should().Equal(standard.Id, family.Id);
        expenses[0].Pattern.Should().Be("NETFLIX");
        expenses[0].ExpectedAmount.Should().Be(13.49m);
        expenses[0].ExpectedDayOfMonth.Should().Be(5);
        expenses[0].Notes.Should().Be("Abonnement");
    }

    [Fact]
    public async Task ListForTransactionAsync_WhenTransactionIsUnknown_ReturnsEmptyList()
    {
        AddExpense("Netflix", "NETFLIX", 13.49m);

        var expenses = await _provider.ListForTransactionAsync(Guid.NewGuid());

        expenses.Should().BeEmpty();
    }
}
