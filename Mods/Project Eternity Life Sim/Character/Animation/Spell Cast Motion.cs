using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body motion of a spell: its clip, when the spell leaves the hands in it, and when the body goes back to what it was doing.
    // The seconds were read on the clips: the hands reach the target side, the ground or the top of their raise at the release.
    public sealed class SpellCastMotion
    {
        private static readonly List<string> ListRightHand = new List<string> { "RightHand" };
        private static readonly List<string> ListBothHands = new List<string> { "RightHand", "LeftHand" };
        private static readonly List<string> ListHead = new List<string> { "Head" };

        // One hand throws the spell at its target, as a ray or a bolt.
        private static readonly SpellCastMotion Throw = new SpellCastMotion("Standing 1H Magic Attack 01", .88f, 1.8f, ListRightHand);
        // One hand swings up from the ground, and the spell takes hold of its target.
        private static readonly SpellCastMotion Seize = new SpellCastMotion("Standing 1H Magic Attack 03", .95f, 1.85f, ListRightHand);
        // Both hands gather the spell overhead and push it forward, as a cone or a ball of fire.
        private static readonly SpellCastMotion Push = new SpellCastMotion("Standing 2H Magic Attack 01", 1.2f, 2f, ListBothHands);
        // Both hands slam the ground, and the spell spreads around its user.
        private static readonly SpellCastMotion GroundSlam = new SpellCastMotion("Standing 2H Magic Area Attack 01", 1.35f, 2.15f, ListBothHands);
        // One hand is raised, as to help a creature or to protect oneself.
        private static readonly SpellCastMotion RaisedHand = new SpellCastMotion("standing 1H cast spell 01", .75f, 1.45f, ListRightHand);
        // Both hands lift the spell from the ground, as a wall or a summoned creature.
        private static readonly SpellCastMotion RaisedHands = new SpellCastMotion("Standing 2H Cast Spell 01", 1.45f, 1.9f, ListBothHands);

        // From the ground, propped on the left hand: the free hand pushes the spell, and an armed one points its weapon.
        private static readonly SpellCastMotion ProneUnarmed = new SpellCastMotion("Prone Cast Unarmed", .5f, 1.3f, ListRightHand);
        private static readonly SpellCastMotion ProneOneHanded = new SpellCastMotion("Prone Strike One Handed", .42f, 1.15f, ListRightHand);
        private static readonly SpellCastMotion ProneTwoHanded = new SpellCastMotion("Prone Strike Two Handed", .42f, 1.15f, ListRightHand);

        // The roar of a rage, with the chest out: both fists low, or the weapon raised.
        private static readonly SpellCastMotion BattleCryUnarmed = new SpellCastMotion("Battle Cry Unarmed", .66f, 1.95f, ListHead);
        private static readonly SpellCastMotion BattleCryOneHanded = new SpellCastMotion("Battle Cry One Handed", .66f, 1.95f, ListHead);
        private static readonly SpellCastMotion BattleCryTwoHanded = new SpellCastMotion("Battle Cry Two Handed", .66f, 1.95f, ListHead);

        // The motions of the spells, whatever the hands hold.
        public static readonly SpellCastMotion[] ArrayMotion = new SpellCastMotion[] { Throw, Seize, Push, GroundSlam, RaisedHand, RaisedHands };

        public readonly string ClipName;
        public readonly float ReleaseSeconds;
        public readonly float EndSeconds;
        // The hands the spell leaves from, or the head for a cry.
        public readonly List<string> ListHandBoneName;

        private SpellCastMotion(string ClipName, float ReleaseSeconds, float EndSeconds, List<string> ListHandBoneName)
        {
            this.ListHandBoneName = ListHandBoneName;
            this.ClipName = ClipName;
            this.ReleaseSeconds = ReleaseSeconds;
            this.EndSeconds = EndSeconds;
        }

        // The raised hand a creature puts up a shield of magic with.
        public static SpellCastMotion GetRaisedHand()
        {
            return RaisedHand;
        }

        // A creature knocked prone casts without standing up. HandsName: Unarmed, One Handed or Two Handed.
        public static SpellCastMotion GetProneMotion(string HandsName)
        {
            switch (HandsName)
            {
                case "One Handed":
                    return ProneOneHanded;

                case "Two Handed":
                    return ProneTwoHanded;

                default:
                    return ProneUnarmed;
            }
        }

        // The motion of an action on its user that isn't a spell, as a rage. HandsName: Unarmed, One Handed or Two Handed.
        public static SpellCastMotion GetBattleCry(string HandsName)
        {
            switch (HandsName)
            {
                case "One Handed":
                    return BattleCryOneHanded;

                case "Two Handed":
                    return BattleCryTwoHanded;

                default:
                    return BattleCryUnarmed;
            }
        }

        // An action that has its user Strike, make a maneuver, reload a weapon or duck behind something is seen by that alone.
        private static bool HasOwnMotion(LifeSimSpellCastContext SpellCastContext)
        {
            bool MakesBlow = SpellCastContext.ListStrike.Count > 0 || SpellCastContext.ListManeuver.Count > 0;
            return MakesBlow || SpellCastContext.WeaponHandling.ReloadsWeapon || TakenCover.IsGivenBy(SpellCastContext);
        }

        private static bool IsCry(LifeSimSpellCastContext SpellCastContext, bool AimsAtCreature)
        {
            List<string> ListTraitPath = SpellCastContext.CastSpell.ListTraitsRelativePath;
            if (AimsAtCreature)
            {
                return SaveEffect.HasTraitName(ListTraitPath, "Fear");
            }

            return SaveEffect.HasTraitName(ListTraitPath, "Rage") || SaveEffect.HasTraitName(ListTraitPath, "Emotion")
                || SaveEffect.HasTraitName(ListTraitPath, "Auditory") || SaveEffect.HasTraitName(SpellCastContext.ListActionTraitPath, "Auditory");
        }

        // A spell a creature defends against is sent at it, and one with an area around its user strikes the ground. The others are raised, with both hands when they
        // place something instead of reaching a creature. An action that isn't a spell is a cry when it frightens creatures or fires its user up, points a creature out,
        // as a prey, or draws the eyes with a hand, as a diversion. HandsName: Unarmed, One Handed or Two Handed, for such an action. Null for one without a gesture.
        public static SpellCastMotion GetMotion(LifeSimSpellCastContext SpellCastContext, string HandsName)
        {
            bool AimsAtCreature = SpellCastContext.CastSpell.TargetType != Spell.TargetTypes.None;
            if (SpellCastContext.CastSpell.IsAction())
            {
                if (HasOwnMotion(SpellCastContext))
                {
                    return null;
                }

                if (IsCry(SpellCastContext, AimsAtCreature))
                {
                    return GetBattleCry(HandsName);
                }

                bool DrawsEyes = SaveEffect.HasTraitName(SpellCastContext.ListActionTraitPath, "Manipulate");
                if (!AimsAtCreature && SpellCastContext.Area == Spell.Areas.None && !DrawsEyes)
                {
                    return null;
                }
            }

            // A spell whose user makes Strikes is raised first: its attack swings, shoots or hurls the weapon.
            if (SpellCastContext.Defense == Spell.Defenses.None || (SpellCastContext.Defense == Spell.Defenses.AC && !SpellCastContext.IsSpellAttack()))
            {
                if (SpellCastContext.Area == Spell.Areas.None && (AimsAtCreature || SpellCastContext.ActionsSpent < 3))
                {
                    return RaisedHand;
                }
                return RaisedHands;
            }

            if (SpellCastContext.Area == Spell.Areas.Emanation)
            {
                return GroundSlam;
            }

            if (SpellCastContext.Area != Spell.Areas.None)
            {
                return Push;
            }

            if (SpellCastContext.Defense == Spell.Defenses.AC)
            {
                return Throw;
            }
            return Seize;
        }
    }
}
