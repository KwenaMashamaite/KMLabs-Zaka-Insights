using System.Reflection;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Salary.Context;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Security;

/// <summary>
/// Rewrites existing sensitive values when encryption is enabled, disabled, or rotated.
/// </summary>
public sealed class DataEncryptionMigrationService : IDataEncryptionMigrationService
{
    private const int StateId = 1;
    private const string EmailLookupPurpose = "KMLabs.ZakaInsights.DataAccess.Auth.Entities.AuthUser.NormalizedEmail";
    private readonly AuthDbContext _authDb;
    private readonly SalaryDbContext _salaryDb;
    private readonly IDataEncryptor _dataEncryptor;
    private readonly DataEncryptionOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataEncryptionMigrationService"/> class.
    /// </summary>
    /// <param name="authDb">The authentication context containing identity data and encryption state.</param>
    /// <param name="salaryDb">The salary context containing protected payslip data.</param>
    /// <param name="dataEncryptor">The service used to protect values and create email lookup indexes.</param>
    /// <param name="options">The encryption state that existing values must match.</param>
    public DataEncryptionMigrationService(
        AuthDbContext authDb,
        SalaryDbContext salaryDb,
        IDataEncryptor dataEncryptor,
        DataEncryptionOptions options)
    {
        _authDb = authDb;
        _salaryDb = salaryDb;
        _dataEncryptor = dataEncryptor;
        _options = options;
    }

    /// <inheritdoc />
    public async Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        var desiredKeyId = _options.Enabled ? _options.ActiveKeyId : string.Empty;
        var state = await _authDb.Set<DataEncryptionState>()
            .SingleOrDefaultAsync(item => item.Id == StateId, cancellationToken);

        if (state is not null && state.Enabled == _options.Enabled &&
            string.Equals(state.ActiveKeyId, desiredKeyId, StringComparison.Ordinal))
        {
            return;
        }

        var users = await _authDb.Users.ToListAsync(cancellationToken);
        foreach (var user in users)
        {
            MarkEncryptedPropertiesModified(_authDb, user);
            var normalizedEmail = user.Email.Trim().ToUpperInvariant();
            user.NormalizedEmail = _dataEncryptor.CreateLookup(normalizedEmail, EmailLookupPurpose);
        }

        await _authDb.SaveChangesAsync(cancellationToken);

        var paySlips = await _salaryDb.PaySlips.Include(paySlip => paySlip.Items).ToListAsync(cancellationToken);
        foreach (var paySlip in paySlips)
        {
            MarkEncryptedPropertiesModified(_salaryDb, paySlip);
            foreach (var item in paySlip.Items)
            {
                MarkEncryptedPropertiesModified(_salaryDb, item);
            }
        }

        await _salaryDb.SaveChangesAsync(cancellationToken);

        state ??= new DataEncryptionState { Id = StateId };
        state.Enabled = _options.Enabled;
        state.ActiveKeyId = desiredKeyId;
        state.AppliedAtUtc = DateTime.UtcNow;
        if (_authDb.Entry(state).State == EntityState.Detached)
        {
            _authDb.Add(state);
        }

        await _authDb.SaveChangesAsync(cancellationToken);
    }

    private static void MarkEncryptedPropertiesModified(DbContext context, object entity)
    {
        var entry = context.Entry(entity);
        foreach (var property in entity.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (property.GetCustomAttribute<EncryptedAttribute>() is not null)
            {
                entry.Property(property.Name).IsModified = true;
            }
        }
    }
}
