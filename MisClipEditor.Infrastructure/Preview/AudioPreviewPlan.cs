using MisClipEditor.Infrastructure.Rendering;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Preview
{
    internal sealed record AudioPreviewPlan(IReadOnlyList<FFmpegInput> Inputs, string FilterComplex)
    {
        public List<string> ToArguments()
        {
            var args = new List<string> { "-hide_banner", "-loglevel", "error", "-nostdin" };

            foreach (var input in Inputs)
                args.AddRange(["-ss", Sec(input.Start), "-t", Sec(input.Duration), "-i", input.Path]);

            args.AddRange([
                "-filter_complex", FilterComplex,
                "-map", "[aout]",
                "-f", "s16le", "-acodec", "pcm_s16le",
                "-ar", AudioPreviewPlanner.SampleRate.ToString(),
                "-ac", AudioPreviewPlanner.Channels.ToString(),
                "pipe:1"
            ]);

            return args;
        }
    }
}
