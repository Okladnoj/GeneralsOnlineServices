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
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Xunit;

namespace GenOnlineService.Tests;

[Collection(AdminAreaCollection.Name)]
public class NameClaimsTests
{
	private const string Verifier = "a-code-verifier-long-enough-for-pkce-0123456789-abcdefghij";

	private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

	private static JsonElement Payload(string jwt)
	{
		string body = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
		return JsonDocument.Parse(Convert.FromBase64String(body.PadRight(body.Length + (4 - body.Length % 4) % 4, '='))).RootElement;
	}

	private static async Task<JsonElement> SignIn(AccountsBrowser browser)
	{
		string challenge = Base64Url(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(Verifier)));
		PageResponse authorized = await browser.Get($"/oauth/authorize?client_id=genonline_zerohour&response_type=code&redirect_uri=http%3A%2F%2F127.0.0.1%2Fcallback&scope=openid%20offline_access%20game&state=s&code_challenge={challenge}&code_challenge_method=S256");
		Assert.StartsWith("http://127.0.0.1/callback?code=", authorized.Location);
		string code = System.Web.HttpUtility.ParseQueryString(new Uri(authorized.Location!).Query)["code"]!;
		PageResponse issued = await browser.Post("/oauth/token", new()
		{
			["grant_type"] = "authorization_code", ["code"] = code, ["redirect_uri"] = "http://127.0.0.1/callback",
			["client_id"] = "genonline_zerohour", ["code_verifier"] = Verifier
		});
		Assert.Equal(200, issued.Status);
		return JsonDocument.Parse(issued.Body).RootElement;
	}

	private static async Task<JsonElement> UserInfo(AccountsBrowser browser, string accessToken)
	{
		browser.Headers["Authorization"] = "Bearer " + accessToken;
		PageResponse info = await browser.Get("/oauth/userinfo");
		Assert.Equal(200, info.Status);
		return JsonDocument.Parse(info.Body).RootElement;
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task PreferredUsernameCarriesTheTagAndNameStaysBare(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		AccountsBrowser browser = await AgreementGateTests.Browser(probe);
		Assert.Equal(302, (await PasswordPagesTests.SignUp(browser, "Tagged", "tagged@example.org", "a long enough password")).Status);
		User user = (await PasswordPagesTests.UserByEmail(probe, "tagged@example.org"))!;
		string full = "Tagged#" + user.NameTag.ToString("D4");

		JsonElement tokens = await SignIn(browser);
		JsonElement idToken = Payload(tokens.GetProperty("id_token").GetString()!);
		Assert.Equal(user.ID.ToString(), idToken.GetProperty("sub").GetString());
		Assert.Equal("Tagged", idToken.GetProperty("name").GetString());
		Assert.Equal(full, idToken.GetProperty("preferred_username").GetString());

		string access = tokens.GetProperty("access_token").GetString()!;
		JsonElement info = await UserInfo(browser, access);
		Assert.Equal(user.ID.ToString(), info.GetProperty("sub").GetString());
		Assert.Equal("Tagged", info.GetProperty("name").GetString());
		Assert.Equal(full, info.GetProperty("preferred_username").GetString());

		// an account that still owes a name has no full name to give: never "#1234"
		await using (AppDbContext db = probe.Open())
		{
			await db.Users.Where(u => u.ID == user.ID).ExecuteUpdateAsync(s => s.SetProperty(u => u.NameRequiredAt, DateTime.UtcNow).SetProperty(u => u.Username, String.Empty));
		}
		JsonElement owed = await UserInfo(browser, access);
		Assert.Equal(String.Empty, owed.GetProperty("name").GetString());
		Assert.Equal(String.Empty, owed.GetProperty("preferred_username").GetString());
	}
}
