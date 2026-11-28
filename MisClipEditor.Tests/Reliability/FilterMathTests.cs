using System.Globalization;
using MisClipEditor.Infrastructure;

namespace MisClipEditor.Tests.Reliability
{
    public class FilterMathTests
    {
        [Theory]
        [InlineData(0.1)]
        [InlineData(0.25)]
        [InlineData(0.5)]
        [InlineData(0.75)]
        [InlineData(1.5)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void Filters_MultiplyToRequestedSpeed(double speed)
        {
            var factors = AudioTempo.Filters(speed)
                .Select(f => double.Parse(f["atempo=".Length..], CultureInfo.InvariantCulture))
                .ToList();

            factors.Aggregate(1.0, (a, b) => a * b).Should().BeApproximately(speed, 1e-6);
            factors.Should().OnlyContain(f => f >= 0.5 && f <= 2);
            factors.Count.Should().BeLessThanOrEqualTo(4);
        }

        [Fact]
        public void Filters_ReturnsNothingForNormalSpeed()
        {
            AudioTempo.Filters(1).Should().BeEmpty();
        }

        [Fact]
        public void Num_UsesDecimalPointInAnyCulture()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("uk-UA");

                FFmpegFormat.Num(0.5).Should().Be("0.5");
                FFmpegFormat.Sec(S(1.25)).Should().Be("1.25");
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void Build_ReturnsConstantForSingleKeyframe()
        {
            KeyframeExpression.Build([Key(0, x: 0.25)], k => k.X, "t").Should().Be("0.25");
        }

        [Fact]
        public void Build_ProducesBalancedParenthesesForEveryEasing()
        {
            var keys = Enumerable.Range(0, 30).Select(i => Key(i, x: i / 30.0, easing: (Easing)(i % 5))).ToList();

            var expression = KeyframeExpression.Build(keys, k => k.X, "t");

            expression.Count(c => c == '(').Should().Be(expression.Count(c => c == ')'));
        }

        [Fact]
        public void Build_StaysUnder5000CharsFor30Keyframes()
        {
            var keys = Enumerable.Range(0, 30).Select(i => Key(i, x: i / 30.0, easing: Easing.EaseInOut)).ToList();

            KeyframeExpression.Build(keys, k => k.X, "t").Length.Should().BeLessThan(5000);
        }
    }
}
