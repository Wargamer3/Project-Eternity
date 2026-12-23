using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is the creature the spell was cast at, the first of its targets, at any later moment of the spell too, or someone else when excluded.
    public sealed class OpponentIsCastTargetRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentIsCastTargetRequirement()
            : this(null)
        {
        }

        public OpponentIsCastTargetRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Is Cast Target", Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Opponent == null || LastingSpell == null)
            {
                return false;
            }

            return (Opponent == LastingSpell.CastTarget) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentIsCastTargetRequirement NewRequirement = new OpponentIsCastTargetRequirement(Params);

            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentIsCastTargetRequirement CopyRequirement = (OpponentIsCastTargetRequirement)Copy;

            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when the opponent must be someone else.")]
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
