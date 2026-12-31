using NinePins.Desktop.Infrastructure;

namespace NinePins.Tests.Desktop;

public sealed class AppPathsTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "NinePins.Tests", $"AppPaths-{Guid.NewGuid():N}");
    private readonly string _programDirectory;
    private readonly string _localApplicationData;

    public AppPathsTests()
    {
        _programDirectory = Path.Combine(_root, "program");
        _localApplicationData = Path.Combine(_root, "local");
        Directory.CreateDirectory(_programDirectory);
    }

    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Detect_NoPortableFileNoVariable_PerUserFolder()
    {
        var paths = AppPaths.Detect(_programDirectory, null, _localApplicationData);

        Assert.Equal(DataDirectorySource.Default, paths.Source);
        Assert.False(paths.IsPortable);
        Assert.Equal(Path.Combine(_localApplicationData, "NinePins"), paths.DataDirectory);
        Assert.Equal(Path.Combine(_localApplicationData, "NinePins", "ninepins.db"), paths.DatabaseFile);
        Assert.Equal(Path.Combine(_localApplicationData, "NinePins", "logs"), paths.LogDirectory);
    }

    [Fact]
    public void Detect_PortableFileNextToExecutable_FolderNextToExecutable()
    {
        File.WriteAllText(Path.Combine(_programDirectory, AppPaths.PortableFileName), string.Empty);

        var paths = AppPaths.Detect(_programDirectory, null, _localApplicationData);

        Assert.Equal(DataDirectorySource.PortableFile, paths.Source);
        Assert.True(paths.IsPortable);
        Assert.Equal(Path.Combine(_programDirectory, "NinePinsData"), paths.DataDirectory);
        Assert.Equal(Path.Combine(_programDirectory, "NinePinsData", "logs"), paths.LogDirectory);
    }

    [Fact]
    public void Detect_PortableFileInParentFolder_FolderNextToTheFile()
    {
        File.WriteAllText(Path.Combine(_root, AppPaths.PortableFileName), string.Empty);

        // like AppContext.BaseDirectory with a separator at the end
        var paths = AppPaths.Detect(_programDirectory + Path.DirectorySeparatorChar, null, _localApplicationData);

        Assert.Equal(DataDirectorySource.PortableFile, paths.Source);
        Assert.Equal(Path.Combine(_root, "NinePinsData"), paths.DataDirectory);
    }

    [Fact]
    public void Detect_PortableFileInBothFolders_ProgramFolderWins()
    {
        File.WriteAllText(Path.Combine(_root, AppPaths.PortableFileName), string.Empty);
        File.WriteAllText(Path.Combine(_programDirectory, AppPaths.PortableFileName), string.Empty);

        var paths = AppPaths.Detect(_programDirectory, null, _localApplicationData);

        Assert.Equal(Path.Combine(_programDirectory, "NinePinsData"), paths.DataDirectory);
    }

    [Fact]
    public void Detect_VariableWithAbsolutePath_ThatFolder()
    {
        var dataDirectory = Path.Combine(_root, "elsewhere");

        var paths = AppPaths.Detect(_programDirectory, dataDirectory, _localApplicationData);

        Assert.Equal(DataDirectorySource.EnvironmentVariable, paths.Source);
        Assert.True(paths.IsPortable);
        Assert.Equal(dataDirectory, paths.DataDirectory);
    }

    [Fact]
    public void Detect_VariableWithRelativePath_RelativeToProgramDirectory()
    {
        var paths = AppPaths.Detect(_programDirectory, Path.Combine("..", "data"), _localApplicationData);

        Assert.Equal(DataDirectorySource.EnvironmentVariable, paths.Source);
        Assert.Equal(Path.Combine(_root, "data"), paths.DataDirectory);
    }

    [Fact]
    public void Detect_VariableWithRelativePathAndPortableFileInParentFolder_RelativeToTheFile()
    {
        File.WriteAllText(Path.Combine(_root, AppPaths.PortableFileName), string.Empty);

        var paths = AppPaths.Detect(_programDirectory + Path.DirectorySeparatorChar, "data", _localApplicationData);

        Assert.Equal(DataDirectorySource.EnvironmentVariable, paths.Source);
        Assert.Equal(Path.Combine(_root, "data"), paths.DataDirectory);
    }

    [Fact]
    public void Detect_VariableAndPortableFile_VariableWins()
    {
        File.WriteAllText(Path.Combine(_programDirectory, AppPaths.PortableFileName), string.Empty);
        var dataDirectory = Path.Combine(_root, "elsewhere");

        var paths = AppPaths.Detect(_programDirectory, dataDirectory, _localApplicationData);

        Assert.Equal(DataDirectorySource.EnvironmentVariable, paths.Source);
        Assert.Equal(dataDirectory, paths.DataDirectory);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Detect_BlankVariable_Ignored(string variable)
    {
        var paths = AppPaths.Detect(_programDirectory, variable, _localApplicationData);

        Assert.Equal(DataDirectorySource.Default, paths.Source);
    }

    [Fact]
    public void CreateDirectories_MissingFolders_CreatesDataAndLogDirectoryWithoutLeftovers()
    {
        var paths = new AppPaths(Path.Combine(_root, "new", "data"));

        paths.CreateDirectories();

        Assert.True(Directory.Exists(paths.LogDirectory));
        Assert.Empty(Directory.GetFiles(paths.DataDirectory));
    }

    [Fact]
    public void CreateDirectories_ExistingFolders_NoException()
    {
        var paths = new AppPaths(Path.Combine(_root, "data"));
        paths.CreateDirectories();

        paths.CreateDirectories();

        Assert.True(Directory.Exists(paths.LogDirectory));
    }

    [Fact]
    public void CreateDirectories_FileInTheWay_Throws()
    {
        var blocker = Path.Combine(_root, "blocker");
        File.WriteAllText(blocker, string.Empty);
        var paths = new AppPaths(Path.Combine(blocker, "data"));

        Assert.ThrowsAny<IOException>(paths.CreateDirectories);
    }
}
