using MisClipEditor.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Media
{
    public enum MediaKind { Video, Audio, Image }
    public sealed class MediaAsset : Entity
    {
        public MediaAsset(
            string filePath, 
            MediaKind kind, 
            TimeSpan duration,
            int width, 
            int height, 
            double frameRate, 
            bool hasAudio,
            Guid? id = null) : base(id ?? Guid.NewGuid())
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new DomainException("Possible empty file path.");
            if (duration <= TimeSpan.Zero)
                throw new DomainException("Timespan of a video must be above zero.");

            FilePath = filePath;
            Kind = kind;
            Duration = duration;
            Width = width;
            Height = height;
            FrameRate = frameRate;
            HasAudio = hasAudio;
        }

        public string FilePath { get; }
        public string FileName => Path.GetFileName(FilePath);
        public MediaKind Kind { get; }
        public TimeSpan Duration { get; }
        public int Width { get; }
        public int Height { get; }
        public double FrameRate { get; }
        public bool HasAudio { get; }

        public static readonly TimeSpan DefaultStillDuration = TimeSpan.FromSeconds(5);
        public static readonly TimeSpan MaxStillDuration = TimeSpan.FromHours(24);
        public bool IsStill => Kind == MediaKind.Image;
        public TimeSpan SourceLimit => IsStill ? MaxStillDuration : Duration;
    }
}
