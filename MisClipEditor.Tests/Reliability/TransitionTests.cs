using MisClipEditor.Infrastructure.Compositing;

namespace MisClipEditor.Tests.Reliability
{
    public class TransitionTests
    {
        private static (Scene Scene, Clip A, Clip B) TwoAdjacentClips()
        {
            var scene = new Scene();
            return (scene, scene.AddVideo(0, 5), scene.AddVideo(5, 5));
        }

        [Fact]
        public void AddTransition_StoresRequestedTypeOnLink()
        {
            var (scene, _, b) = TwoAdjacentClips();

            scene.Project.AddTransition(scene.VideoTrack.Id, b.Id, TransitionType.WipeLeft);

            scene.Project.GetTransitionLinks(scene.VideoTrack).Should().ContainSingle()
                .Which.Type.Should().Be(TransitionType.WipeLeft);
        }

        [Fact]
        public void AddTransition_ThrowsWithoutPreviousAdjacentClip()
        {
            var (scene, a, _) = TwoAdjacentClips();

            var act = () => scene.Project.AddTransition(scene.VideoTrack.Id, a.Id, TransitionType.CrossDissolve);

            act.Should().Throw<DomainException>();
        }

        [Fact]
        public void GetTransitionLinks_IsEmptyAfterClipsMoveApart()
        {
            var (scene, _, b) = TwoAdjacentClips();
            scene.Project.AddTransition(scene.VideoTrack.Id, b.Id, TransitionType.CrossDissolve);

            scene.VideoTrack.MoveClip(b.Id, S(7));

            scene.Project.GetTransitionLinks(scene.VideoTrack).Should().BeEmpty();
        }

        [Fact]
        public void UpdateTransition_ClampsDurationToShorterClipAndLimit()
        {
            var (scene, _, b) = TwoAdjacentClips();
            scene.Project.AddTransition(scene.VideoTrack.Id, b.Id, TransitionType.CrossDissolve);

            scene.Project.UpdateTransition(scene.VideoTrack.Id, b.Id, TransitionType.CrossDissolve, S(10));

            scene.Project.GetTransitionLinks(scene.VideoTrack)[0].Duration.Should().Be(S(4));
        }

        [Fact]
        public void AddTransition_UsesCrossfadeOnAudioTracks()
        {
            var scene = new Scene();
            var track = scene.AudioTrack.Id;
            scene.Project.AddClip(track, scene.Music.Id, S(0), S(0), S(5));
            var b = scene.Project.AddClip(track, scene.Music.Id, S(5), S(0), S(5));

            scene.Project.AddTransition(track, b.Id, TransitionType.WipeLeft);

            scene.Project.GetTransitionLinks(scene.AudioTrack)[0].Type.Should().Be(TransitionType.CrossDissolve);
        }

        [Fact]
        public void Build_CoversTimelineExactlyOnceAroundTransition()
        {
            var (scene, _, b) = TwoAdjacentClips();
            scene.Project.AddTransition(scene.VideoTrack.Id, b.Id, TransitionType.CrossDissolve);

            var pieces = PieceBuilder.Build(scene.Project, _ => ("clip.mp4", false));

            var covered = pieces.Where(p => p.Role != PieceRole.To)
                .Sum(p => (p.VisibleEnd - p.VisibleStart).TotalSeconds);
            covered.Should().BeApproximately(10, 1e-6);
            pieces.Count(p => p.Role == PieceRole.From).Should().Be(1);
            pieces.Count(p => p.Role == PieceRole.To).Should().Be(1);
        }

        [Fact]
        public void Compose_UsesXfadeOnlyWhenTransitionExists()
        {
            var (scene, _, b) = TwoAdjacentClips();
            var plain = PieceBuilder.Build(scene.Project, _ => ("clip.mp4", false));
            scene.Project.AddTransition(scene.VideoTrack.Id, b.Id, TransitionType.CrossDissolve);
            var blended = PieceBuilder.Build(scene.Project, _ => ("clip.mp4", false));

            var withoutTransition = LayerComposer.Compose(plain, TimeSpan.Zero, S(10), 1920, 1080, 30, TimeSpan.Zero);
            var withTransition = LayerComposer.Compose(blended, TimeSpan.Zero, S(10), 1920, 1080, 30, TimeSpan.Zero);

            withoutTransition.Chains.Should().NotContain(c => c.Contains("xfade"));
            withTransition.Chains.Should().Contain(c => c.Contains("xfade"));
        }
    }
}
