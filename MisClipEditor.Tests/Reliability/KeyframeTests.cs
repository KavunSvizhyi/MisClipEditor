using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Tests.Reliability
{
    public class KeyframeTests
    {
        private static readonly IReadOnlyList<Keyframe> Pair = [Key(0, x: 0), Key(2, x: 1)];

        [Fact]
        public void Evaluate_ReturnsEdgeValuesOutsideRange()
        {
            KeyframeMath.Evaluate(ClipTransform.Identity, Pair, S(-1)).X.Should().Be(0);
            KeyframeMath.Evaluate(ClipTransform.Identity, Pair, S(5)).X.Should().Be(1);
        }

        [Fact]
        public void Evaluate_InterpolatesLinearlyBetweenKeys()
        {
            KeyframeMath.Evaluate(ClipTransform.Identity, Pair, S(1)).X.Should().BeApproximately(0.5, 1e-9);
        }

        [Fact]
        public void Evaluate_ReturnsEmptyAnimationAsFixedPart()
        {
            var fixedPart = new ClipTransform(X: 0.3);

            KeyframeMath.Evaluate(fixedPart, [], S(1)).Should().Be(fixedPart);
        }

        [Fact]
        public void Evaluate_EaseInStartsSlowerThanLinear()
        {
            var keys = new[] { Key(0, x: 0, easing: Easing.EaseIn), Key(2, x: 1) };

            KeyframeMath.Evaluate(ClipTransform.Identity, keys, S(0.5)).X.Should().BeLessThan(0.25);
        }

        [Fact]
        public void Evaluate_HoldKeepsValueUntilNextKeyframe()
        {
            var keys = new[] { Key(0, x: 0.2, easing: Easing.Hold), Key(2, x: 1) };

            KeyframeMath.Evaluate(ClipTransform.Identity, keys, S(1.99)).X.Should().Be(0.2);
            KeyframeMath.Evaluate(ClipTransform.Identity, keys, S(2)).X.Should().Be(1);
        }

        [Theory]
        [InlineData(Easing.Linear)]
        [InlineData(Easing.EaseIn)]
        [InlineData(Easing.EaseOut)]
        [InlineData(Easing.EaseInOut)]
        [InlineData(Easing.Hold)]
        public void Evaluate_IsMonotonicForEveryEasing(Easing easing)
        {
            var keys = new[] { Key(0, x: 0, easing: easing), Key(2, x: 1) };

            var values = Enumerable.Range(0, 101)
                .Select(i => KeyframeMath.Evaluate(ClipTransform.Identity, keys, S(i * 0.02)).X)
                .ToList();

            values.Should().BeInAscendingOrder();
            values[0].Should().Be(0);
            values[^1].Should().BeApproximately(1, 1e-9);
        }

        [Fact]
        public void Evaluate_HitsKeyValueAtEveryKeyTime()
        {
            var keys = Enumerable.Range(0, 10).Select(i => Key(i, x: i / 10.0, scale: 1 + i / 10.0)).ToList();

            foreach (var key in keys)
            {
                var pose = KeyframeMath.Evaluate(ClipTransform.Identity, keys, key.Time);
                pose.X.Should().BeApproximately(key.X, 1e-9);
                pose.Scale.Should().BeApproximately(key.Scale, 1e-9);
            }
        }

        [Fact]
        public void SetTransform_ThrowsOnDuplicateKeyframeTimes()
        {
            var clip = new Scene().AddVideo(0, 5);

            var act = () => clip.SetTransform(ClipTransform.Identity, [Key(1), Key(1, x: 0.5)]);

            act.Should().Throw<DomainException>();
        }

        [Fact]
        public void SetTransform_ThrowsOnMoreThanThirtyKeyframes()
        {
            var clip = new Scene().AddVideo(0, 50);
            var keys = Enumerable.Range(0, 31).Select(i => Key(i)).ToList();

            var act = () => clip.SetTransform(ClipTransform.Identity, keys);

            act.Should().Throw<DomainException>();
        }
    }
}
