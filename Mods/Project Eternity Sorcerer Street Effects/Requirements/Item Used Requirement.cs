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


        private string[] _ArrayCardPath;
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

                string[] ArraySelectedCardPath = new string[ListSelectedCardPath.Count];
                for (int C = 0; C < ArraySelectedCardPath.Length; C++)
                {
                    string CardPath = Path.GetRelativePath("Content/Sorcerer Street", ListSelectedCardPath[C]);
                    ArraySelectedCardPath[C] = Path.ChangeExtension(CardPath, null).Replace('\\', '/');
                }

                return ArraySelectedCardPath;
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
            _ArrayCardPath = Array.Empty<string>();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ArrayCardPath.Length);
            foreach (string CardPath in _ArrayCardPath)
            {
                BW.Write(CardPath);
            }

            BW.Write((byte)_Target);
        }

        protected override void Load(BinaryReader BR)
        {
            _ArrayCardPath = new string[BR.ReadInt32()];
            for (int C = 0; C < _ArrayCardPath.Length; C++)
            {
                _ArrayCardPath[C] = BR.ReadString();
            }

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

            string ItemPath = Folder + Item.Path;
            foreach (string CardPath in _ArrayCardPath)
            {
                if (string.Equals(CardPath, ItemPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetUsedRequirement NewRequirement = new SorcererStreetUsedRequirement(Params);

            NewRequirement._ArrayCardPath = (string[])_ArrayCardPath.Clone();
            NewRequirement._Target = _Target;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetUsedRequirement CopyRequirement = (SorcererStreetUsedRequirement)Copy;

            _ArrayCardPath = (string[])CopyRequirement._ArrayCardPath.Clone();
            _Target = CopyRequirement._Target;
        }

        #region Properties

#if !WINDOWS_UAP
        [Editor(typeof(CardSelector), typeof(UITypeEditor))]
#endif
        [Category("Requirement")]
        [Description("The equipped item or support creature must be one of these cards. Each path includes the card folder.")]
        public string[] ArrayCardPath
        {
            get
            {
                return _ArrayCardPath;
            }
            set
            {
                _ArrayCardPath = value;
            }
        }

        [Category("Requirement")]
        [Description("Which creature must be using the card.")]
        [DefaultValue(Targets.Self)]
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
