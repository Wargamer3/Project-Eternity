using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the rod in Max's hands is worth (RodData): its five abilities, kept in the attributes of its weapon. Potential raises the first
    /// three by up to a fifth, or keeps them down as much.
    /// </summary>
    public class DarkCloud2FishingRod
    {
        public const int AbilityCount = 5;
        public const int AbilityLimit = 100;

        /// <summary>
        /// Synthesis points an ability costs a point (the rod's points page).
        /// </summary>
        public const int AbilityPrice = 100;
        public const int PointLimit = 9999;

        private const int Flight = 0;
        private const int Strength = 1;
        private const int Resilience = 2;
        private const int Potential = 3;
        private const int Luck = 4;

        public readonly bool IsLureRod;

        /// <summary>
        /// How far it throws, from 0 to 100, how fast the fish tires, and how well the line holds.
        /// </summary>
        public readonly int FlightAbility;
        public readonly int StrengthAbility;
        public readonly int ResilienceAbility;

        /// <summary>
        /// From 0 to 1: the bait is lost less often and nothing bites less often.
        /// </summary>
        public readonly float LuckRate;

        public DarkCloud2FishingRod(OwnedWeapon RodWeapon)
        {
            IsLureRod = IsLureRodWeapon(RodWeapon);
            float Rate = 0.8f + 0.2f * RodWeapon.Attributes.GetValue(Potential) / AbilityLimit;
            FlightAbility = (int)Math.Round(RodWeapon.Attributes.GetValue(Flight) * Rate);
            StrengthAbility = (int)Math.Round(RodWeapon.Attributes.GetValue(Strength) * Rate);
            ResilienceAbility = (int)Math.Round(RodWeapon.Attributes.GetValue(Resilience) * Rate);
            LuckRate = RodWeapon.Attributes.GetValue(Luck) / (float)AbilityLimit;
        }

        private static bool IsLureRodWeapon(OwnedWeapon HeldWeapon)
        {
            return HeldWeapon.Definition.RelativePath.EndsWith("/" + DarkCloud2FishingContent.LureRodName);
        }

        /// <summary>
        /// GetActiveEsa: the bait or the lure of a rod.
        /// </summary>
        public static PartyBagSlot GetBait(OwnedWeapon HeldRod, PartyBag Bag)
        {
            if (IsLureRodWeapon(HeldRod))
            {
                return Bag.Fishing.ArrayBait[DarkCloud2PartyFishing.RodLure];
            }

            return Bag.Fishing.ArrayBait[DarkCloud2PartyFishing.RodBait];
        }

        /// <summary>
        /// CGameDataUsed::IsFishingRod.
        /// </summary>
        public static bool IsRod(OwnedWeapon HeldWeapon)
        {
            return HeldWeapon != null && (IsLureRodWeapon(HeldWeapon)
                || HeldWeapon.Definition.RelativePath.EndsWith("/" + DarkCloud2FishingContent.RodName));
        }
    }
}
