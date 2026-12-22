using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell Target Dealt Damage moment, the creature the spell affects can't observe the creature it damaged until the end of its turn, as a curse that
    // blinds it with outrage. Once per round when said.
    public sealed class SpellHidesDamagedCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Hides Damaged Creature";

        private bool _OncePerRound = false;

        public SpellHidesDamagedCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellHidesDamagedCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OncePerRound = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OncePerRound);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            Skirmish Fight = BattleContext.Fight;
            if (!_OncePerRound || LastingSpell.HidingRound != Fight.Round)
            {
                LastingSpell.HidingRound = Fight.Round;
                Fight.Awareness.BlockObservation(Fight, BattleContext.Opponent, BattleContext.ThreatenedCreature);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(BattleContext.Opponent).AddText(" can't see ").AddCombatant(BattleContext.ThreatenedCreature)
                    .AddText(" until the end of its turn."));
            }

            return "Hides the damaged creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHidesDamagedCreatureEffect NewEffect = new SpellHidesDamagedCreatureEffect(Params);

            NewEffect._OncePerRound = _OncePerRound;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHidesDamagedCreatureEffect CopyEffect = (SpellHidesDamagedCreatureEffect)Copy;

            _OncePerRound = CopyEffect._OncePerRound;
        }

        #region Properties

        [Category("Observation")]
        [Description("True when it happens only the first time each round the creature damages one.")]
        [DefaultValue(false)]
        public bool OncePerRound
        {
            get
            {
                return _OncePerRound;
            }
            set
            {
                _OncePerRound = value;
            }
        }

        #endregion
    }
}
