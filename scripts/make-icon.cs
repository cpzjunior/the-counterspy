#:property PublishAot=false
// Draws the application icon in code and writes src/TheCounterspy/Icon.ico (window and .exe
// icon, several sizes) and src/TheCounterspy/Icon.bmp (window icon on Linux and macOS).
// Run from the repository root:
//
//     dotnet run scripts/make-icon.cs
//
// The picture is an agent with a hat, dark glasses and a turned-up collar, on a midnight-blue tile. Shapes are
// drawn at four times the final size and averaged down, which smooths the edges.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Numerics;

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var folder = Path.Combine(root, "src", "TheCounterspy");
var sizes = new[] { 16, 24, 32, 48, 64, 128, 256 };

var pngs = new List<byte[]>();
foreach (var size in sizes)
{
    pngs.Add(Png.Encode(Icon.Render(size), size));
}

File.WriteAllBytes(Path.Combine(folder, "Icon.ico"), Ico.Pack(sizes, pngs));
File.WriteAllBytes(Path.Combine(folder, "Icon.bmp"), Bmp.Encode(Icon.Render(128), 128));
Console.WriteLine($"Wrote {Path.Combine(folder, "Icon.ico")} and Icon.bmp");

/// <summary>The drawing itself, in a unit square (0 to 1).</summary>
internal static class Icon
{
    private const int Supersample = 4;

    public static Vector4[] Render(int size)
    {
        var big = size * Supersample;
        var canvas = new Canvas(big);

        // Background: a rounded tile with a round spotlight.
        canvas.RoundedRect(0.02f, 0.02f, 0.98f, 0.98f, 0.2f, Rgb(12, 16, 28));
        canvas.RoundedRect(0.06f, 0.06f, 0.94f, 0.94f, 0.17f, Rgb(30, 38, 66));
        canvas.Circle(new Vector2(0.5f, 0.52f), 0.37f, Rgb(255, 196, 72));

        // The coat, with its collar turned up.
        var coat = Rgb(66, 54, 48);
        canvas.RoundedRect(0.24f, 0.7f, 0.76f, 0.94f, 0.08f, coat);
        canvas.Line(new Vector2(0.32f, 0.74f), new Vector2(0.43f, 0.93f), 0.12f, Rgb(92, 76, 66));
        canvas.Line(new Vector2(0.68f, 0.74f), new Vector2(0.57f, 0.93f), 0.12f, Rgb(92, 76, 66));

        // Face and dark glasses.
        canvas.Circle(new Vector2(0.5f, 0.55f), 0.18f, Rgb(244, 206, 172));
        var glasses = Rgb(18, 20, 30);
        canvas.RoundedRect(0.34f, 0.5f, 0.48f, 0.59f, 0.03f, glasses);
        canvas.RoundedRect(0.52f, 0.5f, 0.66f, 0.59f, 0.03f, glasses);
        canvas.Line(new Vector2(0.32f, 0.52f), new Vector2(0.68f, 0.52f), 0.025f, glasses);
        canvas.Line(new Vector2(0.38f, 0.57f), new Vector2(0.42f, 0.53f), 0.014f, Rgb(210, 230, 255));
        canvas.Line(new Vector2(0.56f, 0.57f), new Vector2(0.6f, 0.53f), 0.014f, Rgb(210, 230, 255));

        // The hat goes last: its brim covers the top of the glasses' frame.
        canvas.RoundedRect(0.3f, 0.2f, 0.7f, 0.44f, 0.1f, coat);
        canvas.RoundedRect(0.3f, 0.35f, 0.7f, 0.42f, 0.005f, glasses);
        canvas.RoundedRect(0.17f, 0.4f, 0.83f, 0.47f, 0.034f, coat);

        return canvas.Downsample(Supersample);
    }

    private static Vector4 Rgb(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f, 1f);
}

/// <summary>A tiny software painter: shapes are tested pixel by pixel, the last one drawn wins.</summary>
internal sealed class Canvas
{
    private readonly int _size;
    private readonly Vector4[] _pixels;

    public Canvas(int size)
    {
        _size = size;
        _pixels = new Vector4[size * size];
    }

    public void Circle(Vector2 center, float radius, Vector4 color) =>
        Fill(center - new Vector2(radius), center + new Vector2(radius), point => Vector2.Distance(point, center) <= radius, color);

    public void Ring(Vector2 center, float radius, float width, Vector4 color) =>
        Fill(center - new Vector2(radius + width), center + new Vector2(radius + width), point => MathF.Abs(Vector2.Distance(point, center) - radius) <= width / 2f, color);

    public void Line(Vector2 from, Vector2 to, float width, Vector4 color)
    {
        var min = Vector2.Min(from, to) - new Vector2(width);
        var max = Vector2.Max(from, to) + new Vector2(width);
        Fill(min, max, point => DistanceToSegment(point, from, to) <= width / 2f, color);
    }

    public void RoundedRect(float left, float top, float right, float bottom, float corner, Vector4 color) =>
        Fill(new Vector2(left, top), new Vector2(right, bottom), point =>
        {
            var x = Math.Clamp(point.X, left + corner, right - corner);
            var y = Math.Clamp(point.Y, top + corner, bottom - corner);
            return Vector2.Distance(point, new Vector2(x, y)) <= corner;
        }, color);

