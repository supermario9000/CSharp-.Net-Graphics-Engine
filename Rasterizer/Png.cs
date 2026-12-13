using System.IO.Compression;

//PNG failų rašymas, kad nuotraukas būtų galima atidaryti naršyklėje ar bet kurioje programoje (PPM daug kur neatsidaro).
//PNG = 8 baitų parašas + gabalai (chunks): IHDR (dydis), IDAT (suspausti pikseliai), IEND (pabaiga).
//kiekvienas gabalas: ilgis, 4 raidžių tipas, duomenys, CRC kontrolinė suma
public static class Png
{
	public static void Save(Image img, string path)
	{
		using FileStream file = File.Create(path);
		Write(img, file);
	}

	public static void Write(Image img, Stream stream)
	{
		stream.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); //PNG parašas

		byte[] header = new byte[13];
		WriteBigEndian(header, 0, (uint)img.width);
		WriteBigEndian(header, 4, (uint)img.height);
		header[8] = 8;  //8 bitai kanalui
		header[9] = 2;  //spalvota RGB (be alpha, kaip ir PPM)
		header[10] = 0; //suspaudimo būdas
		header[11] = 0; //filtras
		header[12] = 0; //be "interlace"
		WriteChunk(stream, "IHDR", header);

		//kiekviena eilutė: filtro baitas (0 - be filtro), tada R, G, B kiekvienam pikseliui
		byte[] raw = new byte[img.height * (1 + img.width * 3)];
		int i = 0;
		for (int y = 0; y < img.height; y++)
		{
			raw[i] = 0;
			i++;
			for (int x = 0; x < img.width; x++)
			{
				Pixel p = img.GetPixel(x, y);
				raw[i] = p.R;
				raw[i + 1] = p.G;
				raw[i + 2] = p.B;
				i += 3;
			}
		}

		MemoryStream compressed = new MemoryStream();
		using (ZLibStream zlib = new ZLibStream(compressed, CompressionLevel.Optimal, true))
		{
			zlib.Write(raw);
		}
		WriteChunk(stream, "IDAT", compressed.ToArray());
		WriteChunk(stream, "IEND", new byte[0]);
	}

	private static void WriteChunk(Stream stream, string type, byte[] data)
	{
		byte[] typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
		byte[] number = new byte[4];

		WriteBigEndian(number, 0, (uint)data.Length);
		stream.Write(number);
		stream.Write(typeBytes);
		stream.Write(data);

		uint crc = Crc32(typeBytes, 0xFFFFFFFF);
		crc = Crc32(data, crc) ^ 0xFFFFFFFF;
		WriteBigEndian(number, 0, crc);
		stream.Write(number);
	}

	//PNG skaičius rašo didesniu baitu pirmu (big endian)
	private static void WriteBigEndian(byte[] buffer, int offset, uint value)
	{
		buffer[offset] = (byte)(value >> 24);
		buffer[offset + 1] = (byte)(value >> 16);
		buffer[offset + 2] = (byte)(value >> 8);
		buffer[offset + 3] = (byte)value;
	}

	//CRC-32 kontrolinė suma: leidžia programai patikrinti, ar failas nesugadintas
	private static readonly uint[] crcTable = MakeCrcTable();

	private static uint[] MakeCrcTable()
	{
		uint[] table = new uint[256];
		for (uint n = 0; n < 256; n++)
		{
			uint c = n;
			for (int k = 0; k < 8; k++)
			{
				if ((c & 1) != 0)
				{
					c = 0xEDB88320 ^ (c >> 1);
				}
				else
				{
					c = c >> 1;
				}
			}
			table[n] = c;
		}
		return table;
	}

	private static uint Crc32(byte[] data, uint crc)
	{
		foreach (byte b in data)
		{
			crc = crcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
		}
		return crc;
	}
}
