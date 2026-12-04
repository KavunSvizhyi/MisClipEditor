using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace MisClipEditor.Tests.Reliability
{
    public sealed class ProjectFileTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ve_tests_" + Guid.NewGuid().ToString("N"));
        private readonly JsonProjectRepository _repository = new();
        private readonly JsonProjectSnapshotter _snapshotter = new();

        private string PathFor(string name = "p.mce") => Path.Combine(_dir, name);

        public void Dispose()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
        }

        private static VideoProject RichProject()
        {
            var scene = new Scene().Fill(20);
            var clip = scene.VideoTrack.Clips[3];

            scene.VideoTrack.SetClipVolume(clip.Id, 0.5);
            scene.VideoTrack.ApplyEffect(clip.Id, new FadeInEffect(S(1)));
            scene.VideoTrack.ApplyEffect(clip.Id, new ColorAdjustEffect(0.1, 1.2, 0.9));
            clip.SetTransform(
                new ClipTransform(X: 0.1, FlipHorizontal: true, CropLeft: 0.1),
                [Key(0), Key(2, x: 0.5, easing: Easing.EaseOut)]);
            scene.VideoTrack.SetClipSpeed(clip.Id, 2);

            var text = scene.Project.Timeline.AddTrack(TrackKind.Text);
            scene.Project.AddObject(text.Id, new TextContent(800, 200, "Hello"), S(0), S(5));
            return scene.Project;
        }

        [Fact]
        public async Task SaveAsync_RoundTripsWholeProject()
        {
            var project = RichProject();

            await _repository.SaveAsync(project, PathFor());
            var loaded = await _repository.LoadAsync(PathFor());

            _snapshotter.Capture(loaded).Data.Should().Be(_snapshotter.Capture(project).Data);
        }

        [Fact]
        public async Task SaveAsync_LeavesNoTemporaryFile()
        {
            await _repository.SaveAsync(RichProject(), PathFor());

            File.Exists(PathFor() + ".tmp").Should().BeFalse();
        }

        [Fact]
        public async Task LoadAsync_ThrowsFileNotFoundForMissingFile()
        {
            Directory.CreateDirectory(_dir);  

            var act = () => _repository.LoadAsync(PathFor("missing.mce"));

            await act.Should().ThrowAsync<FileNotFoundException>();
        }

        [Fact]
        public async Task LoadAsync_ThrowsDirectoryNotFoundForMissingFolder()
        {
            var act = () => _repository.LoadAsync(PathFor("missing.mce"));   

            await act.Should().ThrowAsync<DirectoryNotFoundException>();
        }

        [Fact]
        public async Task LoadAsync_ThrowsInvalidDataOnCorruptJson()
        {
            Directory.CreateDirectory(_dir);
            await File.WriteAllTextAsync(PathFor(), "{ this is not json");

            var act = () => _repository.LoadAsync(PathFor());

            await act.Should().ThrowAsync<InvalidDataException>();
        }

        [Fact]
        public async Task LoadAsync_ThrowsInvalidDataOnUnknownVersion()
        {
            await _repository.SaveAsync(RichProject(), PathFor());
            var json = await File.ReadAllTextAsync(PathFor());
            await File.WriteAllTextAsync(PathFor(), json.Replace("\"version\": 1", "\"version\": 99"));

            var act = () => _repository.LoadAsync(PathFor());

            await act.Should().ThrowAsync<InvalidDataException>();
        }

        [Fact]
        public async Task LoadAsync_ThrowsInvalidDataOnDanglingAssetReference()
        {
            var project = RichProject();
            var videoId = project.Assets.First(a => a.Kind == MediaKind.Video).Id;

            await _repository.SaveAsync(project, PathFor());
            var json = await File.ReadAllTextAsync(PathFor());

            var broken = json.Replace($"\"assetId\": \"{videoId}\"", $"\"assetId\": \"{Guid.NewGuid()}\"");
            broken.Should().NotBe(json, "the test must actually break the reference");
            await File.WriteAllTextAsync(PathFor(), broken);

            var act = () => _repository.LoadAsync(PathFor());

            await act.Should().ThrowAsync<InvalidDataException>();
        }
    }
}
