using System;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// Shows a property grid only some of an object's properties: those of a few categories, or all but the lists that a tab shows.
    /// </summary>
    public class PropertyView : CustomTypeDescriptor
    {
        private readonly object EditedObject;
        private readonly List<string> ListCategory;
        private readonly List<string> ListHiddenProperty;

        /// <summary>
        /// Without a category, the view takes every category.
        /// </summary>
        public PropertyView(object EditedObject, List<string> ListCategory, List<string> ListHiddenProperty)
            : base(TypeDescriptor.GetProvider(EditedObject).GetTypeDescriptor(EditedObject))
        {
            this.EditedObject = EditedObject;
            // The caller goes on filling its lists.
            this.ListCategory = new List<string>(ListCategory);
            this.ListHiddenProperty = new List<string>(ListHiddenProperty);
        }

        public override PropertyDescriptorCollection GetProperties()
        {
            return GetShownProperties(base.GetProperties());
        }

        public override PropertyDescriptorCollection GetProperties(Attribute[] ArrayAttribute)
        {
            return GetShownProperties(base.GetProperties(ArrayAttribute));
        }

        public override object GetPropertyOwner(PropertyDescriptor OwnedProperty)
        {
            return EditedObject;
        }

        private PropertyDescriptorCollection GetShownProperties(PropertyDescriptorCollection ListProperty)
        {
            PropertyDescriptorCollection ListShownProperty = new PropertyDescriptorCollection(null);
            foreach (PropertyDescriptor ActiveProperty in ListProperty)
            {
                if (ActiveProperty.IsBrowsable && (ListCategory.Count == 0 || ListCategory.Contains(ActiveProperty.Category)) && !ListHiddenProperty.Contains(ActiveProperty.Name))
                {
                    ListShownProperty.Add(ActiveProperty);
                }
            }

            return ListShownProperty;
        }
    }
}
