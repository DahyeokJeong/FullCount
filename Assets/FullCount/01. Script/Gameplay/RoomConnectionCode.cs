using System;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace FullCount {

public static class RoomConnectionCode
{
	private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

	private const string ShortAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

	public static string GenerateShortCode()
	{
		byte[] array = new byte[1];
		using RandomNumberGenerator randomNumberGenerator = RandomNumberGenerator.Create();
		char[] array2 = new char[4];
		for (int i = 0; i < array2.Length; i++)
		{
			do
			{
				randomNumberGenerator.GetNonZeroBytes(array);
			}
			while (array[0] > 252);
			array2[i] = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"[(array[0] - 1) % "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Length];
		}
		return new string(array2);
	}

	public static bool TryNormalizeShortCode(string input, out string code)
	{
		code = input?.Trim().ToUpperInvariant() ?? "";
		if (code.Length != 4)
		{
			return false;
		}
		string text = code;
		foreach (char value in text)
		{
			if ("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".IndexOf(value) < 0)
			{
				return false;
			}
		}
		return true;
	}

	public static string Encode(string address, int port)
	{
		if (!NetworkConnectionController.TryParseHostAddress(address, out var address2) || port < 1 || port > 65535)
		{
			throw new ArgumentException("Invalid LAN endpoint.");
		}
		byte[] addressBytes = IPAddress.Parse(address2).GetAddressBytes();
		byte[] array = new byte[7];
		Array.Copy(addressBytes, array, 4);
		array[4] = (byte)(port >> 8);
		array[5] = (byte)port;
		array[6] = Checksum(array);
		ulong num = 0uL;
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			num = (num << 8) | b;
		}
		char[] array3 = new char[12];
		for (int num2 = 11; num2 >= 0; num2--)
		{
			array3[num2] = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"[(int)(num & 0x1F)];
			num >>= 5;
		}
		string text = new string(array3);
		return "FC-" + text.Substring(0, 4) + "-" + text.Substring(4, 4) + "-" + text.Substring(8, 4);
	}

	public static bool TryDecode(string code, out string address, out int port)
	{
		address = "";
		port = 0;
		if (string.IsNullOrWhiteSpace(code) || code.Length > 32)
		{
			return false;
		}
		StringBuilder stringBuilder = new StringBuilder();
		string text = code.Trim().ToUpperInvariant();
		foreach (char c in text)
		{
			if (c != '-' && !char.IsWhiteSpace(c))
			{
				stringBuilder.Append(c);
			}
		}
		string text2 = stringBuilder.ToString();
		if (text2.StartsWith("FC"))
		{
			text2 = text2.Substring(2);
		}
		if (text2.Length != 12)
		{
			return false;
		}
		ulong num = 0uL;
		for (int j = 0; j < text2.Length; j++)
		{
			int num2 = "0123456789ABCDEFGHJKMNPQRSTVWXYZ".IndexOf(text2[j]);
			if (num2 < 0 || (j == 0 && num2 > 1))
			{
				return false;
			}
			num = (num << 5) | (uint)num2;
		}
		byte[] array = new byte[7];
		for (int num3 = 6; num3 >= 0; num3--)
		{
			array[num3] = (byte)num;
			num >>= 8;
		}
		if (array[6] != Checksum(array))
		{
			return false;
		}
		port = (array[4] << 8) | array[5];
		if (port == 0)
		{
			return false;
		}
		return NetworkConnectionController.TryParseHostAddress($"{array[0]}.{array[1]}.{array[2]}.{array[3]}", out address);
	}

	private static byte Checksum(byte[] bytes)
	{
		byte b = 165;
		for (int i = 0; i < 6; i++)
		{
			b ^= bytes[i];
			for (int j = 0; j < 8; j++)
			{
				b = (byte)(((b & 0x80) != 0) ? ((b << 1) ^ 7) : (b << 1));
			}
		}
		return b;
	}
}

}
