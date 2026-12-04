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

using System;
using System.IO;
using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Configuration;

namespace GenOnlineService
{
	// The client certificate of one leaderboards provider, read from mounted files and read again after they change.
	public sealed class LeaderboardClientCertificate
	{
		private readonly string m_certificatePath;
		private readonly string? m_keyPath;
		private readonly string? m_password;
		private readonly ILogger m_log;
		private readonly object m_lock = new();
		private X509Certificate2 m_current;
		private string m_fingerprint;

		private LeaderboardClientCertificate(string certificatePath, string? keyPath, string? password, ILogger log)
		{
			m_certificatePath = certificatePath;
			m_keyPath = keyPath;
			m_password = password;
			m_log = log;
			m_fingerprint = Fingerprint() ?? string.Empty;
			m_current = Load(certificatePath, keyPath, password);
			Describe("loaded");
		}

		// Null when the section names no certificate, which keeps the plain TLS connection of today.
		public static LeaderboardClientCertificate? FromConfig(IConfigurationSection tls, ILogger log)
		{
			string? path = tls["ClientCertificatePath"];
			if (string.IsNullOrEmpty(path))
				return null;

			string? keyPath = tls["ClientKeyPath"];
			string? password = tls["ClientCertificatePassword"];
			return new LeaderboardClientCertificate(path, string.IsNullOrEmpty(keyPath) ? null : keyPath, string.IsNullOrEmpty(password) ? null : password, log);
		}

		public X509Certificate2 Current
		{
			get
			{
				lock (m_lock)
				{
					string? fingerprint = Fingerprint();
					if (fingerprint != null && fingerprint != m_fingerprint)
					{
						m_fingerprint = fingerprint;
						try
						{
							m_current = Load(m_certificatePath, m_keyPath, m_password);
							Describe("reloaded");
						}
						catch (InvalidOperationException ex)
						{
							// A secret rotation can show a half written file, so the old certificate stays until the next change.
							m_log.LogError(ex, "ExternalLeaderboards client certificate could not be reloaded, the previous one stays in use");
						}
					}

					return m_current;
				}
			}
		}

		private string? Fingerprint() => LeaderboardTls.FileFingerprint(m_certificatePath, m_keyPath);

		private void Describe(string what)
		{
			m_log.LogInformation("ExternalLeaderboards client certificate {What}: subject {Subject}, thumbprint {Thumbprint}, expires {NotAfter:O}",
				what, m_current.Subject, m_current.Thumbprint, m_current.NotAfter.ToUniversalTime());
		}

		internal static X509Certificate2 Load(string certificatePath, string? keyPath, string? password)
		{
			try
			{
				X509Certificate2 certificate;
				if (keyPath == null)
				{
					certificate = X509CertificateLoader.LoadPkcs12FromFile(certificatePath, password);
				}
				else
				{
					using X509Certificate2 pem = password == null
						? X509Certificate2.CreateFromPemFile(certificatePath, keyPath)
						: X509Certificate2.CreateFromEncryptedPemFile(certificatePath, password, keyPath);
					// SChannel on Windows refuses the ephemeral key of a PEM certificate for client authentication.
					certificate = X509CertificateLoader.LoadPkcs12(pem.Export(X509ContentType.Pkcs12), null);
				}

				if (!certificate.HasPrivateKey)
				{
					certificate.Dispose();
					throw new InvalidOperationException($"ExternalLeaderboards client certificate {certificatePath} has no private key");
				}

				return certificate;
			}
			catch (Exception ex) when (ex is CryptographicException or IOException or UnauthorizedAccessException or ArgumentException)
			{
				throw new InvalidOperationException($"ExternalLeaderboards client certificate {certificatePath} could not be loaded: {ex.Message}", ex);
			}
		}
	}

	// The server certificates one provider may present, trusted by their SHA-256 thumbprint instead of any CA, for a
	// self-signed server. Read from a mounted PEM file and read again after it changes, so a rotation lists the old and the
	// new certificate for a while.
	public sealed class LeaderboardPinnedServerCertificates
	{
		private readonly string m_path;
		private readonly ILogger m_log;
		private readonly object m_lock = new();
		private IReadOnlySet<string> m_thumbprints;
		private string m_fingerprint;

		private LeaderboardPinnedServerCertificates(string path, ILogger log)
		{
			m_path = path;
			m_log = log;
			m_fingerprint = LeaderboardTls.FileFingerprint(path) ?? string.Empty;
			m_thumbprints = Load(path, log, "loaded");
		}

		// Null when the section pins no server certificate.
		public static LeaderboardPinnedServerCertificates? FromConfig(IConfigurationSection tls, ILogger log)
		{
			string? path = tls["ServerCertificatePath"];
			return string.IsNullOrEmpty(path) ? null : new LeaderboardPinnedServerCertificates(path, log);
		}

		public static string Thumbprint(byte[] certificate) => Convert.ToHexString(SHA256.HashData(certificate));

		public bool Accepts(System.Security.Cryptography.X509Certificates.X509Certificate? server, SslPolicyErrors errors)
		{
			// A pinned certificate is self-signed, so only its chain may fail. A missing certificate or a wrong host name still refuses it.
			if (server == null || (errors & ~SslPolicyErrors.RemoteCertificateChainErrors) != SslPolicyErrors.None)
				return false;

			return Current.Contains(Thumbprint(server.GetRawCertData()));
		}

