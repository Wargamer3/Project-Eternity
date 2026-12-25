using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent has at most the part of its maximum Hit Points, as a dying prey a scavenger waits for.
    public sealed class OpponentHitPointsAtMostRequirement : LifeSimRequirement
    {
        private int _Percent = 50;

        public OpponentHitPointsAtMostRequirement()
            : this(null)
        {
        }

        public OpponentHitPointsAtMostRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Hit Points At Most", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Percent = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Percent);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return Opponent.CurrentHP * 100 <= Opponent.MaxHP * _Percent;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHitPointsAtMostRequirement NewRequirement = new OpponentHitPointsAtMostRequirement(Params);
            NewRequirement._Percent = _Percent;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentHitPointsAtMostRequirement CopyRequirement = (OpponentHitPointsAtMostRequirement)Copy;
            _Percent = CopyRequirement._Percent;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("The part of its maximum Hit Points, in percent.")]
        [DefaultValue(50)]
        public int Percent
        {
            get
            {
                return _Percent;
            }

            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
