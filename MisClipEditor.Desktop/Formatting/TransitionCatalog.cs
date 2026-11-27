using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Formatting
{
    public sealed record TransitionOption(TransitionType Type, string Title, string Description)
    {
        public override string ToString() => Title;
    }

    public static class TransitionCatalog
    {
        public static IReadOnlyList<TransitionOption> All { get; } =
        [
            new(TransitionType.CrossDissolve, "Cross dissolve", "The first clip fades into the second."),
            new(TransitionType.DipToBlack, "Dip to black", "The picture fades through black."),
            new(TransitionType.WipeLeft, "Wipe left", "The second clip wipes in from right to left."),
            new(TransitionType.WipeRight, "Wipe right", "The second clip wipes in from left to right."),
            new(TransitionType.WipeUp, "Wipe up", "The second clip wipes in from bottom to top."),
            new(TransitionType.WipeDown, "Wipe down", "The second clip wipes in from top to bottom."),
            new(TransitionType.SlideLeft, "Slide left", "The second clip pushes the first one out to the left."),
            new(TransitionType.SlideRight, "Slide right", "The second clip pushes the first one out to the right."),
            new(TransitionType.SlideUp, "Slide up", "The second clip pushes the first one out upwards."),
            new(TransitionType.SlideDown, "Slide down", "The second clip pushes the first one out downwards."),
            new(TransitionType.CircleOpen, "Circle open", "The second clip opens as a growing circle."),
            new(TransitionType.CircleClose, "Circle close", "The first clip closes into a shrinking circle.")
        ];
    }
}
