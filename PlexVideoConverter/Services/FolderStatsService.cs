using System.Text.Json;
using FFMpegCore;
using NLog;
using PlexVideoConverter.Models;

namespace PlexVideoConverter.Services;

public class FolderStatsService
{
    
    private static Logger logger = LogManager.GetCurrentClassLogger();
        
    private static readonly Lazy<FolderStatsService> _instance = new (() => new FolderStatsService());
    public static FolderStatsService Instance => _instance.Value;

    public string WorkingDirectory { get; set; } = "";

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".avi"
    };

    /// <summary>
    /// Gets statistics for supported videos in the working directory and its configured subfolder depth.
    /// </summary>
    /// <returns></returns>
    /// <exception cref="NullReferenceException"></exception>
    public FolderStats GetWorkingDirectoryStats()
    {
        var workingDirectory = WorkingDirectory;
        if (string.IsNullOrWhiteSpace(workingDirectory))
            throw new NullReferenceException("WorkingDirectory cannot be null or empty.");
        
        var depth = SettingsService.Instance.FfmpegSettings?.videoSearchDepth
            ?? FfmpegSettings.DefaultVideoSearchDepth;
        var files = FindVideoFiles(new DirectoryInfo(workingDirectory), depth);
        
        var statsList = new List<FileStats>();

        foreach (var videoFile in files)
        {
            var probe = FFProbe.Analyse(videoFile.FullName);
            var fileSizeGB = (double)(videoFile.Length >> 20)/1024;
            var isH264 = probe.PrimaryVideoStream?.CodecName.ToUpper() == "H264";
            var videoStats = new FileStats
            {
                FileName = videoFile.Name,
                FullPath = videoFile.FullName,
                IsH264File = isH264,
                SizeGB = fileSizeGB,
                PossibleGBSavings = fileSizeGB * (isH264 ? .3:.03) //Assume 30% savings for h264 and 3% otherwise
            };
            statsList.Add(videoStats);
            
            logger.Info(JsonSerializer.Serialize(videoStats));
        }

        var totalSize = statsList.Sum(s => s.SizeGB);
        var totalSavings = statsList.Where(s => s.IsH264File).Sum(s => s.PossibleGBSavings);
        
        var stats = new FolderStats
        {
            FullPath = workingDirectory,
            SizeGB = Math.Round(totalSize, 3).ToString(),
            H264FileNames = statsList.Where(s => s.IsH264File).ToList(),
            PossibleSavings = Math.Round(totalSavings, 3).ToString(),
        };
        
        return stats;
    }

    internal static List<FileInfo> FindVideoFiles(DirectoryInfo root, int depth)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(depth, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(depth, FfmpegSettings.MaxVideoSearchDepth);

        var files = new List<FileInfo>();
        ScanDirectory(root, depth);
        return files;

        void ScanDirectory(DirectoryInfo directory, int remainingDepth)
        {
            files.AddRange(directory.EnumerateFiles().Where(file => VideoExtensions.Contains(file.Extension)));
            if (remainingDepth == 0)
                return;

            foreach (var child in directory.EnumerateDirectories("*", new EnumerationOptions
                     {
                         AttributesToSkip = FileAttributes.ReparsePoint,
                         IgnoreInaccessible = false
                     }))
            {
                try
                {
                    ScanDirectory(child, remainingDepth - 1);
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
                {
                    logger.Warn(ex, $"Skipping inaccessible video search folder: {child.FullName}");
                }
            }
        }
    }
}