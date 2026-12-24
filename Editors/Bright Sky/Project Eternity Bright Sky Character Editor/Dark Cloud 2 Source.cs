using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// A list of an edited Dark Cloud 2 monster or character: its motions are listed with their names.
    /// </summary>
    public class DarkCloud2Source : ElementSource
    {
        private const string MotionListName = nameof(Monster.ListMotion);
        private const string MotionNameListName = nameof(Monster.ListMotionName);

        private DarkCloud2Source(string GroupName, IList ListElement)
            : base(GroupName, ListElement, false)
        {
        }

        /// <summary>
        /// The list one of the object's properties holds.
        /// </summary>
        public static DarkCloud2Source CreateSource(object EditedObject, string PropertyName)
        {
            PropertyDescriptorCollection ListProperty = TypeDescriptor.GetProperties(EditedObject);
            IList ListElement = (IList)ListProperty[PropertyName].GetValue(EditedObject);
            if (PropertyName == MotionListName)
            {
                ListElement = new DarkCloud2MotionList((List<MonsterMotion>)ListElement, (List<string>)ListProperty[MotionNameListName].GetValue(EditedObject));
            }

            return new DarkCloud2Source(ListProperty[PropertyName].DisplayName, ListElement);
        }

        public override object CreateElement()
        {
            if (ListElement is DarkCloud2MotionList)
            {
                return new DarkCloud2Motion();
            }

            return base.CreateElement();
        }

        public override ElementSource CreateChildSource(object ShownObject, string PropertyName)
        {
            return CreateSource(ShownObject, PropertyName);
        }
    }
}
