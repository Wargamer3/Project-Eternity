using System;
using System.Collections;
using System.ComponentModel;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A list of the edited file that an element list shows, as one of its groups when it shows several.
    /// </summary>
    public class ElementSource
    {
        public readonly string GroupName;
        public readonly IList ListElement;

        /// <summary>
        /// Whether the list keeps its elements: they can be edited, not added, removed or moved.
        /// </summary>
        public readonly bool IsFixed;

        public ElementSource(string GroupName, IList ListElement, bool IsFixed)
        {
            this.GroupName = GroupName;
            this.ListElement = ListElement;
            this.IsFixed = IsFixed;
        }

        public virtual object CreateElement()
        {
            Type ElementType = ListElement.GetType().GetGenericArguments()[0];
            if (ElementType == typeof(string))
            {
                return string.Empty;
            }

            return Activator.CreateInstance(ElementType);
        }

        /// <summary>
        /// What the property grid edits for an element: the element, or a stand-in for a plain value, which could not be changed in place.
        /// </summary>
        public virtual object GetShownObject(int ElementIndex)
        {
            if (ListElement[ElementIndex] is string)
            {
                return new ListText(ListElement, ElementIndex);
            }

            return ListElement[ElementIndex];
        }

        /// <summary>
        /// Whether the element names a file, or anything else, that the game would not find.
        /// </summary>
        public virtual bool IsMissing(object ShownObject)
        {
            return false;
        }

        /// <summary>
        /// The source of a list that an element of this one holds, named as the property holding it.
        /// </summary>
        public virtual ElementSource CreateChildSource(object ShownObject, string PropertyName)
        {
            PropertyDescriptor ListProperty = TypeDescriptor.GetProperties(ShownObject)[PropertyName];
            return CreateChildSource(ListProperty.DisplayName, (IList)ListProperty.GetValue(ShownObject));
        }

        protected virtual ElementSource CreateChildSource(string ChildGroupName, IList ListChild)
        {
            return new ElementSource(ChildGroupName, ListChild, false);
        }
    }
}
