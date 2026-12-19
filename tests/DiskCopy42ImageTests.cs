using System.Diagnostics;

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
    public void String63_MacOSRomanName_DecodesTheSameEverywhere()
    {
        // "Excel™ 1.5", with the trade mark sign as Mac OS Roman byte 0xAA.
        var name = new String63([.. "Excel"u8, 0xAA, .. " 1.5"u8]);

        Assert.Equal("Excel™ 1.5", name.ToString());
        Span<char> chars = stackalloc char[String63.Size];
        Assert.True(name.TryFormat(chars, out int written));
        Assert.Equal("Excel™ 1.5", chars[..written].ToString());
        Assert.True(name.Equals("Excel™ 1.5"));
        Assert.False(name.Equals("Excel\u00AA 1.5"));
    }
}
