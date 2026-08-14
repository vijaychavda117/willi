using System;
using WilliAIEditorPro.Core.Models;

namespace WilliAIEditorPro.App.Controls
{
    public enum TrimHandle { Left, Right }

    public class ClipTrimmedEventArgs : EventArgs
    {
        public Clip Clip { get; }
        public TrimHandle Handle { get; }

        public ClipTrimmedEventArgs(Clip clip, TrimHandle handle)
        {
            Clip = clip;
            Handle = handle;
        }
    }
}
