using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

public sealed class MetaIndexTests
{
    [Fact]
    public void FromDirectoryReadsGuidsFromCsMetaFiles()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var subDir = Path.Combine(tempDir, "Scripts");
            Directory.CreateDirectory(subDir);

            File.WriteAllText(Path.Combine(tempDir, "A.cs.meta"), "fileFormatVersion: 2\nguid: 1234567890abcdef1234567890abcdef\n");
            File.WriteAllText(Path.Combine(subDir, "B.cs.meta"), "fileFormatVersion: 2\nguid: fedcba0987654321fedcba0987654321\n");
            File.WriteAllText(Path.Combine(tempDir, "C.txt"), "not a meta file");

            var index = MetaIndex.FromDirectory(tempDir);

            Assert.Equal(2, index.Guids.Count);
            Assert.Contains("1234567890abcdef1234567890abcdef", index.Guids);
            Assert.Contains("fedcba0987654321fedcba0987654321", index.Guids);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void FromDirectoryInvalidDirectoryThrowsDirectoryNotFoundException()
    {
        var nonExistent = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Assert.Throws<DirectoryNotFoundException>(() => MetaIndex.FromDirectory(nonExistent));
    }

    [Fact]
    public void FromDirectoryNullOrEmptyThrowsArgumentException()
    {
        Assert.Throws<ArgumentNullException>(() => MetaIndex.FromDirectory(null!));
        Assert.Throws<ArgumentException>(() => MetaIndex.FromDirectory(string.Empty));
    }
}
