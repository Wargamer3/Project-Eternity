namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body motion of a spell: its clip, when the spell leaves the hands in it, and when the body goes back to what it was doing.
    // The seconds were read on the clips: the hands reach the target side, the ground or the top of their raise at the release.
    public sealed class SpellCastMotion
    {
        // One hand throws the spell at its target, as a ray or a bolt.
        private static readonly SpellCastMotion Throw = new SpellCastMotion("Standing 1H Magic Attack 01", .88f, 1.8f);
        // One hand swings up from the ground, and the spell takes hold of its target.
        private static readonly SpellCastMotion Seize = new SpellCastMotion("Standing 1H Magic Attack 03", .95f, 1.85f);
        // Both hands gather the spell overhead and push it forward, as a cone or a ball of fire.
        private static readonly SpellCastMotion Push = new SpellCastMotion("Standing 2H Magic Attack 01", 1.2f, 2f);
        // Both hands slam the ground, and the spell spreads around its user.
        private static readonly SpellCastMotion GroundSlam = new SpellCastMotion("Standing 2H Magic Area Attack 01", 1.35f, 2.15f);
        // One hand is raised, as to help a creature or to protect oneself.
        private static readonly SpellCastMotion RaisedHand = new SpellCastMotion("standing 1H cast spell 01", .75f, 1.45f);
        // Both hands lift the spell from the ground, as a wall or a summoned creature.
        private static readonly SpellCastMotion RaisedHands = new SpellCastMotion("Standing 2H Cast Spell 01", 1.45f, 1.9f);

        // From the ground, propped on the left hand: the free hand pushes the spell, and an armed one points its weapon.
        private static readonly SpellCastMotion ProneUnarmed = new SpellCastMotion("Prone Cast Unarmed", .5f, 1.3f);
        private static readonly SpellCastMotion ProneOneHanded = new SpellCastMotion("Prone Strike One Handed", .42f, 1.15f);
        private static readonly SpellCastMotion ProneTwoHanded = new SpellCastMotion("Prone Strike Two Handed", .42f, 1.15f);

        public static readonly SpellCastMotion[] ArrayMotion = new SpellCastMotion[] { Throw, Seize, Push, GroundSlam, RaisedHand, RaisedHands };

        public readonly string ClipName;
        public readonly float ReleaseSeconds;
        public readonly float EndSeconds;

        private SpellCastMotion(string ClipName, float ReleaseSeconds, float EndSeconds)
        {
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

        // A spell a creature defends against is sent at it, and one with an area around its user strikes the ground. The others are raised, with both hands when they
        // place something instead of reaching a creature.
        public static SpellCastMotion GetMotion(LifeSimSpellCastContext SpellCastContext)
        {
            bool AimsAtCreature = SpellCastContext.CastSpell.TargetType != Spell.TargetTypes.None;
            if (SpellCastContext.Defense == Spell.Defenses.None)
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
