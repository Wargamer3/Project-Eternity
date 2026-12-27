using System;
using System.IO;
using System.ComponentModel;
using System.Drawing.Design;
using System.Collections.Generic;
using System.Windows.Forms.Design;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.Core.Scripts
{
    public class Selectors
    {
        public class SFXSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSFX);
                    if (ListItems != null)
                    {
                        value = ListItems[0].Substring(12);
                    }
                }
                return value;
            }
        }

        public class BGMSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathMapBGM);
                    if (ListItems != null)
                    {
                        value = ListItems[0];
                    }
                }
                return value;
            }
        }

        public class UnitSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathUnits);
                    if (ListItems != null)
                    {
                        value = ListItems[0].Substring(0, ListItems[0].Length - 4).Substring(14);
                    }
                }
                return value;
            }
        }

        public class CharacterSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathCharacters);

                    if (ListItems != null)
                    {
                        string[] ArraySelectedCharacter = new string[ListItems.Count];

                        for (int C = 0; C < ListItems.Count; C++)
                        {
                            ArraySelectedCharacter[C] = ListItems[C].Substring(0, ListItems[C].Length - 4).Substring(19);
                        }
                        value = ArraySelectedCharacter;
                    }
                }
                return value;
            }
        }

        public class PartsSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathUnitParts);
                    if (ListItems != null)
                    {
                        value = ListItems[0].Substring(0, ListItems[0].Length - 4).Substring(14);
                    }
                }
                return value;
            }
        }

        public class BitmapAnimationSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimationsBitmapAnimations);
                    if (ListItems != null)
                    {
                        value = Path.GetFileNameWithoutExtension(ListItems[0]);
                    }
                }
                return value;
            }
        }

        public class AnimationSpritesSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimationsSprites);
                    if (ListItems != null)
                    {
                        value = ListItems[0].Substring(0, ListItems[0].Length - 4).Substring(27);
                    }
                }
                return value;
            }
        }

        public class VisualNovelSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathVisualNovel);
                    if (ListItems != null)
                    {
                        value = ListItems[0].Substring(0, ListItems[0].Length - 5).Substring(22);
                    }
                }
                return value;
            }
        }

        public class BackgroundSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathVisualNovelBackgrounds);
                    if (ListItems != null)
                    {
                        value = Path.GetFileNameWithoutExtension(ListItems[0]);
                    }
                }
                return value;
            }
        }

        public class CutsceneSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathCutscenes);
                    if (ListItems != null)
                    {
                        value = ListItems[0].Substring(0, ListItems[0].Length - 4).Substring(ListItems[0].LastIndexOf("Cutscenes") + 10);
                    }
                }
                return value;
            }
        }

        public class MapSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathMaps);
                    if (ListItems != null)
                    {
                        value = ListItems[0].Substring(0, ListItems[0].Length - 4).Substring(ListItems[0].LastIndexOf("Maps") + 5);
                    }
                }
                return value;
            }
        }

        public class MapWithTypeSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathMaps);
                    if (ListItems != null)
                    {
                        value = EditorHelper.GetMapPathWithType(ListItems[0]);
                    }
                }
                return value;
            }
        }

        public class MapBackgroundSelector : UITypeEditor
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
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimationsBackgroundsAll, "Select which foregrounds to use.", true);
                    if (ListItems != null)
                    {
                        List<string> ListForegroundsPath = new List<string>();
                        for (int I = 0; I < ListItems.Count; I++)
                        {
                            string BackgroundName = ListItems[I].Substring(0, ListItems[0].Length - 5).Substring(19);

                            ListForegroundsPath.Add(BackgroundName);
                        }

                        value = ListForegroundsPath;
                    }
                }
                return value;
            }
        }

        public class BlueprintSelector : UITypeEditor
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
                    Blueprint ActiveParams = (Blueprint)value;
                    BlueprintEditor NewEditor = new BlueprintEditor(ActiveParams);
                    NewEditor.ShowDialog();
                    value = NewEditor.ActiveBlueprint;
                }
                return value;
            }
        }

        public class TextScriptSelector : UITypeEditor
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
                    string ActiveParams = (string)value;
                    TextScriptEditor NewEditor = new TextScriptEditor(ActiveParams);
                    NewEditor.ShowDialog();
                    value = NewEditor.txtTextScript.Text;
                }
                return value;
            }
        }
    }
}
