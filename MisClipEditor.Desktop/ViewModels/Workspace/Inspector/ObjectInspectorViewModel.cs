using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Objects;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices.JavaScript;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Inspector
{
    public sealed record AlignOption(TextAlign Align, string Title)
    {
        public override string ToString() => Title;
    }

    public sealed partial class ObjectInspectorViewModel : ViewModelBase
    {
        private readonly TimelineViewModel _timeline;
        private readonly ClipService _clips;
        private readonly IDialogService _dialogs;
        private bool _syncing;  

        public ObjectInspectorViewModel(TimelineViewModel timeline, ClipService clips, IDialogService dialogs)
        {
            _timeline = timeline;
            _clips = clips;
            _dialogs = dialogs;

            foreach (var name in FontManager.Current.SystemFonts.Select(f => f.Name).Distinct().Order())
                Fonts.Add(name);

            Aligns =
            [
                new AlignOption(TextAlign.Left, "Left"),
            new AlignOption(TextAlign.Center, "Center"),
            new AlignOption(TextAlign.Right, "Right")
            ];

            WidthParameter = new EffectParameterViewModel(
                "Canvas width", ObjectLimits.MinSize, ObjectLimits.MaxSize, 1, 1000, 1000, false, Pixels,
                v => Change(c => c with { Width = (int)Math.Round(v) }))
            { ShowReset = false, Detents = SliderDetents.CanvasWidth };

            HeightParameter = new EffectParameterViewModel(
                "Canvas height", ObjectLimits.MinSize, ObjectLimits.MaxSize, 1, 600, 600, false, Pixels,
                v => Change(c => c with { Height = (int)Math.Round(v) }))
            { ShowReset = false, Detents = SliderDetents.CanvasHeight };

            FontSizeParameter = new EffectParameterViewModel(
                "Font size", ObjectLimits.MinFontSize, 600, 1, 180, 180, false, Pixels,
                v => Change(c => c is TextContent t ? t with { FontSize = (int)Math.Round(v) } : c))
            { ShowReset = false, Detents = SliderDetents.FontSize };

            StrokeWidthParameter = new EffectParameterViewModel(
                "Stroke width", 0, 100, 1, 0, 0, false, Pixels,
                v => Change(c => c is ShapeContent s ? s with { StrokeWidth = (int)Math.Round(v) } : c))
            { Detents = SliderDetents.StrokeWidth };

            CornerRadiusParameter = new EffectParameterViewModel(
                "Corner radius", 0, 1000, 1, 0, 0, false, Pixels,
                v => Change(c => c is ShapeContent s ? s with { CornerRadius = (int)Math.Round(v) } : c))
            { Detents = SliderDetents.CornerRadius };

            TextColor = new ColorFieldViewModel("Text color", false, hex =>
                Change(c => c is TextContent t && hex is not null ? t with { Color = hex } : c));

            FillColor = new ColorFieldViewModel("Fill", false, hex =>
                Change(c => c is ShapeContent s && hex is not null ? s with { FillColor = hex } : c));

            StrokeColor = new ColorFieldViewModel("Stroke", true, hex =>
                Change(c => c is ShapeContent s
                    ? s with { StrokeColor = hex, StrokeWidth = hex is not null && s.StrokeWidth == 0 ? 8 : s.StrokeWidth }
                    : c));

            _timeline.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TimelineViewModel.SelectedClip)) Refresh();
            };
            _timeline.Synced += Refresh;
            Refresh();
        }

        public ObservableCollection<string> Fonts { get; } = [];
        public IReadOnlyList<AlignOption> Aligns { get; }

        public EffectParameterViewModel WidthParameter { get; }
        public EffectParameterViewModel HeightParameter { get; }
        public EffectParameterViewModel FontSizeParameter { get; }
        public EffectParameterViewModel StrokeWidthParameter { get; }
        public EffectParameterViewModel CornerRadiusParameter { get; }

        public ColorFieldViewModel TextColor { get; }
        public ColorFieldViewModel FillColor { get; }
        public ColorFieldViewModel StrokeColor { get; }

        [ObservableProperty]
        private bool _hasObject;

        [ObservableProperty]
        private bool _isText;

        [ObservableProperty]
        private bool _isShape;

        [ObservableProperty]
        private bool _isRectangle;

        /// <summary>false, якщо доріжка кліпа заблокована.</summary>
        [ObservableProperty]
        private bool _isEditable;

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _textValue = string.Empty;

        [ObservableProperty]
        private string? _selectedFont;

        [ObservableProperty]
        private bool _isBold;

        [ObservableProperty]
        private bool _isItalic;

        [ObservableProperty]
        private AlignOption? _selectedAlign;

        partial void OnTextValueChanged(string value) =>
            Change(c => c is TextContent t ? t with { Text = value ?? string.Empty } : c);

        partial void OnSelectedFontChanged(string? value)
        {
            if (value is null) return;
            Change(c => c is TextContent t ? t with { FontFamily = value } : c);
        }

        partial void OnIsBoldChanged(bool value) =>
            Change(c => c is TextContent t ? t with { Bold = value } : c);

        partial void OnIsItalicChanged(bool value) =>
            Change(c => c is TextContent t ? t with { Italic = value } : c);

        partial void OnSelectedAlignChanged(AlignOption? value)
        {
            if (value is null) return;
            Change(c => c is TextContent t ? t with { Align = value.Align } : c);
        }

        /// <summary>Єдине місце, де вміст об'єкта змінюється з інспектора.</summary>
        private void Change(Func<ObjectContent, ObjectContent> change)
        {
            if (_syncing || _timeline.SelectedClip is not { Content: { } content } clip) return;

            var updated = change(content);
            if (updated == content) return;

            try
            {
                _clips.SetContent(clip.TrackId, clip.Id, updated);   // Changed → усе оновиться з проєкту
            }
            catch (DomainException e)
            {
                _ = _dialogs.ShowErrorAsync("Could not change object", e.Message);
                Refresh();   // повертаємо елементи керування до реальних значень
            }
        }

        private void Refresh()
        {
            var clip = _timeline.SelectedClip;
            var content = clip?.Content;

            _syncing = true;
            try
            {
                HasObject = content is not null;
                IsText = content is TextContent;
                IsShape = content is ShapeContent;
                IsRectangle = content is ShapeContent { Shape: ShapeKind.Rectangle };
                IsEditable = clip is not null && _timeline.CanEdit(clip);

                Title = content switch
                {
                    TextContent => "Text",
                    ShapeContent { Shape: ShapeKind.Ellipse } => "Ellipse",
                    ShapeContent => "Rectangle",
                    _ => string.Empty
                };

                if (content is not null)
                {
                    WidthParameter.SetFromModel(content.Width);
                    HeightParameter.SetFromModel(content.Height);
                }

                switch (content)
                {
                    case TextContent t:
                        if (TextValue != t.Text) TextValue = t.Text;

                        // Якщо шрифту немає в системі, додаємо його до списку, щоб вибір не загубився
                        if (!Fonts.Contains(t.FontFamily)) Fonts.Add(t.FontFamily);
                        SelectedFont = t.FontFamily;

                        IsBold = t.Bold;
                        IsItalic = t.Italic;
                        SelectedAlign = Aligns.First(a => a.Align == t.Align);
                        FontSizeParameter.SetFromModel(t.FontSize);
                        TextColor.SetFromModel(t.Color);
                        break;

                    case ShapeContent s:
                        FillColor.SetFromModel(s.FillColor);
                        StrokeColor.SetFromModel(s.StrokeColor);
                        StrokeWidthParameter.SetFromModel(s.StrokeWidth);
                        CornerRadiusParameter.SetFromModel(s.CornerRadius);
                        break;
                }

                foreach (var parameter in new[]
                         {
                         WidthParameter, HeightParameter, FontSizeParameter,
                         StrokeWidthParameter, CornerRadiusParameter
                     })
                    parameter.IsEditable = IsEditable;

                foreach (var color in new[] { TextColor, FillColor, StrokeColor })
                    color.IsEditable = IsEditable;
            }
            finally
            {
                _syncing = false;
            }
        }

        private static string Pixels(double value) => $"{value:0} px";
    }
}
