using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is at 0 Hit Points without being dead, and its dying value isn't over the maximum.
    public sealed class OpponentFallenRequirement : LifeSimRequirement
    {
        private int _MaximumDying = 3;

        public OpponentFallenRequirement()
            : this(null)
        {
        }

        public OpponentFallenRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Fallen", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumDying = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MaximumDying);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return Opponent != null && Opponent.CurrentHP <= 0 && !Opponent.Combat.Dead && Opponent.Combat.DyingValue <= _MaximumDying;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentFallenRequirement NewRequirement = new OpponentFallenRequirement(Params);
            NewRequirement._MaximumDying = _MaximumDying;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentFallenRequirement CopyRequirement = (OpponentFallenRequirement)Copy;
            _MaximumDying = CopyRequirement._MaximumDying;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The highest dying value it can have. A creature that is unconscious without dying has 0.")]
        [DefaultValue(3)]
        public int MaximumDying
        {
            get
            {
                return _MaximumDying;
            }
            set
            {
                _MaximumDying = value;
            }
        }

        #endregion
    }
}
