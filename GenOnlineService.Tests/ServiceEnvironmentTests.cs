using GenOnlineService.Investigation;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace GenOnlineService.Tests
{
	public class ServiceEnvironmentTests
	{
		private static IConfiguration Config(params (string Key, string? Value)[] values) =>
			new ConfigurationBuilder().AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value))).Build();

		[Fact]
		public void UnsetNameIsDevOnlyOnADevelopmentHost()
		{
		}

		[Fact]
		public void GeoIpPathsComeFromSettingsWithDefaults()
		{
		}
	}
}
