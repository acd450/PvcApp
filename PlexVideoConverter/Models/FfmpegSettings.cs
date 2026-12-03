using System.ComponentModel.DataAnnotations;

﻿namespace PlexVideoConverter.Models;

public class FfmpegSettings
{
    public const int DefaultVideoSearchDepth = 1;
    public const int MaxVideoSearchDepth = 3;

    public int videoQuality { get; set; }
    public int reportPercentProgressFrontend { get; set; } = 1;
    public int reportPercentProgressLogging { get; set; } = 20;
    [Range(1, MaxVideoSearchDepth)]
    public int videoSearchDepth { get; set; } = DefaultVideoSearchDepth;
    public string ffmpegSettingsLocation { get; set; } = string.Empty;
}