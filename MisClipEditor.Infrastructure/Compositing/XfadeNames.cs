using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Infrastructure.Compositing
{
    internal static class XfadeNames
    {
        public static string For(TransitionType type) => type switch
        {
            TransitionType.DipToBlack => "fadeblack",
            TransitionType.WipeLeft => "wipeleft",
            TransitionType.WipeRight => "wiperight",
            TransitionType.WipeUp => "wipeup",
            TransitionType.WipeDown => "wipedown",
            TransitionType.SlideLeft => "slideleft",
            TransitionType.SlideRight => "slideright",
            TransitionType.SlideUp => "slideup",
            TransitionType.SlideDown => "slidedown",
            TransitionType.CircleOpen => "circleopen",
            TransitionType.CircleClose => "circleclose",
            _ => "fade"
        };
    }
}
