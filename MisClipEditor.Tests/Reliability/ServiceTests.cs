using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Rendering;
using MisClipEditor.Application.Services;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Tests.Reliability
{
    public class MediaServiceTests
    {
        private readonly Mock<IMediaAnalyzer> _analyzer = new();
        private readonly ProjectSession _session = new();
        private readonly VideoProject _project = new("P", ProjectSettings.Default);
        private readonly MediaService _sut;

        public MediaServiceTests()
        {
            _session.Open(_project);
            _analyzer.Setup(a => a.AnalyzeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MediaInfo(MediaKind.Video, S(10), 1920, 1080, 30, true));
            _sut = new MediaService(_analyzer.Object, _session);
        }

        [Fact]
        public async Task ImportAsync_ReusesAssetForSameFile()
        {
            var first = await _sut.ImportAsync(@"C:\a.mp4");
            var second = await _sut.ImportAsync(@"C:\A.MP4");

            second.Should().BeSameAs(first);
            _project.Assets.Should().ContainSingle();
        }

        [Fact]
        public async Task ImportAsync_LeavesProjectUntouchedWhenAnalyzerFails()
        {
            _analyzer.Setup(a => a.AnalyzeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidDataException("not a media file"));

            var act = () => _sut.ImportAsync(@"C:\bad.txt");

            await act.Should().ThrowAsync<InvalidDataException>();
            _project.Assets.Should().BeEmpty();
            _session.IsDirty.Should().BeFalse();
        }
    }

    public class ProjectServiceTests
    {
        [Fact]
        public async Task RenderAsync_SkipsRendererForEmptyTimeline()
        {
            var renderer = new Mock<IVideoRenderer>();
            var sut = new ProjectService(Mock.Of<IProjectRepository>(), renderer.Object, new ProjectSession());
            sut.Create("P");

            var act = async () => await sut.RenderAsync(@"C:\out.mp4", new RenderSettings());

            await act.Should().ThrowAsync<InvalidOperationException>();
            renderer.Verify(r => r.RenderAsync(
                It.IsAny<RenderRequest>(), It.IsAny<IProgress<RenderProgress>?>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task SaveAsync_KeepsProjectDirtyWhenRepositoryFails()
        {
            var repository = new Mock<IProjectRepository>();
            repository.Setup(r => r.SaveAsync(It.IsAny<VideoProject>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new IOException("disk full"));
            var session = new ProjectSession();
            var sut = new ProjectService(repository.Object, Mock.Of<IVideoRenderer>(), session);
            sut.Create("P");
            sut.Rename("Q");

            var act = () => sut.SaveAsync(@"C:\p.vep");

            await act.Should().ThrowAsync<IOException>();
            session.IsDirty.Should().BeTrue();
            session.FilePath.Should().BeNull();
        }
    }

    public class ClipClipboardTests
    {
        private static ClipTemplate Template(Guid assetId, double offset, double sourceIn, double sourceOut) =>
            new(Guid.NewGuid(), TrackKind.Video, assetId, S(offset), S(sourceIn), S(sourceOut), 1, [], ClipTransform.Identity, [], null);

        [Fact]
        public void Paste_PlacesClipsAtPositionKeepingOffsets()
        {
            var ws = new Workspace();
            var a = ws.Clips.Add(ws.VideoTrackId, ws.VideoId, S(2), S(0), S(1));
            var b = ws.Clips.Add(ws.VideoTrackId, ws.VideoId, S(5), S(0), S(1));
            ws.Clips.Copy([new ClipRef(ws.VideoTrackId, a.Id), new ClipRef(ws.VideoTrackId, b.Id)]);

            var pasted = ws.Clips.Paste(S(20));

            pasted.Select(c => c.TimelineStart).Should().Equal(S(20), S(23));
        }

        [Fact]
        public void Paste_ThrowsInAnotherProject()
        {
            var ws = new Workspace();
            var a = ws.Clips.Add(ws.VideoTrackId, ws.VideoId, S(0), S(0), S(1));
            ws.Clips.Copy([new ClipRef(ws.VideoTrackId, a.Id)]);
            ws.Session.Open(new VideoProject("Other", ProjectSettings.Default));

            var act = () => ws.Clips.Paste(S(0));

            act.Should().Throw<DomainException>();
        }

        [Fact]
        public void Paste_CreatesNewTrackWhenOriginalIsBusy()
        {
            var ws = new Workspace();
            var a = ws.Clips.Add(ws.VideoTrackId, ws.VideoId, S(0), S(0), S(2));
            ws.Clips.Copy([new ClipRef(ws.VideoTrackId, a.Id)]);

            ws.Clips.Paste(S(0));

            ws.Session.Require().Timeline.Tracks.Count(t => t.Kind == TrackKind.Video).Should().Be(2);
        }

        [Fact]
        public void PasteClips_RollsBackEverythingWhenOneTemplateIsInvalid()
        {
            var scene = new Scene();
            var tracksBefore = scene.Project.Timeline.Tracks.Count;

            var act = () => scene.Project.PasteClips(
                [Template(scene.Video.Id, 0, 0, 2), Template(scene.Video.Id, 5, 2, 1)], S(0));

            act.Should().Throw<DomainException>();
            scene.VideoTrack.Clips.Should().BeEmpty();
            scene.Project.Timeline.Tracks.Should().HaveCount(tracksBefore);
        }
    }
}
