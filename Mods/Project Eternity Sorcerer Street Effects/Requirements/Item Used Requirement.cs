using System;
using System.IO;
using System.ComponentModel;
#if !WINDOWS_UAP
using System.Drawing.Design;
#endif
using System.Collections.Generic;
#if !WINDOWS_UAP
using System.Windows.Forms.Design;
#endif
using ProjectEternity.Core.Item;
#if !WINDOWS_UAP
using ProjectEternity.Core.Editor;
#endif

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetUsedRequirement : SorcererStreetRequirement
    {
        public enum Targets { Self, Opponent }


        private string _CardName;
        private Targets _Target;
#if !WINDOWS_UAP
        public class CardSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                if (provider.GetService(typeof(IWindowsFormsEditorService)) == null)
                {
                    return value;
                }

                List<string> ListSelectedCardPath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetCards);
                if (ListSelectedCardPath == null || ListSelectedCardPath.Count == 0)
                {
                    return value;
                }

                string CardPath = Path.GetRelativePath("Content/Sorcerer Street", ListSelectedCardPath[0]);
                return Path.ChangeExtension(CardPath, null).Replace('\\', '/');
            }
        }
#endif


        public SorcererStreetUsedRequirement()
            : this(null)
        {
        }

        public SorcererStreetUsedRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Item Used", Params)
        {
            _CardName = string.Empty;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_CardName);
            BW.Write((byte)_Target);
        }

        protected override void Load(BinaryReader BR)
        {
            _CardName = BR.ReadString();
            _Target = (Targets)BR.ReadByte();
        }

        public override bool CanActivatePassive()
        {
            BattleCreatureInfo TargetCreature = Params.GlobalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                TargetCreature = Params.GlobalContext.OpponentCreature;
            }

            if (TargetCreature.Item == null)
            {
                return false;
            }

            Card Item = TargetCreature.Item;
            string Folder = "Spell Cards/";
            if (Item is CreatureCard)
            {
                Folder = "Creature Cards/";
            }
            else if (Item is ItemCard)
            {
                Folder = "Item Cards/";
            }
            return string.Equals(_CardName, Folder + Item.Path, StringComparison.OrdinalIgnoreCase);
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetUsedRequirement NewRequirement = new SorcererStreetUsedRequirement(Params);

            NewRequirement._CardName = _CardName;
            NewRequirement._Target = _Target;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetUsedRequirement CopyRequirement = (SorcererStreetUsedRequirement)Copy;

            _CardName = CopyRequirement._CardName;
            _Target = CopyRequirement._Target;
        }

        #region Properties

#if !WINDOWS_UAP
        [Editor(typeof(CardSelector), typeof(UITypeEditor))]
#endif
        [CategoryAttribute(""),
        DescriptionAttribute("The equipped item or support creature card path, including its card folder."),
        DefaultValueAttribute(0)]
        public string CardName
        {
            get
            {
                return _CardName;
            }
            set
            {
                _CardName = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        #endregion
    }
}
