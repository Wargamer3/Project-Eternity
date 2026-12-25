using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The trigger of a reaction that only hinders its target (Spell Reaction Trigger). The AI uses the first of its options that takes something more from the target than what the
    // target already suffers from.
    public sealed class SpellWeakeningTriggerEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Weakening Trigger";

        public SpellWeakeningTriggerEffect()
            : base(Name, false)
        {
        }

        public SpellWeakeningTriggerEffect(LifeSimCharacterParams Params)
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
            return "Reaction trigger";
        }

        public override bool PreviewForAI()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            CastableSpell SpellToCast = Params.SpellCastContext.LastingSpell.SourceCastableSpell;
            return SpellWeakeningAI.TakesSomethingAI(Params, BattleContext.Fight, SpellToCast, BattleContext.Opponent);
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellWeakeningTriggerEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
