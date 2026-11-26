using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public enum TransitionType
    {
        CrossDissolve, DipToBlack,
        WipeLeft, WipeRight, WipeUp, WipeDown,
        SlideLeft, SlideRight, SlideUp, SlideDown,
        CircleOpen, CircleClose
    }

    public sealed record ClipTransition(TransitionType Type, TimeSpan Duration);

    public static class TransitionLimits
    {
        public static readonly TimeSpan MinDuration = TimeSpan.FromMilliseconds(100);
        public static readonly TimeSpan MaxDuration = TimeSpan.FromSeconds(4);
    }

    public sealed record TransitionLink(Clip From, Clip To, TransitionType Type, TimeSpan Duration)
    {
        public TimeSpan Center => To.TimelineStart;
        public TimeSpan Start => Center - Duration / 2;
        public TimeSpan End => Start + Duration;
    }

    public sealed record TransitionJoint(Guid TrackId, Guid FromClipId, Guid ToClipId, TimeSpan Center, TimeSpan Max);
}
