using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Tests.Reliability
{
    public class RandomEditTests
    {
        public static IEnumerable<object[]> Seeds => Enumerable.Range(1, 20).Select(i => new object[] { i });

        [Theory]
        [MemberData(nameof(Seeds))]
        public void RandomEdits_KeepTrackInvariants(int seed)
        {
            var random = new Random(seed);
            var scene = new Scene();
            var log = new List<string>();

            for (var step = 0; step < 300; step++)
            {
                log.Add(RandomEdit(scene, random));
                AssertConsistent(scene, seed, log);
            }
        }

        private static string RandomEdit(Scene scene, Random random)
        {
            var track = scene.VideoTrack;
            var clip = track.Clips.Count == 0 ? null : track.Clips[random.Next(track.Clips.Count)];

            try
            {
                switch (clip is null ? 0 : random.Next(7))
                {
                    case 0:
                        {
                            var start = random.Next(0, 120);
                            scene.AddVideo(start, random.Next(1, 5));
                            return $"add@{start}";
                        }
                    case 1:
                        track.MoveClip(clip!.Id, S(random.Next(0, 120)));
                        return "move";
                    case 2:
                        {
                            var ms = (int)clip!.Duration.TotalMilliseconds;
                            if (ms < 2) return "split skipped";

                            track.SplitClip(clip.Id, clip.TimelineStart + TimeSpan.FromMilliseconds(random.Next(1, ms)));
                            return "split";
                        }
                    case 3:
                        track.DuplicateClip(clip!.Id);
                        return "duplicate";
                    case 4:
                        track.RemoveClip(clip!.Id);
                        return "remove";
                    case 5:
                        {
                            var speed = random.Next(10, 401) / 100.0;
                            scene.Project.SetClipSpeed(track.Id, clip!.Id, speed);
                            return $"speed {speed}";
                        }
                    default:
                        scene.Project.TrimClip(
                            track.Id, clip!.Id, clip.SourceIn, clip.SourceIn + TimeSpan.FromMilliseconds(random.Next(100, 4000)));
                        return "trim";
                }
            }
            catch (DomainException e)
            {
                return $"rejected: {e.Message}";
            }
        }

        private static void AssertConsistent(Scene scene, int seed, List<string> log)
        {
            var clips = scene.VideoTrack.Clips;
            var context = $"seed {seed}, last steps: {string.Join(" | ", log.TakeLast(5))}";

            for (var i = 0; i < clips.Count; i++)
            {
                Assert.True(clips[i].Duration > TimeSpan.Zero, $"non-positive duration at {i}. {context}");
                Assert.True(clips[i].TimelineStart >= TimeSpan.Zero, $"negative start at {i}. {context}");

                if (i == 0) continue;

                var overlap = clips[i - 1].TimelineEnd - clips[i].TimelineStart;
                Assert.True(overlap <= S(0.0011), $"clips {i - 1} and {i} overlap by {overlap}. {context}");
            }
        }
    }
}
