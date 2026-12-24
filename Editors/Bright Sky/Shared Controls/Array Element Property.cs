using System;
using System.ComponentModel;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// One element of an array as a property of it, named by its place: a field can then lead to ArrayElement.3 as it does to Attributes.Fire.
    /// </summary>
    public class ArrayElementProperty : PropertyDescriptor
    {
        private readonly int ElementIndex;
        private readonly Type ElementType;

        public override Type ComponentType
        {
            get
            {
                return typeof(Array);
            }
        }

        public override bool IsReadOnly
        {
            get
            {
                return false;
            }
        }

        public override Type PropertyType
        {
            get
            {
                return ElementType;
            }
        }

        public ArrayElementProperty(string ElementPlace, Type ElementType)
            : base(ElementPlace, null)
        {
            this.ElementType = ElementType;
            ElementIndex = int.Parse(ElementPlace);
        }

        public override object GetValue(object EditedArray)
        {
            return ((Array)EditedArray).GetValue(ElementIndex);
        }

        public override void SetValue(object EditedArray, object NewValue)
        {
            ((Array)EditedArray).SetValue(NewValue, ElementIndex);
        }

        public override bool CanResetValue(object EditedArray)
        {
            return false;
        }

        public override void ResetValue(object EditedArray)
        {
        }

        public override bool ShouldSerializeValue(object EditedArray)
        {
            return true;
        }
    }
}
