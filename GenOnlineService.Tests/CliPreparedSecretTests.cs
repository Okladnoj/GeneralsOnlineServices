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
using Xunit;

namespace GenOnlineService.Tests;

public class CliPreparedSecretTests
{
	[Fact]
	public void NoPreparedValueLeavesTheGeneratedOne()
	{
		Assert.Null(ClientsCli.PreparedSecret(null, true));
		Assert.Null(ClientsCli.PreparedSecret("", true));
		Assert.Null(ApiTokensCli.PreparedToken(null));
	}

	[Fact]
	public void AGeneratedSecretIsAcceptedAsPrepared()
	{
		string secret = ClientRegistry.NewSecret();
		Assert.Equal(secret, ClientsCli.PreparedSecret(secret, true));
	}

	[Theory]
	[InlineData("short")]
	[InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa+")]
	public void AWeakOrMalformedSecretIsRefused(string value)
	{
		Assert.Throws<ClientsCli.CliException>(() => ClientsCli.PreparedSecret(value, true));
	}

	[Fact]
	public void APublicClientRefusesAPreparedSecret()
	{
		Assert.Throws<ClientsCli.CliException>(() => ClientsCli.PreparedSecret(ClientRegistry.NewSecret(), false));
	}

	[Fact]
	public void AGeneratedTokenIsAcceptedAsPrepared()
	{
		string token = ApiTokenFormat.Generate();
		Assert.Equal(token, ApiTokensCli.PreparedToken(token));
	}

	[Theory]
	[InlineData("gopat-short")]
	[InlineData("abcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuv")]
	public void AMalformedTokenIsRefused(string value)
	{
		Assert.Throws<ApiTokensCli.CliException>(() => ApiTokensCli.PreparedToken(value));
	}
}
