using PlexVideoConverter.Models;
using PlexVideoConverter.Models.FileBrowser;
using PlexVideoConverter.Services;
using PlexVideoConverter.Services.FileBrowser;

namespace PvcTest;

public class FileBrowserTests
{
    [SetUp]
    public void Setup()
    {
    }

    [Test]
    public void TestGetRootDrives()
    {
        var drives = FileBrowserService.GetRootDrives();
        Assert.NotNull(drives);
    }

    [Test]
    public void TestGetChildren()
    {
        var childRequest = new FileChildrenRequest();
        childRequest.Path = FileBrowserService.GetDriveListAsStrings().First();
        childRequest.IncludeDirectories = true;
        childRequest.IncludeFiles = true;
        var childNodes = FileBrowserService.GetDirectoryChildrenNodes(childRequest);
        Assert.NotNull(childNodes);
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void VideoSearchIncludesRootAndStopsAtConfiguredDepth(int depth)
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var expectedPaths = new List<string>();
            var current = root;
            var extensionByLevel = new[] { ".mp4", ".MKV", ".avi", ".mkv", ".mp4" };
            for (var level = 0; level < extensionByLevel.Length; level++)
            {
                var path = Path.Combine(current.FullName, $"video{extensionByLevel[level]}");
                File.WriteAllBytes(path, []);
                File.WriteAllText(Path.Combine(current.FullName, "notes.txt"), "not a video");
                if (level <= depth)
                    expectedPaths.Add(path);
                current = current.CreateSubdirectory("subfolder");
            }

            var videos = FolderStatsService.FindVideoFiles(root, depth);

            Assert.That(videos.Select(file => file.FullName), Is.EquivalentTo(expectedPaths));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}