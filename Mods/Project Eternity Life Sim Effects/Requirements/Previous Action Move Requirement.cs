using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the action before the one in progress was one of these moves, and nothing more, as a charge that gives its weight to the blow after it.
    public sealed class PreviousActionMoveRequirement : LifeSimRequirement
    {
        private string _Moves = "Stride|Leap";

        public PreviousActionMoveRequirement()
            : this(null)
        {
        }

        public PreviousActionMoveRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Previous Action Move", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Moves = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Moves);
        }

        public override bool CanActivatePassive()
        {
            string PreviousMove = Params.BattleContext.Self.Combat.PreviousMove.ToString();
            foreach (string ListedMove in _Moves.Split('|'))
            {
                if (ListedMove.Trim() == PreviousMove)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            PreviousActionMoveRequirement NewRequirement = new PreviousActionMoveRequirement(Params);
            NewRequirement._Moves = _Moves;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            PreviousActionMoveRequirement CopyRequirement = (PreviousActionMoveRequirement)Copy;
            _Moves = CopyRequirement._Moves;
        }

        #region Properties

        [Category("Character")]
        [Description("The moves, separated by |: Stride or Leap.")]
        [DefaultValue("Stride|Leap")]
        public string Moves
        {
            get
            {
                return _Moves;
            }
            set
            {
                _Moves = value;
            }
        }

        #endregion
    }
}
