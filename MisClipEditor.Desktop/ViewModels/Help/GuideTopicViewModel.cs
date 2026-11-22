using Avalonia.Media;
using MisClipEditor.Desktop.Services;

namespace MisClipEditor.Desktop.ViewModels.Help
{
    public sealed record HelpStep(string Label, string Text);

    public sealed class GuideTopicViewModel : ViewModelBase
    {
        private readonly Lazy<IImage?> _image;

        public GuideTopicViewModel(HelpTopic topic)
        {
            Title = topic.Title;
            Summary = topic.Summary;
            Steps = topic.Steps.Select((text, i) => new HelpStep($"{i + 1}.", text)).ToList();
            _image = new Lazy<IImage?>(() => HelpImages.TryLoad(topic.Image));
        }

        public string Title { get; }
        public string Summary { get; }
        public IReadOnlyList<HelpStep> Steps { get; }

        public IImage? Image => _image.Value;

        public bool HasImage => Image is not null;
    }
}
