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
    public sealed class SorcererStreetCreaturesNameRequirement : SorcererStreetRequirement
    {
        public enum Targets { Self, Opponent }


        private string _RequiredCreaturePath;
        private Targets _Target;
#if !WINDOWS_UAP
        public class CreatureSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                if (provider.GetService(typeof(IWindowsFormsEditorService)) != null)
                {
                    List<string> ListSelectedCreaturePath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetCardsCreatures, "Select a creature", false, "Self");
                    if (ListSelectedCreaturePath != null && ListSelectedCreaturePath.Count > 0)
                    {
                        if (ListSelectedCreaturePath[0] == "Self")
                        {
                            value = "Self";
                        }
                        else
                        {
                            value = Path.ChangeExtension(Path.GetRelativePath("Content/Sorcerer Street/Creature Cards", ListSelectedCreaturePath[0]), null).Replace('\\', '/');
                        }
                    }
                }
                return value;
            }
        }
#endif


        public SorcererStreetCreaturesNameRequirement()
            : this(null)
        {
        }

        public SorcererStreetCreaturesNameRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Creature Name", Params)
        {
            _RequiredCreaturePath = string.Empty;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_RequiredCreaturePath);
            BW.Write((byte)_Target);
        }

        protected override void Load(BinaryReader BR)
        {
            _RequiredCreaturePath = BR.ReadString();
            _Target = (Targets)BR.ReadByte();
        }

        public override bool CanActivatePassive()
        {
            BattleCreatureInfo TargetCombatant = Params.GlobalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                TargetCombatant = Params.GlobalContext.OpponentCreature;
            }

            if (TargetCombatant.Creature == null)
            {
                return false;
            }

            CreatureCard TargetCreature = TargetCombatant.Creature;
            if (_RequiredCreaturePath == "Self")
            {
                SpellActivationContext TargetSpellContext = Params.GlobalContext.SpellContext;
                if (TargetSpellContext != null)
                {
                    return TargetCreature == TargetSpellContext.CastingCard;
                }

                SorcererStreetMap Map = Params.Map;
                return Map != null && Map.PendingTerritoryAbility != null && TargetCreature == Map.PendingTerritoryAbility.AbilityCreature;
            }

            return string.Equals(TargetCreature.Path, _RequiredCreaturePath, StringComparison.OrdinalIgnoreCase);
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetCreaturesNameRequirement NewRequirement = new SorcererStreetCreaturesNameRequirement(Params);

            NewRequirement._RequiredCreaturePath = _RequiredCreaturePath;
            NewRequirement._Target = _Target;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetCreaturesNameRequirement CopyRequirement = (SorcererStreetCreaturesNameRequirement)Copy;

            _RequiredCreaturePath = CopyRequirement._RequiredCreaturePath;
            _Target = CopyRequirement._Target;
        }

        #region Properties

#if !WINDOWS_UAP
        [Editor(typeof(CreatureSelector), typeof(UITypeEditor))]
#endif
        [CategoryAttribute(""),
        DescriptionAttribute("The required creature card path. Self checks the creature that cast the spell."),
        DefaultValueAttribute("")]
        public string RequiredCreaturePath
        {
            get
            {
                return _RequiredCreaturePath;
            }
            set
            {
                _RequiredCreaturePath = value;
            }
        }

        [Category("Requirement"),
        Description("The creature whose card path is checked.")]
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
