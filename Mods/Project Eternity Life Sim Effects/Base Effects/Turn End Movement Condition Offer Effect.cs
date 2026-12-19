using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // As its turn ends, the character can end one of the conditions that slow it, keep it in place or cost it actions.
    public sealed class TurnEndMovementConditionOfferEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Turn End Movement Condition Offer";

        public TurnEndMovementConditionOfferEffect()
            : base(Name, false)
        {
        }

        public TurnEndMovementConditionOfferEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            List<ActiveCondition> ListEndableCondition = Params.TurnEndContext.ListEndableCondition;
            foreach (ActiveCondition HinderingCondition in TraitOwner.Combat.Conditions)
            {
                if (HinderingCondition.Value <= 0)
                {
                    continue;
                }

                if (HinderingCondition.Speed > 0 || BattleCondition.Listed(HinderingCondition.Flag, "Immobilized") || (HinderingCondition.Name == "Slowed" && HinderingCondition.Actions > 0))
                {
                    ListEndableCondition.Add(HinderingCondition);
                }
            }

            return "Movement conditions offered";
        }

        protected override BaseEffect DoCopy()
        {
            TurnEndMovementConditionOfferEffect NewEffect = new TurnEndMovementConditionOfferEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
