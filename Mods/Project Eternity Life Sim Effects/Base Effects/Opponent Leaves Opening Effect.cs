using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent is off-guard to the melee attacks of the character, or of everyone, for a time, as one that fell for a feint.
    public sealed class OpponentLeavesOpeningEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Opponent Leaves Opening";

        private int _TurnEnds = 2;
        private bool _ToEveryone = false;
        private bool _OnlyNextAttack = false;

        public OpponentLeavesOpeningEffect()
            : base(Name, false)
        {
        }

        public OpponentLeavesOpeningEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TurnEnds = BR.ReadInt32();
            _ToEveryone = BR.ReadBoolean();
            _OnlyNextAttack = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TurnEnds);
            BW.Write(_ToEveryone);
            BW.Write(_OnlyNextAttack);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter Attacker = Self;
            if (_ToEveryone)
            {
                Attacker = null;
            }

            Params.BattleContext.Opponent.Combat.GrantStrikeOpening(Attacker, Self, _TurnEnds, _OnlyNextAttack, null);
            return "Opening";
        }

        protected override BaseEffect DoCopy()
        {
            OpponentLeavesOpeningEffect NewEffect = new OpponentLeavesOpeningEffect(Params);
            NewEffect._TurnEnds = _TurnEnds;
            NewEffect._ToEveryone = _ToEveryone;
            NewEffect._OnlyNextAttack = _OnlyNextAttack;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            OpponentLeavesOpeningEffect CopyEffect = (OpponentLeavesOpeningEffect)Copy;
            _TurnEnds = CopyEffect._TurnEnds;
            _ToEveryone = CopyEffect._ToEveryone;
            _OnlyNextAttack = CopyEffect._OnlyNextAttack;
        }

        #region Properties

        [Category("Opening")]
        [Description("How many ends of the turns of the character close it: 2 for the end of its next turn when it is given during its own.")]
        [DefaultValue(2)]
        public int TurnEnds
        {
            get
            {
                return _TurnEnds;
            }
            set
            {
                _TurnEnds = value;
            }
        }

        [Category("Opening")]
        [Description("Every attacker can use it, not only the character.")]
        [DefaultValue(false)]
        public bool ToEveryone
        {
            get
            {
                return _ToEveryone;
            }
            set
            {
                _ToEveryone = value;
            }
        }

        [Category("Opening")]
        [Description("The next attack that uses the opening closes it.")]
        [DefaultValue(false)]
        public bool OnlyNextAttack
        {
            get
            {
                return _OnlyNextAttack;
            }
            set
            {
                _OnlyNextAttack = value;
            }
        }

        #endregion
    }
}
