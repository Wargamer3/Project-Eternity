using System.IO;
using ProjectEternity.Core;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reactor loses Hit Points, as the feedback of a spell it destroyed: dice rolled once, or once per rank of the spell that triggered the reaction.
    // Added at the moment the reaction acts on.
    public sealed class ReactorLosesHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Reactor Loses Hit Points";

        private int _DiceCount = 1;
        private int _DiceFaces = 8;
        private bool _PerTriggeringRank = true;

        public ReactorLosesHitPointsEffect()
            : base(Name, false)
        {
        }

        public ReactorLosesHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _PerTriggeringRank = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_PerTriggeringRank);
        }

        public override bool CanActivate()
        {
            return !_PerTriggeringRank || (Params.SpellCastContext.Trigger != null && Params.SpellCastContext.Trigger.Spell != null);
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Reactor = Params.BattleContext.Self;
            int Lost = 0;
            for (int D = 0; D < GetDiceCount(); D++)
            {
                Lost += RandomHelper.Next(_DiceFaces) + 1;
            }

            Lost = LifeSimCombatOperations.ApplyHurt(Reactor, Lost);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Reactor).AddText(" loses ").AddNumber(Lost).AddText(" Hit Points."));

            return "Hit points lost";
        }

        // The AI pays the price only when it keeps more than half its Hit Points at the worst roll.
        public override bool PreviewForAI()
        {
            PlayerCharacter Reactor = Params.BattleContext.Self;
            return Reactor.CurrentHP - GetDiceCount() * _DiceFaces > Reactor.MaxHP / 2;
        }

        private int GetDiceCount()
        {
            if (_PerTriggeringRank)
            {
                return _DiceCount * Params.SpellCastContext.Trigger.Spell.CastRank;
            }

            return _DiceCount;
        }

        protected override BaseEffect DoCopy()
        {
            ReactorLosesHitPointsEffect NewEffect = new ReactorLosesHitPointsEffect(Params);

            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._PerTriggeringRank = _PerTriggeringRank;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReactorLosesHitPointsEffect CopyEffect = (ReactorLosesHitPointsEffect)Copy;

            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _PerTriggeringRank = CopyEffect._PerTriggeringRank;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("Number of dice rolled, for each rank of the triggering spell when PerTriggeringRank.")]
        [DefaultValue(1)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }
            set
            {
                _DiceCount = value;
            }
        }

        [Category("Hit Points")]
        [Description("Faces of each die.")]
        [DefaultValue(8)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }
            set
            {
                _DiceFaces = value;
            }
        }

        [Category("Hit Points")]
        [Description("True when the dice are rolled once per rank of the triggering spell.")]
        [DefaultValue(true)]
        public bool PerTriggeringRank
        {
            get
            {
                return _PerTriggeringRank;
            }
            set
            {
                _PerTriggeringRank = value;
            }
        }

        #endregion
    }
}