    public Vector4[] Downsample(int factor)
    {
        var size = _size / factor;
        var result = new Vector4[size * size];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var sum = Vector4.Zero;
                for (var dy = 0; dy < factor; dy++)
                {
                    for (var dx = 0; dx < factor; dx++)
                    {
                        sum += _pixels[(y * factor + dy) * _size + x * factor + dx];
                    }
                }

                result[y * size + x] = sum / (factor * factor);
            }
        }

        return result;
    }

    private void Fill(Vector2 min, Vector2 max, Func<Vector2, bool> inside, Vector4 color)
    {
        var x0 = Math.Max(0, (int)(min.X * _size));
        var y0 = Math.Max(0, (int)(min.Y * _size));
        var x1 = Math.Min(_size - 1, (int)(max.X * _size) + 1);
        var y1 = Math.Min(_size - 1, (int)(max.Y * _size) + 1);
        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                if (inside(new Vector2((x + 0.5f) / _size, (y + 0.5f) / _size)))
                {
                    _pixels[y * _size + x] = color;
                }
            }
        }
    }

    private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var t = Math.Clamp(Vector2.Dot(point - a, ab) / ab.LengthSquared(), 0f, 1f);
        return Vector2.Distance(point, a + ab * t);
    }
}

/// <summary>Minimal PNG writer: 8-bit RGBA, no filtering, zlib-compressed.</summary>
internal static class Png
{
    private static readonly uint[] CrcTable = BuildCrcTable();

    public static byte[] Encode(Vector4[] pixels, int size)
    {
        var raw = new MemoryStream();
        for (var y = 0; y < size; y++)
        {
            raw.WriteByte(0);
            for (var x = 0; x < size; x++)
            {
                var p = pixels[y * size + x];
                raw.WriteByte(ToByte(p.W > 0f ? p.X / p.W : 0f));
                raw.WriteByte(ToByte(p.W > 0f ? p.Y / p.W : 0f));
                raw.WriteByte(ToByte(p.W > 0f ? p.Z / p.W : 0f));
                raw.WriteByte(ToByte(p.W));
            }
        }

        var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            raw.Position = 0;
            raw.CopyTo(zlib);
        }

        var output = new MemoryStream();
        output.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        var header = new byte[13];
        WriteBigEndian(header, 0, (uint)size);
        WriteBigEndian(header, 4, (uint)size);
        header[8] = 8;
        header[9] = 6;
        Chunk(output, "IHDR", header);
        Chunk(output, "IDAT", compressed.ToArray());
        Chunk(output, "IEND", Array.Empty<byte>());
        return output.ToArray();
    }

    internal static byte ToByte(float value) => (byte)Math.Clamp((int)MathF.Round(value * 255f), 0, 255);

    private static void Chunk(Stream output, string type, byte[] data)
    {
        var length = new byte[4];
        WriteBigEndian(length, 0, (uint)data.Length);
        output.Write(length);
        var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
        output.Write(typeBytes);
        output.Write(data);
        var crc = 0xFFFFFFFFu;
        foreach (var b in typeBytes)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        foreach (var b in data)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        var crcBytes = new byte[4];
        WriteBigEndian(crcBytes, 0, crc ^ 0xFFFFFFFFu);
        output.Write(crcBytes);
    }

    private static void WriteBigEndian(byte[] buffer, int offset, uint value)
    {
        buffer[offset] = (byte)(value >> 24);
        buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8);
        buffer[offset + 3] = (byte)value;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (var n = 0u; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}

/// <summary>An .ico file is a small directory of images; modern Windows accepts PNG images inside.</summary>
internal static class Ico
{
    public static byte[] Pack(int[] sizes, List<byte[]> pngs)
    {
        var output = new MemoryStream();
        var writer = new BinaryWriter(output);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)sizes.Length);
        var offset = 6 + 16 * sizes.Length;
        for (var i = 0; i < sizes.Length; i++)
        {
            // A size of 256 is written as 0: the field is one byte.
            writer.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
            writer.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write(pngs[i].Length);
            writer.Write(offset);
            offset += pngs[i].Length;
        }

        foreach (var png in pngs)
        {
            writer.Write(png);
        }

        return output.ToArray();
    }
}

/// <summary>24-bit BMP (bottom row first, rows padded to 4 bytes), what MonoGame loads as the window icon.</summary>
internal static class Bmp
{
    public static byte[] Encode(Vector4[] pixels, int size)
    {
        var rowBytes = (size * 3 + 3) / 4 * 4;
        var imageBytes = rowBytes * size;
        var output = new MemoryStream();
        var writer = new BinaryWriter(output);
        writer.Write((byte)'B');
        writer.Write((byte)'M');
        writer.Write(54 + imageBytes);
        writer.Write(0);
        writer.Write(54);
        writer.Write(40);
        writer.Write(size);
        writer.Write(size);
        writer.Write((ushort)1);
        writer.Write((ushort)24);
        writer.Write(0);
        writer.Write(imageBytes);
        writer.Write(3780);
        writer.Write(3780);
        writer.Write(0);
        writer.Write(0);
        for (var y = size - 1; y >= 0; y--)
        {
            for (var x = 0; x < size; x++)
            {
                // No alpha in a 24-bit BMP: transparent corners become the window's dark teal.
                var p = pixels[y * size + x];
                var background = new Vector3(18f, 50f, 52f) / 255f;
                var color = new Vector3(p.X, p.Y, p.Z) + background * (1f - p.W);
                writer.Write(Png.ToByte(color.Z));
                writer.Write(Png.ToByte(color.Y));
                writer.Write(Png.ToByte(color.X));
            }

            for (var pad = size * 3; pad < rowBytes; pad++)
            {
                writer.Write((byte)0);
            }
        }

        return output.ToArray();
    }
}
