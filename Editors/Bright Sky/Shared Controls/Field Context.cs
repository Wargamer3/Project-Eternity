using System;
using System.ComponentModel;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// Tells a property's converter which object is edited, as a property grid does.
    /// </summary>
    public class FieldContext : ITypeDescriptorContext
    {
        private readonly object EditedObject;
        private readonly PropertyDescriptor EditedProperty;

        public IContainer Container
        {
            get
            {
                return null;
            }
        }

        public object Instance
        {
            get
            {
                return EditedObject;
            }
        }

        public PropertyDescriptor PropertyDescriptor
        {
            get
            {
                return EditedProperty;
            }
        }

        public FieldContext(object EditedObject, PropertyDescriptor EditedProperty)
        {
            this.EditedObject = EditedObject;
            this.EditedProperty = EditedProperty;
        }

        public object GetService(Type ServiceType)
        {
            return null;
        }

        public void OnComponentChanged()
        {
        }

        public bool OnComponentChanging()
        {
            return true;
        }
    }
}
