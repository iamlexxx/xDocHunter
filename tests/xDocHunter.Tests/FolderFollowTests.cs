using xDocHunter.Models;
using xDocHunter.Services;
using xDocHunter.ViewModels;
using Xunit;

namespace xDocHunter.Tests;

public class FolderFollowTests : IDisposable
{
    private readonly TestSandbox _sandbox = new();
    private readonly Database _db;

    public FolderFollowTests()
    {
        _db = new Database(_sandbox.DbPath());
        _db.InsertBatchAsync(new[]
        {
            new FileEntry
            {
                FullPath = @"C:\Repo\src\app\Program.cs",
                Name = "Program.cs",
                Directory = @"C:\Repo\src\app",
                Extension = ".cs",
                SizeBytes = 128,
                ModifiedUtc = DateTime.UtcNow,
                IsDirectory = false
            },
            new FileEntry
            {
                FullPath = @"C:\Repo\docs\guide.md",
                Name = "guide.md",
                Directory = @"C:\Repo\docs",
                Extension = ".md",
                SizeBytes = 64,
                ModifiedUtc = DateTime.UtcNow,
                IsDirectory = false
            },
            new FileEntry
            {
                FullPath = @"C:\Repo\empty",
                Name = "empty",
                Directory = @"C:\Repo",
                Extension = string.Empty,
                SizeBytes = 0,
                ModifiedUtc = DateTime.UtcNow,
                IsDirectory = true
            }
        }).GetAwaiter().GetResult();
    }

    [Fact]
    public void LocateFolderForEntry_ExpandsAncestorsAndHighlightsTargetWithoutFiltering()
    {
        using var vm = new MainViewModel(_db);

        var entry = new FileEntry
        {
            FullPath = @"C:\Repo\src\app\Program.cs",
            Name = "Program.cs",
            Directory = @"C:\Repo\src\app",
            Extension = ".cs"
        };

        var chain = vm.LocateFolderForEntry(entry);

        Assert.NotEmpty(chain);
        Assert.Equal(@"C:\Repo\src\app", chain[^1].Path);
        Assert.True(chain[^1].IsHighlighted);
        Assert.False(chain[^1].IsSelected);
        Assert.Null(vm.FilterFolderPath);

        // Every strict ancestor along the path should now be expanded.
        for (int i = 0; i < chain.Count - 1; i++)
            Assert.True(chain[i].IsExpanded);
    }

    [Fact]
    public void LocateFolderForEntry_SwitchesHighlightAcrossFilesAndClearsOnNull()
    {
        using var vm = new MainViewModel(_db);

        var first = vm.LocateFolderForEntry(new FileEntry
        {
            FullPath = @"C:\Repo\src\app\Program.cs",
            Name = "Program.cs",
            Directory = @"C:\Repo\src\app",
            Extension = ".cs"
        });
        var second = vm.LocateFolderForEntry(new FileEntry
        {
            FullPath = @"C:\Repo\docs\guide.md",
            Name = "guide.md",
            Directory = @"C:\Repo\docs",
            Extension = ".md"
        });

        Assert.False(first[^1].IsHighlighted);
        Assert.True(second[^1].IsHighlighted);
        Assert.Equal(@"C:\Repo\docs", second[^1].Path);

        Assert.Empty(vm.LocateFolderForEntry(null));
        Assert.False(second[^1].IsHighlighted);
    }

    [Fact]
    public void LocateFolderForEntry_EmptyDirectory_FallsBackToNearestIndexedParent()
    {
        using var vm = new MainViewModel(_db);

        var chain = vm.LocateFolderForEntry(new FileEntry
        {
            FullPath = @"C:\Repo\empty",
            Name = "empty",
            Directory = @"C:\Repo",
            Extension = string.Empty,
            IsDirectory = true
        });

        Assert.NotEmpty(chain);
        Assert.Equal(@"C:\Repo", chain[^1].Path);
        Assert.True(chain[^1].IsHighlighted);
    }

    public void Dispose()
    {
        _db.Dispose();
        _sandbox.Dispose();
    }
}
