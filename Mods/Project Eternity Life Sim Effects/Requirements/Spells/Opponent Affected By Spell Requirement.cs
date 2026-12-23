using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the lasting spell affects the opponent, as the creature whose secret its user holds.
    public sealed class OpponentAffectedBySpellRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentAffectedBySpellRequirement()
            : this(null)
        {
        }

        public OpponentAffectedBySpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Affected By Spell", Params)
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
            return Params.SpellCastContext.LastingSpell.ListAffected.Contains(Params.BattleContext.Opponent) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentAffectedBySpellRequirement NewRequirement = new OpponentAffectedBySpellRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentAffectedBySpellRequirement CopyRequirement = (OpponentAffectedBySpellRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("Valid when it doesn't affect it instead.")]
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
