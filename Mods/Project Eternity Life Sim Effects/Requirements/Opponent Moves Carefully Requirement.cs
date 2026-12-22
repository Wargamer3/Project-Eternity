using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent's last move action is a Step, as one that enters a greasy square without slipping, or another move when excluded.
    public sealed class OpponentMovesCarefullyRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentMovesCarefullyRequirement()
            : this(null)
        {
        }

        public OpponentMovesCarefullyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Moves Carefully", Params)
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
            return Params.BattleContext.Opponent.Combat.MovesCarefully != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentMovesCarefullyRequirement NewRequirement = new OpponentMovesCarefullyRequirement(Params);

            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentMovesCarefullyRequirement CopyRequirement = (OpponentMovesCarefullyRequirement)Copy;

            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when the opponent must not move carefully.")]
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
