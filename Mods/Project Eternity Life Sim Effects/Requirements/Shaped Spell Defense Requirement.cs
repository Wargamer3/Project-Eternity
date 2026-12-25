using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid when the spell is made against one of the defenses.
    public sealed class ShapedSpellDefenseRequirement : LifeSimRequirement
    {
        private string _Defenses = "Reflex";

        public ShapedSpellDefenseRequirement()
            : this(null)
        {
        }

        public ShapedSpellDefenseRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Defense", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Defenses = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Defenses);
        }

        public override bool CanActivatePassive()
        {
            return Array.IndexOf(_Defenses.Split('|', StringSplitOptions.TrimEntries), Params.SpellCastContext.Defense.ToString()) >= 0;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellDefenseRequirement NewRequirement = new ShapedSpellDefenseRequirement(Params);
            NewRequirement._Defenses = _Defenses;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellDefenseRequirement CopyRequirement = (ShapedSpellDefenseRequirement)Copy;
            _Defenses = CopyRequirement._Defenses;
        }

        #region Properties

        [Category("Spell")]
        [Description("AC, Fortitude, Reflex, Will or None, separated by |.")]
        [DefaultValue("Reflex")]
        public string Defenses
        {
            get
            {
                return _Defenses;
            }

            set
            {
                _Defenses = value;
            }
        }

        #endregion
    }
}
