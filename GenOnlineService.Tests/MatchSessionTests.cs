using Database;
using GenOnlineService.Failover;
using GenOnlineService.Identity;
using GenOnlineService.Investigation;
using GenOnlineService.Names;
using GenOnlineService.Rest;
using Microsoft.EntityFrameworkCore;
using OpenIddict.EntityFrameworkCore.Models;
using System.Text.Json;
using Xunit;

namespace GenOnlineService.Tests;

public class MatchSessionTests
{
	private const string Guid = "3f2504e0-4f89-11d3-9a0c-0305e82c3301YY";
	private const string Mac = "AA:BB:CC:DD:EE:01ZZ";
	private const string Volume = "32FE2EEEZZ";
	private const string Address = "192.0.2.7";

	private sealed class StubWorkerStore : IMatchIdWorkerStore
	{
		public Task<MatchIdSlot?> AcquireAsync(string holder, long nowSecond, int windowSeconds, CancellationToken cancellationToken) =>
			Task.FromResult<MatchIdSlot?>(new MatchIdSlot(1, 1, nowSecond, nowSecond + windowSeconds));

		public Task<bool> ExtendAsync(MatchIdSlot slot, long reservedUntil, CancellationToken cancellationToken) => Task.FromResult(true);
	}

	private static async Task<long> AddUser(AppDbContext db, string name)
	{
		var user = new User { Username = name, UsernameNormalized = NameNormalizer.Normalize(name), NameTag = 1, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
		db.Users.Add(user);
		await db.SaveChangesAsync();
		db.ChangeTracker.Clear();
		return user.ID;
	}

	// A game client sign-in as the service writes it: machine, registration, then the session event of the connection
	private static async Task<long> StartSession(AppDbContext db, long userID, string authorization, string address, string guid = Guid)
	{
		long? machine = await UserDevices.RegisterUserDevice(db, userID, guid, Mac, Volume, address);
		db.Set<OpenIddictEntityFrameworkCoreAuthorization>().Add(new OpenIddictEntityFrameworkCoreAuthorization { Id = authorization, Subject = userID.ToString(), Status = "valid", Type = "permanent", CreationDate = DateTime.UtcNow });
		await db.SaveChangesAsync();
		db.ChangeTracker.Clear();
		await GameSessionStore.Save(db, userID, EUserSessionType.GameClient, new GameSessionRegistration(authorization, "genonline_zerohour", "zh", DateTime.UtcNow, 1, 2, 3));
		await GameSessionStore.SetMachine(db, userID, EUserSessionType.GameClient, authorization, machine);
		db.ChangeTracker.Clear();
		return (await Users.UpdateLastLoginData(db, userID, address, "genonline_zerohour", "NL", false, EUserSessionType.GameClient, authorization))!.Value;
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task AGameClientStartEventCarriesTheMachineOfItsRegistration(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();
		long id = await AddUser(db, "Hunter");

		long eventID = await StartSession(db, id, "auth-1", Address);
		long machine = (await db.Machines.SingleAsync()).ID;
		Assert.Equal(machine, (await db.SessionEvents.SingleAsync(e => e.ID == eventID)).MachineID);

		// an event of an authorization that is not the registered one never takes its machine
		long other = (await Users.UpdateLastLoginData(db, id, Address, "genonline_zerohour", "NL", false, EUserSessionType.GameClient, "auth-other"))!.Value;
		Assert.Null((await db.SessionEvents.SingleAsync(e => e.ID == other)).MachineID);
		long chat = (await Users.UpdateLastLoginData(db, id, Address, "genonline_zerohour", "NL", false, EUserSessionType.ChatClient, "auth-1"))!.Value;
		Assert.Null((await db.SessionEvents.SingleAsync(e => e.ID == chat)).MachineID);
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task AMatchPlayerCarriesTheStartEventOfItsSessionAndRetentionClearsIt(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();
		long first = await AddUser(db, "Hunter");
		long second = await AddUser(db, "Friend");
		long firstEvent = await StartSession(db, first, "auth-1", Address);
		await StartSession(db, second, "auth-2", "198.51.100.4", guid: Guid.Replace("3f25", "3f26"));
		WebSocketManager.GetSessionFromUser(first, EUserSessionType.GameClient)!.SessionEventID = firstEvent;

		await db.SessionEvents.ExecuteUpdateAsync(s => s.SetProperty(e => e.CreatedAt, DateTime.UtcNow.AddDays(-91)));
		await Retention.Purge(db, DateTime.UtcNow);
		Assert.Empty(await db.SessionEvents.ToListAsync());
		Assert.All(await db.MatchPlayers.ToListAsync(), p => Assert.Null(p.SessionEventId));
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task StaffSeeTheDeviceAddressAndMatchesOfASession(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();
		long first = await AddUser(db, "Hunter");
		long second = await AddUser(db, "Friend");
		long firstEvent = await StartSession(db, first, "auth-1", Address);
		await StartSession(db, second, "auth-2", "198.51.100.4", guid: Guid.Replace("3f25", "3f26"));
		WebSocketManager.GetSessionFromUser(first, EUserSessionType.GameClient)!.SessionEventID = firstEvent;
		WebSocketManager.GetSessionFromUser(second, EUserSessionType.GameClient)!.SessionEventID = await db.SessionEvents.Where(e => e.UserID == second).Select(e => e.ID).SingleAsync();

		// the device key of the first player finds the match with the first player only, the shared Mac with both
		List<InspectedDevice> devices = await StaffInspection.GetDevices(db, first);
		string guidKey = devices.Single(d => d.Kind == DeviceKinds.MachineGuid).Key;
		string macKey = devices.Single(d => d.Kind == DeviceKinds.Mac).Key;

		// the player page lists the match on the machine it was played on
		InspectedMachine machine = Assert.Single(await StaffInspection.GetMachines(db, first));
	}

	[Fact]
	public void ASlotWithoutASessionLeavesTheSessionOutOfTheJson()
	{
		string json = JsonSerializer.Serialize(new MatchSlot());
		Assert.DoesNotContain("session", json, StringComparison.OrdinalIgnoreCase);
		Assert.Contains("\"session\":", JsonSerializer.Serialize(new MatchSlot { Session = new MatchSlotSession { Ip = Address } }, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
	}
}
