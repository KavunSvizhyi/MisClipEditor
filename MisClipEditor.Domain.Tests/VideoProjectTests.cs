using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Domain.Tests.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Tests
{
    public class VideoProjectTests
    {
        [Fact]
        public void NewProject_HasDefaultSet()
        {
            var project = new VideoProject("Demo", ProjectSettings.Default);

            Assert.Equal("Demo", project.Name);
            Assert.Equal(2, project.Timeline.Tracks.Count);
            Assert.Single(project.Timeline.Tracks, t => t.Kind == TrackKind.Video);
            Assert.Single(project.Timeline.Tracks, t => t.Kind == TrackKind.Audio);
            Assert.Empty(project.Assets);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_EmptyName(string name) =>
            Assert.Throws<DomainException>(() => new VideoProject(name, ProjectSettings.Default));

        [Fact]
        public void Rename_ChangesNameAndRejectsEmpty()
        {
            var project = new VideoProject("Old", ProjectSettings.Default);

            project.Rename("New");
            Assert.Equal("New", project.Name);

            Assert.Throws<DomainException>(() => project.Rename(" "));
            Assert.Equal("New", project.Name);
        }

        [Fact]
        public void ImportAsset_ReturnsAsset()
        {
            var project = new VideoProject("T", ProjectSettings.Default);
            var first = project.ImportAsset(TestData.VideoAsset(path: @"C:\Video\Clip.mp4"));

            var second = project.ImportAsset(TestData.VideoAsset(path: @"c:\video\clip.MP4"));

            Assert.Same(first, second);
            Assert.Single(project.Assets);
        }

        [Fact]
        public void ImportAsset_AddsAssets()
        {
            var project = new VideoProject("T", ProjectSettings.Default);

            project.ImportAsset(TestData.VideoAsset(path: @"C:\a.mp4"));
            project.ImportAsset(TestData.VideoAsset(path: @"C:\b.mp4"));

            Assert.Equal(2, project.Assets.Count);
        }

        [Fact]
        public void GetAsset_UnknownId()
        {
            var project = new VideoProject("T", ProjectSettings.Default);

            Assert.Throws<DomainException>(() => project.GetAsset(Guid.NewGuid()));
        }

        [Fact]
        public void AddClip_WholeAssetUse()
        {
            var s = new Scene();

            var clip = s.Project.AddClip(s.VideoTrack.Id, s.Asset.Id, TestData.S(3));

            Assert.Equal(TestData.S(0), clip.SourceIn);
            Assert.Equal(TestData.S(10), clip.SourceOut);
            Assert.Equal(TestData.S(3), clip.TimelineStart);
            Assert.Equal(TestData.S(13), clip.TimelineEnd);
        }

        [Fact]
        public void AddClip_LargeSourse()
        {
            var s = new Scene();

            Assert.Throws<DomainException>(() =>
                s.Project.AddClip(s.VideoTrack.Id, s.Asset.Id, TestData.S(0), TestData.S(0), TestData.S(11)));
        }

        [Fact]
        public void AddClip_UnknownId()
        {
            var s = new Scene();

            Assert.Throws<DomainException>(() =>
                s.Project.AddClip(s.VideoTrack.Id, Guid.NewGuid(), TestData.S(0)));
            Assert.Throws<DomainException>(() =>
                s.Project.AddClip(Guid.NewGuid(), s.Asset.Id, TestData.S(0)));
        }

        [Fact]
        public void Audio_PlaceVideo()
        {
            var s = new Scene();
            var music = s.Project.ImportAsset(TestData.AudioAsset());

            Assert.Throws<DomainException>(() =>
                s.Project.AddClip(s.VideoTrack.Id, music.Id, TestData.S(0)));
        }

        [Fact]
        public void Asset_WithoutAudio()
        {
            var s = new Scene();
            var silent = s.Project.ImportAsset(TestData.VideoAsset(hasAudio: false, path: @"C:\silent.mp4"));

            Assert.Throws<DomainException>(() =>
                s.Project.AddClip(s.AudioTrack.Id, silent.Id, TestData.S(0)));
        }

        [Fact]
        public void TrimClip_BeyondAssetDuration()
        {
            var s = new Scene();
            var clip = s.AddClip(0, 5);

            Assert.Throws<DomainException>(() =>
                s.Project.TrimClip(s.VideoTrack.Id, clip.Id, TestData.S(0), TestData.S(11)));

            Assert.Equal(TestData.S(5), clip.Duration);
        }

        [Fact]
        public void TrimClip_WithinAssetDuration()
        {
            var s = new Scene();
            var clip = s.AddClip(0, 5);

            s.Project.TrimClip(s.VideoTrack.Id, clip.Id, TestData.S(2), TestData.S(9));

            Assert.Equal(TestData.S(7), clip.Duration);
        }

        [Fact]
        public void RemoveAsset_UsedOnTimeline()
        {
            var s = new Scene();
            s.AddClip(0, 5);

            Assert.Throws<DomainException>(() => s.Project.RemoveAsset(s.Asset.Id));
            Assert.Single(s.Project.Assets);
        }

        [Fact]
        public void RemoveAsset_IsRemoved()
        {
            var s = new Scene();

            s.Project.RemoveAsset(s.Asset.Id);

            Assert.Empty(s.Project.Assets);
        }
    }
}
