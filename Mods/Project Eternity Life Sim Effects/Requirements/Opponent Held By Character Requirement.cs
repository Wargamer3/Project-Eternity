using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character holds the opponent grabbed or restrained.
    public sealed class OpponentHeldByCharacterRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentHeldByCharacterRequirement()
            : this(null)
        {
        }

        public OpponentHeldByCharacterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Held By Character", Params)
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
            return Opponent != null && Opponent.Combat.IsHeldBy(Params.BattleContext.Self) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHeldByCharacterRequirement NewRequirement = new OpponentHeldByCharacterRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentHeldByCharacterRequirement CopyRequirement = (OpponentHeldByCharacterRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("Valid when the character does not hold it instead.")]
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
