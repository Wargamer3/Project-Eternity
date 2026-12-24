using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is the user of the lasting spell, as the attacker its target answers, or someone else when excluded.
    public sealed class OpponentIsSpellUserRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentIsSpellUserRequirement()
            : this(null)
        {
        }

        public OpponentIsSpellUserRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Is Spell User", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return (Params.BattleContext.Opponent == Params.SpellCastContext.LastingSpell.SpellUser) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentIsSpellUserRequirement NewRequirement = new OpponentIsSpellUserRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentIsSpellUserRequirement CopyRequirement = (OpponentIsSpellUserRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("Valid for every other creature instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
