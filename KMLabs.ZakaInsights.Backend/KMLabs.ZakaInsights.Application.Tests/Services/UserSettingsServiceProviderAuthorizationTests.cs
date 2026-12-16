using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class UserSettingsServiceProviderAuthorizationTests
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task SaveFinancialChatProviderOverrideAsync_WithoutSuperAdminSession_LeavesSelectionUnchanged(bool clear)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var encryptor = Substitute.For<IDataEncryptor>();
        await using var settings = CreateSettings(connection, encryptor);
        await settings.Database.EnsureCreatedAsync();
        await using var auth = new AuthDbContext(new DbContextOptions<AuthDbContext>(), encryptor);
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.IsSuperAdminSession.Returns(true);
        var service = CreateService(auth, settings, currentUser);
        var saved = new FinancialChatProviderChoice("OpenAI", "original-model", "medium");
        await service.SaveFinancialChatProviderOverrideAsync(saved);
        currentUser.IsSuperAdminSession.Returns(false);

        var exception = Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.SaveFinancialChatProviderOverrideAsync(
            clear ? null : new FinancialChatProviderChoice("AzureOpenAI", "other-model", null)));

        Assert.That(exception!.Message, Is.EqualTo("A SuperAdmin session is required to change the Financial Chat provider."));
        Assert.That(await service.GetFinancialChatProviderOverrideAsync(), Is.EqualTo(saved));
    }

    [Test]
    public async Task SaveFinancialChatProviderOverrideAsync_WithSuperAdminSession_SavesAndClearsSelection()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var encryptor = Substitute.For<IDataEncryptor>();
        await using var settings = CreateSettings(connection, encryptor);
        await settings.Database.EnsureCreatedAsync();
        await using var auth = new AuthDbContext(new DbContextOptions<AuthDbContext>(), encryptor);
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.IsSuperAdminSession.Returns(true);
        var service = CreateService(auth, settings, currentUser);
        var selected = new FinancialChatProviderChoice("OpenAI", "selected-model", "medium");

        await service.SaveFinancialChatProviderOverrideAsync(selected);
        Assert.That(await service.GetFinancialChatProviderOverrideAsync(), Is.EqualTo(selected));

        await service.SaveFinancialChatProviderOverrideAsync(null);
        Assert.That(await service.GetFinancialChatProviderOverrideAsync(), Is.Null);
    }

    private static SettingsDbContext CreateSettings(SqliteConnection connection, IDataEncryptor encryptor) =>
        new(new DbContextOptionsBuilder<SettingsDbContext>().UseSqlite(connection).Options, encryptor);

    private static UserSettingsService CreateService(AuthDbContext auth, SettingsDbContext settings, ICurrentUserContext currentUser) =>
        new(auth, settings, currentUser, new EphemeralDataProtectionProvider(), Substitute.For<IVerificationCodeService>(),
            Substitute.For<IAuthNotificationService>(), Substitute.For<IStoredDocumentPasswordRotationService>(),
            Microsoft.Extensions.Options.Options.Create(new AuthenticationOptions()));
}
