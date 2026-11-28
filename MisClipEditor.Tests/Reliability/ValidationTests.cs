using AutoFixture.Xunit2;
using MisClipEditor.Domain.Objects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Tests.Reliability
{
    public class ValidationTests
    {
        [Theory, AutoData]
        public void Rename_AcceptsAnyNonBlankName(string name)
        {
            var project = new VideoProject("Initial", ProjectSettings.Default);

            project.Rename(name);

            project.Name.Should().Be(name);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Rename_ThrowsOnBlankName(string name)
        {
            var project = new VideoProject("Initial", ProjectSettings.Default);

            var act = () => project.Rename(name);

            act.Should().Throw<DomainException>();
            project.Name.Should().Be("Initial");
        }

        [Theory, AutoData]
        public void ImportAsset_KeepsEveryDistinctFile(List<string> names)
        {
            var project = new VideoProject("P", ProjectSettings.Default);

            foreach (var name in names)
                project.ImportAsset(new MediaAsset($@"C:\media\{name}.mp4", MediaKind.Video, S(5), 1280, 720, 25, true));

            project.Assets.Should().HaveCount(names.Distinct().Count());
        }

        [Theory]
        [InlineData(5.0)]
        [InlineData(0.05)]
        public void SetTransform_ThrowsOutsideScaleRange(double scale)
        {
            var clip = new Scene().AddVideo(0, 5);

            var act = () => clip.SetTransform(new ClipTransform(Scale: scale));

            act.Should().Throw<DomainException>();
            clip.Transform.Should().Be(ClipTransform.Identity);
        }

        [Theory]
        [InlineData("#FFFFFF", true)]
        [InlineData("#00ff7a", true)]
        [InlineData("FFFFFF", false)]
        [InlineData("#FFF", false)]
        [InlineData("#GGGGGG", false)]
        [InlineData(null, false)]
        public void IsColor_AcceptsOnlySixDigitHex(string? value, bool expected)
        {
            ObjectLimits.IsColor(value).Should().Be(expected);
        }
    }
}
