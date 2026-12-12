using Microsoft.EntityFrameworkCore;
using Npgsql;
using Scorecard.Api.Tenancy;
using Scorecard.Api.Tests.Infrastructure;

namespace Scorecard.Api.Tests.Tenancy;

/// <summary>
/// AC-4…AC-6 (tenant-isolation) against a real PostgreSQL: each test gets its own database with organization A's
/// records A1, A2 and organization B's record B1. Stored values are checked with plain SQL, outside EF Core.
/// </summary>
[Collection(PostgresGroup.Name)]
[Trait(Categories.Name, Categories.Integration)]
public sealed class TenantFilterTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly Guid OrgA = Guid.Parse("0194b9b8-0000-7000-8000-00000000000a");
    private static readonly Guid OrgB = Guid.Parse("0194b9b8-0000-7000-8000-00000000000b");

    private readonly string _connectionString = postgres.NewDatabase("probe");
    private readonly List<IDisposable> _contexts = [];
    private ProbeRecord _a1 = null!;
    private ProbeRecord _b1 = null!;

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await Context(tenant: null).Database.EnsureCreatedAsync(Cancel);

        var inA = Context(OrgA);
        _a1 = new ProbeRecord { Name = "A1" };
        inA.ProbeRecords.AddRange(_a1, new ProbeRecord { Name = "A2" });
        await inA.SaveChangesAsync(Cancel);

        var inB = Context(OrgB);
        _b1 = new ProbeRecord { Name = "B1" };
        inB.ProbeRecords.Add(_b1);
        await inB.SaveChangesAsync(Cancel);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var context in _contexts)
        {
            context.Dispose();
        }

        await using var context2 = Context(tenant: null);
        await context2.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task Read_InTenantA_ReturnsOnlyTenantARecords()
    {
        var inA = Context(OrgA);

        var names = await inA.ProbeRecords.Select(r => r.Name).OrderBy(n => n).ToListAsync(Cancel);

        Assert.Equal(["A1", "A2"], names);
        Assert.Equal(2, await inA.ProbeRecords.CountAsync(Cancel));
        Assert.False(await inA.ProbeRecords.AnyAsync(r => r.Id == _b1.Id, Cancel));
        Assert.Null(await inA.ProbeRecords.FindAsync([_b1.Id], Cancel));
        Assert.Null(await inA.ProbeRecords.FirstOrDefaultAsync(r => r.Name == "B1", Cancel));
        Assert.Equal(3, await StoredCountAsync()); // B1 exists; A just cannot see it
    }

    [Fact]
    public async Task Write_InTenantA_StampsTenantA_EvenWhenRecordSaysB()
    {
        var inA = Context(OrgA);
        var record = new ProbeRecord { Name = "claims B", OrgId = OrgB };

        inA.ProbeRecords.Add(record);
        await inA.SaveChangesAsync(Cancel);

        Assert.Equal(OrgA, await StoredOrgIdAsync(record.Id));
        Assert.Null(await Context(OrgB).ProbeRecords.FindAsync([record.Id], Cancel));
    }

    [Fact]
    public async Task Update_InTenantA_CannotMoveRecordToB()
    {
        var inA = Context(OrgA);
        var a1 = await inA.ProbeRecords.SingleAsync(r => r.Id == _a1.Id, Cancel);

        a1.OrgId = OrgB;
        await Assert.ThrowsAsync<InvalidOperationException>(() => inA.SaveChangesAsync(Cancel));
        Assert.Equal(OrgA, await StoredOrgIdAsync(_a1.Id));

        // Nor can A change B's record by attaching it.
        var inA2 = Context(OrgA);
        inA2.ProbeRecords.Update(new ProbeRecord { Id = _b1.Id, OrgId = OrgB, Name = "changed by A" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => inA2.SaveChangesAsync(Cancel));
        Assert.Equal("B1", await StoredNameAsync(_b1.Id));
    }

    [Fact]
    public async Task Update_InTenantA_DetachedOwnRecord_IsSaved()
    {
        // Update() marks every property modified, OrgId included; an unchanged OrgId of the active organization is allowed (review L-2).
        var inA = Context(OrgA);
        inA.ProbeRecords.Update(new ProbeRecord { Id = _a1.Id, OrgId = OrgA, Name = "renamed by A" });

        await inA.SaveChangesAsync(Cancel);

        Assert.Equal("renamed by A", await StoredNameAsync(_a1.Id));
        Assert.Equal(OrgA, await StoredOrgIdAsync(_a1.Id));
    }

    [Fact]
    public async Task Delete_InTenantA_CannotDeleteTenantBRecordViaStub()
    {
        // A stub that claims organization A for B's key: no load, so EF Core's query filter never runs (review H-1).
        var inA = Context(OrgA);
        inA.ProbeRecords.Remove(new ProbeRecord { Id = _b1.Id, OrgId = OrgA, Name = "B1" });

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => inA.SaveChangesAsync(Cancel));
        Assert.Equal(OrgB, await StoredOrgIdAsync(_b1.Id));
        Assert.Equal(3, await StoredCountAsync());
    }

    [Fact]
    public async Task Update_InTenantA_CannotModifyTenantBRecordViaAttachedStub()
    {
        var inA = Context(OrgA);
        var stub = new ProbeRecord { Id = _b1.Id, OrgId = OrgA, Name = "changed by A" };
        inA.ProbeRecords.Attach(stub);
        inA.Entry(stub).Property(r => r.Name).IsModified = true;

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => inA.SaveChangesAsync(Cancel));
        Assert.Equal("B1", await StoredNameAsync(_b1.Id));
        Assert.Equal(OrgB, await StoredOrgIdAsync(_b1.Id));
    }

    [Fact]
    public async Task Read_WithoutTenant_IsRejected()
    {
        var noTenant = Context(tenant: null);

        await AssertTenantMissingAsync(() => noTenant.ProbeRecords.ToListAsync(Cancel));
        await AssertTenantMissingAsync(() => noTenant.ProbeRecords.CountAsync(Cancel));
        await AssertTenantMissingAsync(() => noTenant.ProbeRecords.AnyAsync(Cancel));
        await AssertTenantMissingAsync(() => noTenant.ProbeRecords.FindAsync([_a1.Id], Cancel).AsTask());
    }

    [Fact]
    public async Task Write_WithoutTenant_IsRejected()
    {
        var noTenant = Context(tenant: null);

        noTenant.ProbeRecords.Add(new ProbeRecord { Name = "nobody's", OrgId = OrgA });
        await AssertTenantMissingAsync(() => noTenant.SaveChangesAsync(Cancel));

        Assert.Equal(3, await StoredCountAsync());
    }

    /// <summary>Rejected means TenantContextMissingException — EF Core may wrap it while evaluating the filter.</summary>
    private static async Task AssertTenantMissingAsync(Func<Task> access)
    {
        var exception = await Assert.ThrowsAnyAsync<Exception>(access);
        for (var e = exception; e is not null; e = e.InnerException)
        {
            if (e is TenantContextMissingException)
            {
                return;
            }
        }

        Assert.Fail($"Expected {nameof(TenantContextMissingException)}, got {exception}");
    }

    private ProbeDbContext Context(Guid? tenant)
    {
        var context = new TenantContext();
        if (tenant is { } orgId)
        {
            context.Establish(orgId);
        }

        var db = new ProbeDbContext(PostgresFixture.Options<ProbeDbContext>(_connectionString), context);
        _contexts.Add(db);
        return db;
    }

    private async Task<long> StoredCountAsync() => (long)(await ScalarAsync("SELECT count(*) FROM probe_records", null))!;

    private async Task<Guid> StoredOrgIdAsync(Guid id) => (Guid)(await ScalarAsync("SELECT org_id FROM probe_records WHERE id = @id", id))!;

    private async Task<string> StoredNameAsync(Guid id) => (string)(await ScalarAsync("SELECT name FROM probe_records WHERE id = @id", id))!;

    private async Task<object?> ScalarAsync(string sql, Guid? id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(Cancel);
        await using var command = new NpgsqlCommand(sql, connection);
        if (id is { } value)
        {
            command.Parameters.AddWithValue("id", value);
        }

        return await command.ExecuteScalarAsync(Cancel);
    }
}
