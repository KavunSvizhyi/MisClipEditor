using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Domain.Tests.Data;

namespace MisClipEditor.Domain.Tests
{
    public class ClipTests
    {
        [Fact]
        public void DurationAndTimelineEnd_ValidValues()
        {
            var clip = new Clip(Guid.NewGuid(), timelineStart: TestData.S(5), sourceIn: TestData.S(2), sourceOut: TestData.S(8));

            Assert.Equal(TestData.S(6), clip.Duration);
            Assert.Equal(TestData.S(11), clip.TimelineEnd);
        }

        [Fact]
        public void Constructor_RejectsNegativeTimelineStart() =>
            Assert.Throws<DomainException>(() => new Clip(Guid.NewGuid(), TestData.S(-1), TestData.S(0), TestData.S(5)));

        [Theory]
        [InlineData(-1, 5)]  // від'ємний початок фрагмента
        [InlineData(5, 5)]   // порожній фрагмент
        [InlineData(6, 5)]   // кінець раніше за початок
        public void Constructor_RejectsInvalidSourceRange(double sourceIn, double sourceOut) =>
            Assert.Throws<DomainException>(() =>
                new Clip(Guid.NewGuid(), TestData.S(0), TestData.S(sourceIn), TestData.S(sourceOut)));

        [Fact]
        public void DefaultVolume_IsOne()
        {
            var clip = new Clip(Guid.NewGuid(), TestData.S(0), TestData.S(0), TestData.S(1));

            Assert.Equal(1.0, clip.Volume);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(4)]
        public void SetVolume_AcceptsValuesInRange(double volume)
        {
            var clip = new Clip(Guid.NewGuid(), TestData.S(0), TestData.S(0), TestData.S(1));

            clip.SetVolume(volume);

            Assert.Equal(volume, clip.Volume);
        }

        [Theory]
        [InlineData(-0.1)]
        [InlineData(4.1)]
        public void SetVolume_RejectsValuesOutOfRange(double volume)
        {
            var clip = new Clip(Guid.NewGuid(), TestData.S(0), TestData.S(0), TestData.S(1));

            Assert.Throws<DomainException>(() => clip.SetVolume(volume));
        }

        [Fact]
        public void Effects_AddedAndRemovedByValue()
        {
            var clip = new Clip(Guid.NewGuid(), TestData.S(0), TestData.S(0), TestData.S(5));

            clip.AddEffect(new FadeInEffect(TestData.S(1)));
            Assert.Single(clip.Effects);

            clip.RemoveEffect(new FadeInEffect(TestData.S(1)));
            Assert.Empty(clip.Effects);
        }
    }
}
