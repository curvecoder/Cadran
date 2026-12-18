using AwesomeAssertions;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Categories.Entities;
using Ledger.Features.RulesEngine.Entities;
using Ledger.Features.RulesEngine.Services;
using Ledger.Infrastructure.Data;
using Ledger.Tests.Fixtures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ledger.Tests.RulesEngine;

public sealed class MatchingRuleEditorTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly SqliteConnection _connection;
    private readonly MatchingRuleEditor _editor;
    private readonly Guid _accountId = Guid.NewGuid();
    private readonly Guid _groceriesId = Guid.NewGuid();
    private readonly Guid _cardId = Guid.NewGuid();
    private readonly Guid _transactionId = Guid.NewGuid();

    public MatchingRuleEditorTests()
    {
        (_context, _connection) = TestDbContextFactory.Create();
        var configuration = new ConfigurationBuilder().Build();
        var rulesEngine = new RulesEngineService(_context, configuration, NullLogger<RulesEngineService>.Instance);
        _editor = new MatchingRuleEditor(_context, rulesEngine);

        var bank = new Bank { Id = Guid.NewGuid(), UserId = "test-user-id", Name = "Banque" };
        _context.Banks.Add(bank);
        _context.BankAccounts.Add(new BankAccount { Id = _accountId, UserId = "test-user-id", BankId = bank.Id, Name = "Courant" });
        _context.Categories.AddRange(
            new Category { Id = _groceriesId, UserId = "test-user-id", Name = "Courses" },
            new Category { Id = _cardId, UserId = "test-user-id", Name = "Carte" });
        _context.Transactions.Add(new Transaction
        {
            Id = _transactionId,
            UserId = "test-user-id",
            BankAccountId = _accountId,
            Label = "CB CARREFOUR MARKET",
            Amount = 42m,
            Type = TransactionType.Debit,
            Date = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified)
        });
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private CategorizationRule AddRule(string name, string pattern, int priority, bool isActive = true, Guid? categoryId = null)
    {
        var rule = new CategorizationRule
        {
            Id = Guid.NewGuid(),
            UserId = "test-user-id",
            Name = name,
            Pattern = pattern,
            TargetCategoryId = categoryId ?? _groceriesId,
            Priority = priority,
            IsActive = isActive
        };
        _context.CategorizationRules.Add(rule);
        _context.SaveChanges();
        return rule;
    }

    [Fact]
    public async Task ListForTransactionAsync_WhenSeveralActiveRulesMatch_ReturnsThemByPriorityWithKeyword()
    {
        var carrefour = AddRule("Carrefour", "(?i)CARREFOUR", priority: 20);
        var card = AddRule("Carte", "(?i)^CB", priority: 5, categoryId: _cardId);
        AddRule("Auchan", "(?i)AUCHAN", priority: 1);
        AddRule("Ancienne", "(?i)CARREFOUR", priority: 1, isActive: false);

        var rules = await _editor.ListForTransactionAsync(_transactionId);

        rules.Select(r => r.Id).Should().Equal(card.Id, carrefour.Id);
        rules[0].MatchType.Should().Be(QuickRuleMatchType.StartsWith);
        rules[0].Keyword.Should().Be("CB");
        rules[0].TargetCategoryId.Should().Be(_cardId);
        rules[1].Pattern.Should().Be("(?i)CARREFOUR");
    }

    [Fact]
    public async Task ListForTransactionAsync_WhenTransactionIsUnknown_ReturnsEmptyList()
    {
        AddRule("Carrefour", "(?i)CARREFOUR", priority: 20);

        var rules = await _editor.ListForTransactionAsync(Guid.NewGuid());

        rules.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateAsync_WhenRuleExists_UpdatesEditableFieldsAndKeepsAmountBounds()
    {
        var rule = AddRule("Carrefour", "(?i)CARREFOUR", priority: 20);
        rule.MinAmount = 10m;
        await _context.SaveChangesAsync();

        var updated = await _editor.UpdateAsync(rule.Id, new RuleChanges(
            Name: "Carrefour Market",
            Pattern: "(?i)^CB CARREFOUR",
            TargetCategoryId: _cardId,
            TargetMerchantId: null,
            TargetBankAccountId: _accountId,
            Priority: 3,
            ShiftToNextMonth: true));

        updated.Should().NotBeNull();
        var saved = await _context.CategorizationRules.AsNoTracking().SingleAsync(r => r.Id == rule.Id);
        saved.Name.Should().Be("Carrefour Market");
        saved.Pattern.Should().Be("(?i)^CB CARREFOUR");
        saved.TargetCategoryId.Should().Be(_cardId);
        saved.TargetBankAccountId.Should().Be(_accountId);
        saved.Priority.Should().Be(3);
        saved.ShiftToNextMonth.Should().BeTrue();
        saved.MinAmount.Should().Be(10m);
    }

    [Fact]
    public async Task UpdateAsync_WhenRuleIsUnknown_ReturnsNull()
    {
        var updated = await _editor.UpdateAsync(Guid.NewGuid(), new RuleChanges("X", "(?i)X", _groceriesId, null, null, 10, false));

        updated.Should().BeNull();
    }
}
