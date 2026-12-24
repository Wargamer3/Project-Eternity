using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character feels the creatures its Seek missed: each one it could not detect is only hidden from it. Read at the Seek Fails moment.
    public sealed class RevealsMissedCreaturesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Reveals Missed Creatures";

        public RevealsMissedCreaturesEffect()
            : base(Name, false)
        {
        }

        public RevealsMissedCreaturesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            foreach (PlayerCharacter MissedCreature in Params.SpellCastContext.Trigger.ListThreatenedCreature)
            {
                Fight.Awareness.NoteFound(Self, MissedCreature, EncounterAwareness.DetectionStates.Hidden);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Self).AddText(" senses ").AddCombatant(MissedCreature).AddText("."));
            }

            return "Senses missed creatures";
        }

        protected override BaseEffect DoCopy()
        {
            RevealsMissedCreaturesEffect NewEffect = new RevealsMissedCreaturesEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
