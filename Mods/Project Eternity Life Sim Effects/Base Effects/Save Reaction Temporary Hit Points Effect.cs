using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reactor gains temporary Hit Points equal to the rank of the spell it saves against, as one whose shell drinks the magic it resists. Nothing against what isn't a
    // spell. Runs before the save (Before Save).
    public sealed class SaveReactionTemporaryHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reaction Temporary Hit Points";

        public SaveReactionTemporaryHitPointsEffect()
            : base(Name, false)
        {
        }

        public SaveReactionTemporaryHitPointsEffect(LifeSimCharacterParams Params)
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
            TriggeringSpell SavedSpell = Params.SaveContext.Save.Effect.Spell;
            if (SavedSpell == null)
            {
                return "Not a spell";
            }

            PlayerCharacter Reactor = Params.BattleContext.Self;
            Params.BattleContext.Fight.OfferTemporaryHitPoints(Reactor, SavedSpell.CastRank, SavedSpell.SpellName, false);
            return SavedSpell.CastRank + " temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            return new SaveReactionTemporaryHitPointsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
