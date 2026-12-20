using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Marks the moment and the requirements of its activation as the trigger of a reaction spell, as a melee Strike against its user:
    // once its user uses the reaction there, the spell is cast (CastableSpell.CastAsReaction). A trigger whose activation has other effects, such as a reroll, needs none.
    public sealed class SpellReactionTriggerEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Reaction Trigger";

        public SpellReactionTriggerEffect()
            : base(Name, false)
        {
        }

        public SpellReactionTriggerEffect(LifeSimCharacterParams Params)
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

        // The AI always uses it.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellReactionTriggerEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