		private IReadOnlySet<string> Current
		{
			get
			{
				lock (m_lock)
				{
					string? fingerprint = LeaderboardTls.FileFingerprint(m_path);
					if (fingerprint != null && fingerprint != m_fingerprint)
					{
						m_fingerprint = fingerprint;
						try
						{
							m_thumbprints = Load(m_path, m_log, "reloaded");
						}
						catch (InvalidOperationException ex)
						{
							m_log.LogError(ex, "ExternalLeaderboards pinned server certificates could not be reloaded, the previous ones stay in use");
						}
					}

					return m_thumbprints;
				}
			}
		}

		internal static IReadOnlySet<string> Load(string path, ILogger log, string what)
		{
			X509Certificate2Collection certificates = new();
			try
			{
				certificates.ImportFromPemFile(path);
			}
			catch (Exception ex) when (ex is CryptographicException or IOException or UnauthorizedAccessException)
			{
				throw new InvalidOperationException($"ExternalLeaderboards pinned server certificates {path} could not be loaded: {ex.Message}", ex);
			}

			if (certificates.Count == 0)
				throw new InvalidOperationException($"ExternalLeaderboards pinned server certificates {path} hold no certificate");

			HashSet<string> thumbprints = new(StringComparer.Ordinal);
			foreach (X509Certificate2 certificate in certificates)
			{
				string thumbprint = Thumbprint(certificate.RawData);
				thumbprints.Add(thumbprint);
				log.LogInformation("ExternalLeaderboards pinned server certificate {What}: subject {Subject}, SHA-256 {Thumbprint}, expires {NotAfter:O}",
					what, certificate.Subject, thumbprint, certificate.NotAfter.ToUniversalTime());
				certificate.Dispose();
			}

			return thumbprints;
		}
	}

	public static class LeaderboardTls
	{
		// A Kubernetes secret or config map mount swaps a hidden directory link and leaves the visible file links untouched, so
		// the content is compared instead of the file time. Null while a file is missing for a moment during a swap.
		internal static string? FileFingerprint(params string?[] paths)
		{
			try
			{
				using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
				foreach (string? path in paths)
				{
					if (path != null)
						hash.AppendData(File.ReadAllBytes(path));
				}

				return Convert.ToHexString(hash.GetHashAndReset());
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				return null;
			}
		}

		// Applies the Tls block of a provider section: an optional client certificate, and an optional server trust, either
		// pinned server certificates or a server CA.
		public static void Apply(SocketsHttpHandler handler, IConfigurationSection tls, ILogger log)
		{
			LeaderboardClientCertificate? certificate = LeaderboardClientCertificate.FromConfig(tls, log);
			if (certificate != null)
			{
				handler.SslOptions.ClientCertificates = new X509CertificateCollection { certificate.Current };
				// Each new connection asks again, so a rotated certificate is used once the pooled connections expire.
				handler.SslOptions.LocalCertificateSelectionCallback = (_, _, _, _, _) => certificate.Current;
			}

			string? caPath = tls["ServerCaPath"];
			LeaderboardPinnedServerCertificates? pinned = LeaderboardPinnedServerCertificates.FromConfig(tls, log);
			if (pinned != null)
			{
				if (!string.IsNullOrEmpty(caPath))
					throw new InvalidOperationException("ExternalLeaderboards Tls takes ServerCertificatePath or ServerCaPath, not both");

				handler.SslOptions.RemoteCertificateValidationCallback = (_, server, _, errors) => pinned.Accepts(server, errors);
			}
			else if (!string.IsNullOrEmpty(caPath))
			{
				X509Certificate2Collection roots = LoadCa(caPath);
				handler.SslOptions.RemoteCertificateValidationCallback = (_, server, chain, errors) => ChainsTo(roots, server, chain, errors);
			}
		}

		internal static X509Certificate2Collection LoadCa(string caPath)
		{
			try
			{
				X509Certificate2Collection roots = new();
				roots.ImportFromPemFile(caPath);
				if (roots.Count == 0)
					throw new InvalidOperationException($"ExternalLeaderboards server CA {caPath} holds no certificate");

				return roots;
			}
			catch (Exception ex) when (ex is CryptographicException or IOException or UnauthorizedAccessException)
			{
				throw new InvalidOperationException($"ExternalLeaderboards server CA {caPath} could not be loaded: {ex.Message}", ex);
			}
		}

		internal static bool ChainsTo(X509Certificate2Collection roots, System.Security.Cryptography.X509Certificates.X509Certificate? server, X509Chain? presented, SslPolicyErrors errors)
		{
			// Only the chain is judged against the pinned CA, a missing certificate or a wrong host name still fails.
			if (server == null || (errors & ~SslPolicyErrors.RemoteCertificateChainErrors) != SslPolicyErrors.None)
				return false;

			using X509Chain chain = new();
			chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
			chain.ChainPolicy.CustomTrustStore.AddRange(roots);
			chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
			if (presented != null)
			{
				foreach (X509ChainElement element in presented.ChainElements)
					chain.ChainPolicy.ExtraStore.Add(element.Certificate);
			}

			return chain.Build(server as X509Certificate2 ?? X509CertificateLoader.LoadCertificate(server.GetRawCertData()));
		}
	}
}
