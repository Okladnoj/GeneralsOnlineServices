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

using GenOnlineService.Rest;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text.Json;
using Xunit;

namespace GenOnlineService.Tests;

public class MotdImageHeaderTests
{
	public static byte[] Png(uint width, uint height)
	{
		var bytes = new List<byte> { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R' };
		bytes.AddRange(BigEndian32(width));
		bytes.AddRange(BigEndian32(height));
		bytes.AddRange(new byte[] { 8, 6, 0, 0, 0 });
		return bytes.ToArray();
	}

	// An APP0 and a DHT segment come first, so the reader has to skip segments to reach the frame header
	public static byte[] Jpeg(ushort width, ushort height, byte frameMarker = 0xC0)
	{
		var bytes = new List<byte> { 0xFF, 0xD8, 0xFF, 0xE0, 0, 16, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1, 1, 0, 0, 1, 0, 1, 0, 0 };
		bytes.AddRange(new byte[] { 0xFF, 0xC4, 0, 5, 1, 2, 3 });
		bytes.AddRange(new byte[] { 0xFF, frameMarker, 0, 17, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 3, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1 });
		return bytes.ToArray();
	}

	private static byte[] BigEndian32(uint value) => [(byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value];

	[Fact]
	public void PngSizeComesFromTheHeaderChunk()
	{
		Assert.True(MotdImages.TryReadHeader(Png(300, 120), out string type, out long width, out long height));
		Assert.Equal("image/png", type);
		Assert.Equal(300, width);
		Assert.Equal(120, height);
	}

	[Theory]
	[InlineData(0xC0)]
	[InlineData(0xC1)]
	[InlineData(0xC2)]
	public void JpegSizeComesFromTheFirstFrameMarkerAfterOtherSegments(byte marker)
	{
		Assert.True(MotdImages.TryReadHeader(Jpeg(640, 200, marker), out string type, out long width, out long height));
		Assert.Equal("image/jpeg", type);
		Assert.Equal(640, width);
		Assert.Equal(200, height);
	}

	[Theory]
	[InlineData(0xC4)]
	[InlineData(0xC8)]
	[InlineData(0xCC)]
	[InlineData(0xC3)]
	[InlineData(0xCF)]
	public void JpegMarkersThatAreNoFrameHeaderOrThatTheGameCannotDecodeGiveNoSize(byte marker)
	{
		Assert.False(MotdImages.TryReadHeader(Jpeg(640, 200, marker), out string type, out long width, out long height));
		Assert.Equal("", type);
		Assert.Equal(0, width);
		Assert.Equal(0, height);
	}

	[Fact]
	public void TruncatedAndForeignBytesGiveNoSize()
	{
		byte[] png = Png(10, 10);
		byte[] jpeg = Jpeg(10, 10);
		Assert.False(MotdImages.TryReadHeader(png.AsSpan(0, 20), out _, out _, out _));
		Assert.False(MotdImages.TryReadHeader(jpeg.AsSpan(0, jpeg.Length - 12), out _, out _, out _));
		Assert.False(MotdImages.TryReadHeader([], out _, out _, out _));
		Assert.False(MotdImages.TryReadHeader("GIF89a......................"u8, out _, out _, out _));
		byte[] noHeaderChunk = Png(10, 10);
		noHeaderChunk[12] = (byte)'X';
		Assert.False(MotdImages.TryReadHeader(noHeaderChunk, out _, out _, out _));
	}

	[Fact]
	public void AnImageWithinTheLimitsPasses()
	{
		Assert.Null(MotdImages.Check(Png(1024, 512), out string type, out int width, out int height));
		Assert.Equal(("image/png", 1024, 512), (type, width, height));
		Assert.Null(MotdImages.Check(Jpeg(1, 1), out type, out width, out height));
		Assert.Equal(("image/jpeg", 1, 1), (type, width, height));
	}

	[Fact]
	public void ImagesPastTheLimitsAreRefusedWithAReadableText()
	{
		Assert.Equal("The image is 1025 by 512 pixels. The most is 1024 by 512.", MotdImages.Check(Png(1025, 512), out _, out _, out _));
		Assert.Equal("The image is 1024 by 513 pixels. The most is 1024 by 512.", MotdImages.Check(Jpeg(1024, 513), out _, out _, out _));
		Assert.Equal("The image is 4000000000 by 10 pixels. The most is 1024 by 512.", MotdImages.Check(Png(4000000000, 10), out _, out _, out _));
		Assert.Equal("The image has no size.", MotdImages.Check(Png(0, 10), out _, out _, out _));
		Assert.Equal("The image has no size.", MotdImages.Check(Jpeg(10, 0), out _, out _, out _));
		Assert.Equal("The file is not a PNG or JPEG image.", MotdImages.Check("GIF89a......................"u8, out _, out _, out _));

		byte[] big = new byte[MotdImages.MaximumBytes + 1];
		Png(10, 10).CopyTo(big, 0);
		Assert.Equal("The image is larger than 256 KB.", MotdImages.Check(big, out _, out _, out _));
		Assert.Null(MotdImages.Check(big.AsSpan(0, MotdImages.MaximumBytes), out _, out _, out _));
	}

	[Fact]
	public void TheIdIsTheFirstThirtyTwoHexCharactersOfTheSha256()
	{
		byte[] bytes = Png(5, 5);
		string expected = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()[..32];
		Assert.Equal(expected, MotdImages.IdOf(bytes));
		Assert.Equal(32, MotdImages.IdOf(bytes).Length);
		Assert.True(MotdImages.IsId(expected));
		Assert.False(MotdImages.IsId(expected.ToUpperInvariant()));
		Assert.False(MotdImages.IsId(expected + "0"));
		Assert.False(MotdImages.IsId("../" + expected[3..]));
	}

	[Fact]
	public void OnlyExactImageLinesCountAndOnlyTheFirstFourOfThem()
	{
		string a = new string('a', 32), b = new string('b', 32), c = new string('c', 32), d = new string('d', 32), e = new string('e', 32);
		string motd = $"[img={a}]\r\n  [img={b}]  \nWelcome [img={c}]\n[img={c.ToUpperInvariant()}]\n[img={c[..31]}]\n# [img={c}]\n[img={c}]\n[img={d}]\n[img={e}]\n[img={a}]";
		Assert.Equal(new[] { a, b, c, d }, MotdImages.ReferencedIds(motd));
		Assert.Empty(MotdImages.ReferencedIds(null));
		Assert.Empty(MotdImages.ReferencedIds(""));
	}
}
