using Avalonia.Media;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Desktop.Services;

namespace MisClipEditor.Desktop.ViewModels.Help
{
    public sealed record HelpStep(string Label, string Text);

    public sealed class GuideTopicViewModel : ViewModelBase, IDisposable
    {
        public GuideTopicViewModel(HelpTopic topic, IMediaAnalyzer analyzer, IVideoFrameStreamer streamer)
        {
            Title = topic.Title;
            Summary = topic.Summary;
            Steps = topic.Steps.Select((text, i) => new HelpStep($"{i + 1}.", text)).ToList();

            var path = HelpVideos.PathFor(topic.Video);
            Video = path is null ? null : new HelpVideoViewModel(path, analyzer, streamer);
        }

        public string Title { get; }
        public string Summary { get; }
        public IReadOnlyList<HelpStep> Steps { get; }

        public HelpVideoViewModel? Video { get; }
        public bool HasVideo => Video is not null;

        public void Activate() => Video?.Activate();

        public void Deactivate() => Video?.Deactivate();

        public void Dispose() => Video?.Dispose();
    }
}
