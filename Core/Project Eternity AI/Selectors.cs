using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.Collections.Generic;
using System.Windows.Forms.Design;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.Core.AI
{
    public class Selectors
    {
        public class FollowingScriptOrderSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                IWindowsFormsEditorService svc = (IWindowsFormsEditorService) provider.GetService(typeof(IWindowsFormsEditorService));
                if (svc != null)
                {
                    FollowingScripts[] ArrayActiveParams = (FollowingScripts[])value;
                    FollowingScriptOrderEditor NewEditor = new FollowingScriptOrderEditor(ArrayActiveParams);
                    NewEditor.ShowDialog();
                    value = NewEditor.ArrayFollowingScript;
                }
                return value;
            }
        }

        public class AISelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                IWindowsFormsEditorService svc = (IWindowsFormsEditorService) provider.GetService(typeof(IWindowsFormsEditorService));
                if (svc != null)
                {
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAIs);
                    if (ListItems != null && ListItems.Count > 0)
                    {
                        value = ListItems[0].Substring(0, ListItems[0].Length - 5).Substring(12);
                    }
                }
                return value;
            }
        }
    }
}
