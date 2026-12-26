using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is in the bright light of a lit item the character carries, as a torch, and nothing else lights the place brightly, as the sun.
    public sealed class OpponentInOwnLightRequirement : LifeSimRequirement
    {
        public OpponentInOwnLightRequirement()
            : this(null)
        {
        }

        public OpponentInOwnLightRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent In Own Light", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter LightCarrier = Params.BattleContext.Self;
            PlayerCharacter LitCreature = Params.BattleContext.Opponent;
            ItemLight CarriedLight = LightCarrier.Inventory.GetWidestShedLight();
            if (CarriedLight == null || EncounterLight.GetWorldLightLevel(LitCreature) == EncounterLight.LightLevels.Bright)
            {
                return false;
            }

            return CombatFrame.Distance(LightCarrier, LitCreature) <= PracticeMath.ToUnits(CarriedLight.BrightRadiusFeet);
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentInOwnLightRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
