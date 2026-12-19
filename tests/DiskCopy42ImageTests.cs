using System.Buffers.Binary;
using System.Diagnostics;
using MacTypes;

namespace DiskCopyReader.Tests;

public class DiskCopy42ImageTests
{
    [Theory]
    [InlineData("ftp.apple.asimov.net/images/applelisa/Apple Lisa Software - Disk Images_Lisa MacWorks 3.0 Mac Sys.image")]
    [InlineData("ftp.apple.asimov.net/images/applelisa/Apple Lisa Software - Disk Images_Lisa MacWorks 3.0.image")]
    [InlineData("ftp.apple.asimov.net/images/applelisa/Apple Lisa Software - Disk Images_LisaGuide.image")]
    [InlineData("ftp.apple.asimov.net/images/applelisa/LISA CALENDAR (Master).image")]
    [InlineData("MacWrite and Paint 1.0.dsk")]
    [InlineData("MacWrite 4.5.image")]
    [InlineData("LisaOS2/Lisa Office System 2.0 1.image")]
    [InlineData("LisaOS2/Lisa Office System 2.0 2.image")]
    [InlineData("LisaOS2/Lisa Office System 2.0 3.image")]
    [InlineData("LisaOS2/Lisa Office System 2.0 4.image")]
    [InlineData("LisaOS2/Lisa Office System 2.0 5.image")]
    [InlineData("gsosinstalldisks/Disk 1 of 7-Install")]
    [InlineData("gsosinstalldisks/Disk 2 of 7-SystemDisk")]
    [InlineData("gsosinstalldisks/Disk 3 of 7-SystemTools1")]
    [InlineData("gsosinstalldisks/Disk 4 of 7-SystemTools2")]
    [InlineData("gsosinstalldisks/Disk 5 of 7-Fonts")]
    [InlineData("gsosinstalldisks/Disk 6 of 7-synthLAB")]
    [InlineData("gsosinstalldisks/Disk 7 of 7-Apple II Setup")]
    [InlineData("BLU090_400k.dc42")]
    [InlineData("DART 1.5.3.image")]
    public void Ctor_Stream(string diskName)
    {
        var filePath = Path.Combine("Samples", diskName);
        using var stream = File.OpenRead(filePath);
        var image = new DiskCopy42Image(stream);
        DumpImage(image);
        ExportImage(image, Path.Combine("Output", Path.GetFileNameWithoutExtension(diskName)));
    }

    [Fact]
    public void Ctor_NullStream_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>("stream", () => new DiskCopy42Image(null!));
    }

    private static void DumpImage(DiskCopy42Image image)
    {
        Debug.WriteLine($"Image Name: {image.Header.ImageName}");
        Debug.WriteLine($"Disk Encoding: {image.Header.Encoding}");
        Debug.WriteLine($"Disk Format: {image.Header.Format}");
        Debug.WriteLine($"Data Size: {image.Header.DataSize} bytes");
        Debug.WriteLine($"Tag Size: {image.Header.TagSize} bytes");
        Debug.WriteLine("");
    }

    private static void ExportImage(DiskCopy42Image image, string path)
    {
        // Ensure the output directory exists
        Directory.CreateDirectory(path);

        // Sanitize file names for filesystem compatibility
        var safeName = SanitizeName(image.Header.ImageName) + ".dsk";
        var filePath = Path.Combine(path, safeName);
        File.WriteAllBytes(filePath, image.ImageData);
    }

    private static string SanitizeName(string name)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        foreach (var invalidChar in invalidChars)
        {
            name = name.Replace(invalidChar, '_');
        }

        return name;
    }

    [Fact]
    public void Header_MacOSRomanName_DecodesTheSameEverywhere()
    {
        // "Excel™ 1.5", with the trade mark sign as Mac OS Roman byte 0xAA.
        var header = new DC42Header(CreateHeader([.. "Excel"u8, 0xAA, .. " 1.5"u8]));
        Str63 name = header.ImageName;

        Assert.Equal(10, name.Length);
        Assert.Equal("Excel™ 1.5", name.ToString());
        Span<char> chars = stackalloc char[Str63.Capacity];
        Assert.True(name.TryFormat(chars, out int written));
        Assert.Equal("Excel™ 1.5", chars[..written].ToString());
        Assert.True(name.Equals("Excel™ 1.5"));
        Assert.False(name.Equals("Excel\u00AA 1.5"));
    }

    [Fact]
    public void Header_NameWithNul_KeepsTheLengthBytesCount()
    {
        // The length byte counts the text, so a NUL inside it is part of the name.
        var header = new DC42Header(CreateHeader([.. "A"u8, 0, .. "B"u8]));

        Assert.Equal(3, header.ImageName.Length);
        Assert.Equal("A\0B", header.ImageName.ToString());
    }

    [Fact]
    public void Header_NameLongerThan63_ThrowsArgumentException()
    {
        byte[] data = CreateHeader("Disk"u8);
        data[0] = Str63.Capacity + 1;

        Assert.Throws<ArgumentException>("data", () => new DC42Header(data));
    }

    [Fact]
    public void Header_MaximumLengthName_ReadsAll63Bytes()
    {
        byte[] text = new byte[Str63.Capacity];
        text.AsSpan().Fill((byte)'x');
        var header = new DC42Header(CreateHeader(text));

        Assert.Equal(new string('x', Str63.Capacity), header.ImageName.ToString());
    }

    [Fact]
    public void MfsTag_LastModificationDate_IsWallClockTime()
    {
        byte[] data = new byte[MfsTag.Size];
        // 1984-01-24 09:30:00 is 2,526,629,400 seconds after 1904-01-01 00:00:00.
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8), 2_526_629_400);
        var tag = new MfsTag(data);

        DateTime date = tag.LastModificationDate.ToDateTime();
        Assert.Equal(new DateTime(1984, 1, 24, 9, 30, 0), date);
        Assert.Equal(DateTimeKind.Unspecified, date.Kind);
        Assert.Equal("1984-01-24T09:30:00", tag.LastModificationDate.ToString());
    }

    // An 800K GCR header with the given image name.
    private static byte[] CreateHeader(ReadOnlySpan<byte> name)
    {
        byte[] data = new byte[DC42Header.Size];
        data[0] = (byte)name.Length;
        name.CopyTo(data.AsSpan(1));
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(64), 819_200);
        data[80] = (byte)DiskEncoding.GCR800k;
        data[81] = (byte)DiskFormat.Mac800k;
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(82), 0x0100);
        return data;
    }
}
