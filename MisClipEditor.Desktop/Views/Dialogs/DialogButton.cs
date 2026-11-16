using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Views.Dialogs
{
    public sealed record DialogButton(string Text, bool IsPrimary = false);
}
