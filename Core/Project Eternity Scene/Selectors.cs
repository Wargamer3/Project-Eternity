using System;
using System.IO;
using System.ComponentModel;
using System.Drawing.Design;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.Core.Scene
{
    public class Selectors
    {
        public class AnimationSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations);
                if (ListItems != null)
                {
                    value = Path.GetRelativePath("Content", ListItems[0]).Replace('\\', '/');
                }

                return value;
            }
        }

        public class SFXSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSFX);
                if (ListItems != null)
                {
                    value = Path.GetRelativePath("Content", ListItems[0]).Replace('\\', '/');
                }

                return value;
            }
        }
    }
}
