using System;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// Which property of which element of a page the user changed.
    /// </summary>
    public class ElementChangedEventArgs : EventArgs
    {
        public readonly object ChangedElement;
        public readonly string PropertyName;

        public ElementChangedEventArgs(object ChangedElement, string PropertyName)
        {
            this.ChangedElement = ChangedElement;
            this.PropertyName = PropertyName;
        }
    }
}
