using System.Collections;
using System.ComponentModel;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A column of an element list: its title, its width and what it shows of each element.
    /// </summary>
    public class ElementColumn
    {
        public enum ColumnKinds
        {
            /// <summary>
            /// The element's place in its list, counted from 0 as the game counts it.
            /// </summary>
            Index,

            /// <summary>
            /// The element's own text.
            /// </summary>
            Text,

            /// <summary>
            /// One of the element's properties, such as Name, or Item.Path for a property of a property.
            /// </summary>
            Property,

            /// <summary>
            /// How many elements a list of the element holds.
            /// </summary>
            Count,

            /// <summary>
            /// Every element of a list of the element.
            /// </summary>
            Elements
        }

        private const string EmptyText = "(empty)";
        private const string NoElementText = "(none)";

        public readonly string Title;
        public readonly ColumnKinds Kind;
        public readonly string PropertyName;
        public readonly int Width;

        public ElementColumn(string Title, ColumnKinds Kind, string PropertyName, int Width)
        {
            this.Title = Title;
            this.Kind = Kind;
            this.PropertyName = PropertyName;
            this.Width = Width;
        }

        public string GetText(object ShownObject, int ElementIndex)
        {
            switch (Kind)
            {
                case ColumnKinds.Index:
                    return ElementIndex.ToString();

                case ColumnKinds.Text:
                    return GetFilledText(ShownObject.ToString());

                case ColumnKinds.Count:
                    return ((IList)GetPropertyValue(ShownObject)).Count.ToString();

                case ColumnKinds.Elements:
                    return GetElementsText((IList)GetPropertyValue(ShownObject));

                default:
                    object PropertyValue = GetPropertyValue(ShownObject);
                    if (PropertyValue == null)
                    {
                        return string.Empty;
                    }

                    return PropertyValue.ToString();
            }
        }

        private object GetPropertyValue(object ShownObject)
        {
            object PropertyValue = ShownObject;
            foreach (string ActiveName in PropertyName.Split('.'))
            {
                if (PropertyValue == null)
                {
                    return null;
                }

                PropertyValue = TypeDescriptor.GetProperties(PropertyValue)[ActiveName].GetValue(PropertyValue);
            }

            return PropertyValue;
        }

        private static string GetElementsText(IList ListElement)
        {
            if (ListElement.Count == 0)
            {
                return NoElementText;
            }

            string ElementsText = string.Empty;
            foreach (object ActiveElement in ListElement)
            {
                if (ElementsText.Length > 0)
                {
                    ElementsText += ", ";
                }

                ElementsText += ActiveElement;
            }

            return ElementsText;
        }

        private static string GetFilledText(string ElementText)
        {
            if (ElementText.Trim().Length == 0)
            {
                return EmptyText;
            }

            return ElementText;
        }
    }
}
