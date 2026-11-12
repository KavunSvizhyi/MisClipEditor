using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Tests.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Tests
{
    public class MediaAssetTests
    {
        [Fact]
        public void Constructor_SetsAllProperties()
        {
            var asset = new MediaAsset(@"C:\videos\clip.mp4", MediaKind.Video, TestData.S(12), 1280, 720, 25, true);

            Assert.Equal("clip.mp4", asset.FileName);
            Assert.Equal(MediaKind.Video, asset.Kind);
            Assert.Equal(TestData.S(12), asset.Duration);
            Assert.Equal(1280, asset.Width);
            Assert.Equal(720, asset.Height);
            Assert.Equal(25, asset.FrameRate);
            Assert.True(asset.HasAudio);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_RejectsEmptyPath(string path) =>
            Assert.Throws<DomainException>(() =>
                new MediaAsset(path, MediaKind.Video, TestData.S(1), 1920, 1080, 30, true));

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Constructor_RejectsNonPositiveDuration(double seconds) =>
            Assert.Throws<DomainException>(() =>
                new MediaAsset(@"C:\v.mp4", MediaKind.Video, TestData.S(seconds), 1920, 1080, 30, true));

        [Fact]
        public void Asset_GetsUniqueId()
        {
            var a = TestData.VideoAsset();
            var b = TestData.VideoAsset();

            Assert.NotEqual(a.Id, b.Id);
        }
    }
}
