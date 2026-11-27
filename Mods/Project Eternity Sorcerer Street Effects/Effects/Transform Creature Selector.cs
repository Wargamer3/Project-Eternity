#if !WINDOWS_UAP
using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.Collections.Generic;
using System.Windows.Forms.Design;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Editor menu for the transformation creature: a creature card or one of the special choices of TransformCreatureEffect.</summary>
    public class TransformCreatureSelector : UITypeEditor
    {
        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
        {
            return UITypeEditorEditStyle.Modal;
        }

        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            IWindowsFormsEditorService EditorService = (IWindowsFormsEditorService) provider.GetService(typeof(IWindowsFormsEditorService));
            if (EditorService != null)
            {
                List<string> ListSpecialChoice = new List<string>() { TransformCreatureEffect.Random, TransformCreatureEffect.RandomDifferent, TransformCreatureEffect.MatchingDefensive,
                    TransformCreatureEffect.RandomDragon, TransformCreatureEffect.Opponent, TransformCreatureEffect.HighestMHPCreature };

                List<string> ListSelectedItem = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetCardsCreatures, "Select a creature", false, ListSpecialChoice.ToArray());
                if (ListSelectedItem != null)
                {
                    if (ListSpecialChoice.Contains(ListSelectedItem[0]))
                    {
                        value = ListSelectedItem[0];
                    }
                    else
                    {
                        value = ListSelectedItem[0].Substring(0, ListSelectedItem[0].Length - 4).Substring(39);
                    }
                }
            }
            return value;
        }
    }
}
#endif
