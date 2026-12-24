using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the character hit is off-guard against its melee Strikes until the end of a turn of the character, or against the next one alone, as after a Feint. Runs at
    // the After Strike Hit moment.
    public sealed class StrikeLeavesOpeningEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Leaves Opening";

        private int _TurnEnds = 1;
        private bool _OnlyNextStrike = true;

        public StrikeLeavesOpeningEffect()
            : base(Name, false)
        {
        }

        public StrikeLeavesOpeningEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TurnEnds = BR.ReadInt32();
            _OnlyNextStrike = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TurnEnds);
            BW.Write(_OnlyNextStrike);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            PlayerCharacter Target = Params.BattleContext.Opponent;
            Target.Combat.GrantStrikeOpening(Attacker, Attacker, _TurnEnds, _OnlyNextStrike, null);
            return "Opening against " + Target.Name;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeLeavesOpeningEffect NewEffect = new StrikeLeavesOpeningEffect(Params);
            NewEffect._TurnEnds = _TurnEnds;
            NewEffect._OnlyNextStrike = _OnlyNextStrike;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeLeavesOpeningEffect CopyEffect = (StrikeLeavesOpeningEffect)Copy;
            _TurnEnds = CopyEffect._TurnEnds;
            _OnlyNextStrike = CopyEffect._OnlyNextStrike;
        }

        #region Properties

        [Category("Opening")]
        [Description("How many ends of the turns of the character the opening lasts, the current turn included.")]
        [DefaultValue(1)]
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
        [Description("The opening ends once the character made one melee Strike against the creature.")]
        [DefaultValue(true)]
        public bool OnlyNextStrike
        {
            get
            {
                return _OnlyNextStrike;
            }
            set
            {
                _OnlyNextStrike = value;
            }
        }

        #endregion
    }
}
