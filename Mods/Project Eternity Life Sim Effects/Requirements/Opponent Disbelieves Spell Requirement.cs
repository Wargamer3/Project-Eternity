using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent sees through the illusion of the spell that acts now, which its Spell Can Be Disbelieved effect allows.
    public sealed class OpponentDisbelievesSpellRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentDisbelievesSpellRequirement()
            : this(null)
        {
        }

        public OpponentDisbelievesSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Disbelieves Spell", Params)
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
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            bool IsDisbelieved = LastingSpell != null && IllusionExamination.IsDisbelieved(LastingSpell, Params.BattleContext.Opponent);
            return IsDisbelieved != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentDisbelievesSpellRequirement NewRequirement = new OpponentDisbelievesSpellRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentDisbelievesSpellRequirement CopyRequirement = (OpponentDisbelievesSpellRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True for a creature that doesn't see through it.")]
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
