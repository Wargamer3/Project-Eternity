using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Who a capability is used on in an action fight, where nobody opens a menu to choose: the foe its user faces when it does something to it, or else the ally it helps the most.
    public static class ActionAim
    {
        // What a preview that says nothing is worth: the capability needs no target, or does something no preview counts.
        private const int UnknownWorth = -1;
        // The target can be aimed at, and nothing says what that does to it.
        public const int AimedWorth = 1;
        // An ally with less than this part of its Hit Points comes before a foe, for a spell that heals the one and hurts the other.
        private const double WoundedShare = .6d;

        // WantedFoe: the foe the user faces, null without one. Null when nothing good is expected from the capability on anyone now.
        public static PlayerCharacter GetTarget(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability UsedCapability, PlayerCharacter WantedFoe)
        {
            PlayerCharacter HelpedAlly = GetHelpedAlly(Encounter, User, UsedCapability);
            if (HelpedAlly != null && HelpedAlly.CurrentHP < HelpedAlly.MaxHP * WoundedShare && GetPreview(User, UsedCapability, HelpedAlly).ExpectedHealing > 0)
            {
                return HelpedAlly;
            }

            int FoeWorth = 0;
            if (WantedFoe != null)
            {
                FoeWorth = GetWorth(User, UsedCapability, WantedFoe);
            }

            // What helps an ally can also be aimed at a foe: it isn't given to one.
            if (HelpedAlly != null && FoeWorth <= AimedWorth)
            {
                return HelpedAlly;
            }

            // A spell nobody defends against, and that doesn't hurt, does good to whoever it reaches.
            if (FoeWorth == AimedWorth && IsHelpfulSpell(User, UsedCapability))
            {
                return User;
            }

            if (FoeWorth != 0)
            {
                return WantedFoe;
            }

            if (GetWorth(User, UsedCapability, User) == UnknownWorth)
            {
                return User;
            }

            return null;
        }

        private static bool IsHelpfulSpell(PlayerCharacter User, CharacterCapability UsedCapability)
        {
            Spell UsedSpell = GetSpell(User, UsedCapability);
            return UsedSpell != null && UsedSpell.Defense == Spell.Defenses.None;
        }

        public static bool IsHarmfulSpell(PlayerCharacter User, CharacterCapability UsedCapability)
        {
            Spell UsedSpell = GetSpell(User, UsedCapability);
            return UsedSpell != null && UsedSpell.Defense != Spell.Defenses.None;
        }

        // True for a spell that hurts, even one without a defense, as Force Barrage.
        public static bool IsDamagingSpell(PlayerCharacter User, CharacterCapability UsedCapability)
        {
            Spell UsedSpell = GetSpell(User, UsedCapability);
            if (UsedSpell == null)
            {
                return false;
            }

            return new CastableSpell(User, UsedSpell, string.Empty, null, UsedSpell.Rank, false).DealsDamage(UsedSpell.MaxActions);
        }

        // The spell of the user the capability casts. Null for another one.
        public static Spell GetSpell(PlayerCharacter User, CharacterCapability UsedCapability)
        {
            foreach (Spell OwnedSpell in User.GetKnownAndPreparedSpells())
            {
                if (OwnedSpell.Name == UsedCapability.Name)
                {
                    return OwnedSpell;
                }
            }

            return null;
        }

        // The ally, or the user itself, the capability does the most for. Null when it helps nobody.
        public static PlayerCharacter GetHelpedAlly(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability UsedCapability)
        {
            PlayerCharacter HelpedAlly = null;
            int BestWorth = 0;
            foreach (PlayerCharacter Ally in Encounter.Fight.Bodies)
            {
                if (Ally != User && !Encounter.Fight.Relations.IsAllied(User, Ally))
                {
                    continue;
                }

                AIActionPreview AllyPreview = GetPreview(User, UsedCapability, Ally);
                int Worth = AllyPreview.ExpectedHealing + AllyPreview.ExpectedDamageAvoided + AllyPreview.ExpectedAddedStrikeDamage;
                if (Worth > BestWorth)
                {
                    BestWorth = Worth;
                    HelpedAlly = Ally;
                }
            }

            return HelpedAlly;
        }

        // What the capability is expected to do to the foe, in average damage. UnknownWorth when its effects don't say.
        public static int GetWorth(PlayerCharacter User, CharacterCapability UsedCapability, PlayerCharacter Target)
        {
            AIActionPreview TargetPreview = new AIActionPreview();
            bool IsFullyPreviewed = Preview(User, UsedCapability, Target, TargetPreview);
            int Worth = TargetPreview.ExpectedDamage + TargetPreview.ExpectedWeakening;
            if (Worth <= 0 && (TargetPreview.ExpectedHostileTargetCount > 0 || TargetPreview.ExpectedStrikeCount > 0 || TargetPreview.ExpectedThrownWeapon != null))
            {
                Worth = AimedWorth;
            }

            if (Worth <= 0 && !IsFullyPreviewed)
            {
                return UnknownWorth;
            }

            return Math.Max(0, Worth);
        }

        public static AIActionPreview GetPreview(PlayerCharacter User, CharacterCapability UsedCapability, PlayerCharacter Target)
        {
            AIActionPreview TargetPreview = new AIActionPreview();
            Preview(User, UsedCapability, Target, TargetPreview);
            return TargetPreview;
        }

        // False when an effect of the capability doesn't tell what it would do.
        private static bool Preview(PlayerCharacter User, CharacterCapability UsedCapability, PlayerCharacter Target, AIActionPreview TargetPreview)
        {
            bool IsFullyPreviewed = true;
            Point(User, UsedCapability, Target);
            User.SharedMapContex.AIActionPreview = TargetPreview;
            foreach (ActionEffect UsedEffect in UsedCapability.ListActionEffect)
            {
                IsFullyPreviewed &= UsedEffect.PreviewForAI();
            }

            User.SharedMapContex.AIActionPreview = null;
            return IsFullyPreviewed;
        }

        // Readies the activation of the capability on the target.
        public static void Point(PlayerCharacter User, CharacterCapability UsedCapability, PlayerCharacter Target)
        {
            LifeSimCharacterParams UserParams = User.SharedMapContex;
            UserParams.ActivationContext.ActivatedAction = UsedCapability;
            UserParams.ActivationContext.User = User;
            UserParams.ActivationContext.Target = Target;
            UserParams.ActivationContext.Weapon = null;
            UserParams.ActivationContext.TargetSection = null;
            UsedCapability.Init(UserParams);
        }
    }
}
