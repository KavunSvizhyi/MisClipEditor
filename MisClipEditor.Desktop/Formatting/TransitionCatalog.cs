using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Formatting
{
    public sealed record TransitionOption(TransitionType Type, string Title, string Description, string IconKey)
    {
        public override string ToString() => Title;
    }

    public static class TransitionCatalog
    {
        public static IReadOnlyList<TransitionOption> All { get; } =
        [
            new(TransitionType.CrossDissolve, "Cross dissolve", "The first clip fades into the second.", "Icon.TrCross"),
        new(TransitionType.DipToBlack, "Dip to black", "The picture fades through black.", "Icon.TrDip"),
        new(TransitionType.WipeLeft, "Wipe left", "The second clip wipes in from right to left.", "Icon.TrWipeLeft"),
        new(TransitionType.WipeRight, "Wipe right", "The second clip wipes in from left to right.", "Icon.TrWipeRight"),
        new(TransitionType.WipeUp, "Wipe up", "The second clip wipes in from bottom to top.", "Icon.TrWipeUp"),
        new(TransitionType.WipeDown, "Wipe down", "The second clip wipes in from top to bottom.", "Icon.TrWipeDown"),
        new(TransitionType.SlideLeft, "Slide left", "The second clip pushes the first one out to the left.", "Icon.TrSlideLeft"),
        new(TransitionType.SlideRight, "Slide right", "The second clip pushes the first one out to the right.", "Icon.TrSlideRight"),
        new(TransitionType.SlideUp, "Slide up", "The second clip pushes the first one out upwards.", "Icon.TrSlideUp"),
        new(TransitionType.SlideDown, "Slide down", "The second clip pushes the first one out downwards.", "Icon.TrSlideDown"),
        new(TransitionType.CircleOpen, "Circle open", "The second clip opens as a growing circle.", "Icon.TrCircleOpen"),
        new(TransitionType.CircleClose, "Circle close", "The first clip closes into a shrinking circle.", "Icon.TrCircleClose")
        ];
    }
}
