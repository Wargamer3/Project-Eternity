using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent used a move action during its turn, such as a Stride, or didn't when it is excluded, as a spell that hurts a creature that stayed put.
    public sealed class OpponentTookMoveActionRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentTookMoveActionRequirement()
            : this(null)
        {
        }

        public OpponentTookMoveActionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Took Move Action", Params)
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
            return Params.BattleContext.Opponent.Combat.TookMoveAction != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentTookMoveActionRequirement NewRequirement = new OpponentTookMoveActionRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentTookMoveActionRequirement CopyRequirement = (OpponentTookMoveActionRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when the opponent must not have used a move action during its turn.")]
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
