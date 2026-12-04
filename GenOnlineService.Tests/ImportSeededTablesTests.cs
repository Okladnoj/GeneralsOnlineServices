using Database;
using Xunit;

namespace GenOnlineService.Tests;

// The import runs on a database the migrations just made, which already holds the rows the migrations seed
public class ImportSeededTablesTests
{
	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task AFreshlyMigratedDatabasePassesTheCheckAndItsSeededRowsVerify(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();

		IReadOnlySet<string> written = Import.TablesOf(db, [typeof(User), typeof(Sanction)]);
		Dictionary<string, TableHash> baseline = await Import.CheckTarget(db, written, new ImportReport());

		Assert.True(baseline.ContainsKey("chat_groups"));
		Assert.True(baseline.ContainsKey("chat_group_roles"));
		Assert.DoesNotContain("users", baseline.Keys);
		Assert.True(await Import.Verify(db, new TargetWriter(db), new ImportReport(), baseline));
		Assert.False(await Import.Verify(db, new TargetWriter(db), new ImportReport(), new Dictionary<string, TableHash>()));
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task ATableTheImportWritesMustBeEmpty(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();

		ImportException refused = await Assert.ThrowsAsync<ImportException>(() => Import.CheckTarget(db, Import.TablesOf(db, [typeof(ChatGroup)]), new ImportReport()));
		Assert.Contains("chat_groups", refused.Message);
	}
}
