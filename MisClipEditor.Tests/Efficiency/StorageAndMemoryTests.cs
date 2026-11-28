using MisClipEditor.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;
using Xunit.Abstractions;

namespace MisClipEditor.Tests.Efficiency
{
    public class StorageAndMemoryTests(ITestOutputHelper output)
    {
        private readonly JsonProjectSnapshotter _snapshotter = new();

        [Fact]
        public void Capture_UsesUnder1000BytesPerClip()
        {
            var size = _snapshotter.Capture(new Scene().Fill(1000).Project).Data.Length;

            output.WriteLine($"{size / 1000.0:0} bytes per clip");
            (size / 1000.0).Should().BeLessThan(1000);
        }

        [Fact]
        public void Capture_GrowsLinearlyWithClipCount()
        {
            var small = _snapshotter.Capture(new Scene().Fill(500).Project).Data.Length;
            var large = _snapshotter.Capture(new Scene().Fill(1000).Project).Data.Length;

            ((double)large / small).Should().BeInRange(1.8, 2.2);
        }

        [Fact]
        public void Evaluate_AllocatesUnder256BytesPerCall()
        {
            var keys = Enumerable.Range(0, 30).Select(i => Key(i, x: i / 30.0)).ToList();
            const int calls = 10_000;
            void Run() { for (var i = 0; i < calls; i++) KeyframeMath.Evaluate(ClipTransform.Identity, keys, S(i % 29 + 0.5)); }

            Run();   
            var bytes = PerfHarness.AllocatedBytes(Run);

            output.WriteLine($"{bytes / (double)calls:0} bytes per call");
            (bytes / (double)calls).Should().BeLessThan(256);
        }
    }
}
