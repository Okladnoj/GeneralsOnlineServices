/*
**    GeneralsOnline Game Services - Backend Services for Command & Conquer Generals Online: Zero Hour
**    Copyright (C) 2025  GeneralsOnline Development Team
**
**    This program is free software: you can redistribute it and/or modify
**    it under the terms of the GNU Affero General Public License as
**    published by the Free Software Foundation, either version 3 of the
**    License, or (at your option) any later version.
**
**    This program is distributed in the hope that it will be useful,
**    but WITHOUT ANY WARRANTY; without even the implied warranty of
**    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
**    GNU Affero General Public License for more details.
**
**    You should have received a copy of the GNU Affero General Public License
**    along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using GenOnlineService.Identity;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace GenOnlineService.Tests;

internal sealed class AdminBrowser
{
	public const string Host = "accounts.test";
	private readonly IServiceProvider m_services;
	// one jar per host, as a browser keeps host-only cookies
	private readonly Dictionary<string, Dictionary<string, string>> m_jars = new(StringComparer.OrdinalIgnoreCase);

	public string HostName { get; set; } = Host;

	public string Scheme { get; set; } = "http";

	public Dictionary<string, string> Jar(string host) => m_jars.TryGetValue(host, out Dictionary<string, string>? jar) ? jar : m_jars[host] = new();

	public AdminBrowser(ProbeDatabase probe, params (string Key, string Value)[] extra) : this(probe, (Action<IServiceCollection>?)null, extra)
	{
	}

	public AdminBrowser(ProbeDatabase probe, Action<IServiceCollection>? configure, params (string Key, string Value)[] extra)
	{

		ServiceCollection services = new();
		services.AddLogging();
		services.AddRouting();
		services.AddControllers().AddApplicationPart(typeof(AccountsController).Assembly);
		// the perm:<name> policies of the host; the handler maps the probe database's roles with the real role table,
		// as the process-wide role cache (StaffRoles) would mix up the user ids of parallel probe databases
		services.AddAuthorization();
		configure?.Invoke(services);
		m_services = services.BuildServiceProvider();
	}

	public AccountsSettings Settings { get; }

	public Task SeedClients() => AccountsSetup.SeedClients(m_services, Settings);

	// What the service itself fetches over HTTP (its OAuth client's discovery and code exchange), answered by this pipeline: no cookies
	public DelegatingHandler BackChannel() => new PipelineHandler(this);

	// a delegating handler that never delegates: OpenIddict insists on its own primary handler
	private sealed class PipelineHandler : DelegatingHandler
	{

		public PipelineHandler(AdminBrowser browser)
		{
		}
	}

	public async Task SignUp(string name, string email)
	{
	}
}

internal static class AdminArea
{

	public static string ErrorOf(PageResponse response) => JsonDocument.Parse(response.Body).RootElement.GetProperty("error").GetString()!;
}
