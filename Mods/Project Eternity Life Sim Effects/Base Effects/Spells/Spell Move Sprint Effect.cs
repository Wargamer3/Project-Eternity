using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last move the spell has made goes on for several Strides in a row, and can be held to a straight line, as a sprint. Runs at the Spell Cast moment, after that move
    // is added.
    public sealed class SpellMoveSprintEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Move Sprint";

        private int _MoveCount = 2;
        private bool _IsStraight = false;

        public SpellMoveSprintEffect()
            : base(Name, false)
        {
        }

        public SpellMoveSprintEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MoveCount = BR.ReadInt32();
            _IsStraight = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MoveCount);
            BW.Write(_IsStraight);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<GrantedMoveRules> ListGrantedMove = Params.SpellCastContext.ListGrantedMove;
            if (ListGrantedMove.Count > 0)
            {
                GrantedMoveRules SprintRules = ListGrantedMove[ListGrantedMove.Count - 1];
                SprintRules.MoveCount = _MoveCount;
                SprintRules.IsStraight = _IsStraight;
            }

            return "Moves " + _MoveCount + " times";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMoveSprintEffect NewEffect = new SpellMoveSprintEffect(Params);
            NewEffect._MoveCount = _MoveCount;
            NewEffect._IsStraight = _IsStraight;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMoveSprintEffect CopyEffect = (SpellMoveSprintEffect)Copy;
            _MoveCount = CopyEffect._MoveCount;
            _IsStraight = CopyEffect._IsStraight;
        }

        #region Properties

        [Category("Move")]
        [Description("How many times in a row the move is made.")]
        [DefaultValue(2)]
        public int MoveCount
        {
            get
            {
                return _MoveCount;
            }
            set
            {
                _MoveCount = value;
            }
        }

        [Category("Move")]
        [Description("All the movement is in a straight line.")]
        [DefaultValue(false)]
        public bool IsStraight
        {
            get
            {
                return _IsStraight;
            }
            set
            {
                _IsStraight = value;
            }
        }

        #endregion
    }
}
