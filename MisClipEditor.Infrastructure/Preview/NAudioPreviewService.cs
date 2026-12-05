#pragma warning disable CA1416

using NAudio.Wave;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Infrastructure.Preview
{
    public sealed class NAudioPreviewService : IAudioPreviewService
    {
        private const int DeviceLatencyMs = 100;
        private const int ChunkBytes = 16 * 1024;

        private static readonly TimeSpan PreBuffer = TimeSpan.FromMilliseconds(300);

        private static readonly TimeSpan MaxBuffered = TimeSpan.FromSeconds(2);

        public Task PlayAsync(VideoProject project, TimeSpan from, Action? started = null, CancellationToken ct = default)
        {
            var plan = AudioPreviewPlanner.Plan(project, from);
            if (plan is null)
            {
                started?.Invoke();  
                return Task.CompletedTask;
            }
            return Task.Run(() => PlayCoreAsync(plan, started, ct), ct);
        }

        private static async Task PlayCoreAsync(AudioPreviewPlan plan, Action? started, CancellationToken ct)
        {
            var format = new WaveFormat(AudioPreviewPlanner.SampleRate, 16, AudioPreviewPlanner.Channels);
            var buffer = new BufferedWaveProvider(format, bufferDuration: TimeSpan.FromSeconds(4))
            {
                DiscardOnBufferOverflow = false
            };

            using var run = FFmpegRun.Start(plan.ToArguments());
            using var output = new WaveOut
            {
                NumberOfBuffers = 2,
                BufferMilliseconds = DeviceLatencyMs / 2
            };

            output.Init(buffer);

            var playing = false;

            void StartPlaying()
            {
                if (playing) return;
                playing = true;
                output.Play();
                _ = Task.Delay(DeviceLatencyMs, ct).ContinueWith(
                    _ => started?.Invoke(), ct, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
            }

            var chunk = new byte[ChunkBytes];
            var filled = 0;  

            while (true)
            {
                var read = await run.Output.ReadAsync(chunk.AsMemory(filled), ct);
                if (read == 0) break;

                filled += read;

                var usable = filled - filled % format.BlockAlign;
                if (usable == 0) continue;

                while (buffer.BufferedDuration > MaxBuffered)
                    await Task.Delay(20, ct);

                buffer.AddSamples(chunk, 0, usable);

                filled -= usable;
                if (filled > 0) Buffer.BlockCopy(chunk, usable, chunk, 0, filled);

                if (buffer.BufferedDuration >= PreBuffer)
                    StartPlaying();
            }

            await run.WaitForExitAsync(ct);
            if (run.ExitCode != 0)
                throw new InvalidOperationException(run.Describe());

            StartPlaying();

            while (buffer.BufferedBytes > 0)
                await Task.Delay(20, ct);

            await Task.Delay(DeviceLatencyMs * 2, ct);
        }
    }
}

#pragma warning restore CA1416
