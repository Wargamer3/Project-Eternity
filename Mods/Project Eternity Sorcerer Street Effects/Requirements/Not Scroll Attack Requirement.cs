using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetNotScrollAttackRequirement : SorcererStreetRequirement
    {
        public SorcererStreetNotScrollAttackRequirement()
            : this(null)
        {
        }

        public SorcererStreetNotScrollAttackRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Not Scroll Attack", Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        public override bool CanActivatePassive()
        {
            BattleCreatureInfo Attacker = Params.GlobalContext.SelfCreature;
            if (Attacker.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).ScrollAttack)
            {
                return false;
            }

            // A creature can be equipped as an item, so the equipped card is not always an item card.
            ItemCard EquippedItem = Attacker.Item as ItemCard;
            return EquippedItem == null || EquippedItem.ItemType != ItemCard.ItemTypes.Scrolls;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetNotScrollAttackRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
