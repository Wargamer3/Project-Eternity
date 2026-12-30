using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The place or the creature from which the user of a spell sees or hears, as an eye left in the air or its familiar far away. Its player can look from there.
    public sealed class SpellViewpoint
    {
        // The creature the spell is cast at, the middle of its area, or the image it makes.
        public enum Places : byte { Target, AreaCenter, Image }

        // The eyes of what stands there, over the ground.
        private const float EyeHeightFeet = 3f;

        private readonly ActiveSpell SourceSpell;
        private readonly Places Place;
        public readonly bool GivesSight;
        // How far it hears from there, in feet. 0 for a spell that gives no hearing.
        public readonly int HearingFeet;
        // Its user doesn't sense anything around its own body while it looks from there.
        public readonly bool ReplacesOwnSenses;
        // Its user looks from there now, instead of with its own eyes.
        public bool IsLookedThrough;

        public SpellViewpoint(ActiveSpell SourceSpell, Places Place, bool GivesSight, int HearingFeet, bool ReplacesOwnSenses)
        {
            this.SourceSpell = SourceSpell;
            this.Place = Place;
            this.GivesSight = GivesSight;
            this.HearingFeet = HearingFeet;
            this.ReplacesOwnSenses = ReplacesOwnSenses;
            IsLookedThrough = GivesSight;
        }

        // Null for an eye that no creature carries, and once that creature is gone.
        private PlayerCharacter GetCreature()
        {
            if (Place == Places.Image)
            {
                foreach (PlayerCharacter SummonedImage in SourceSpell.ListSummoned)
                {
                    if (SummonedImage.CurrentHP > 0)
                    {
                        return SummonedImage;
                    }
                }

                return null;
            }

            if (Place == Places.Target && SourceSpell.CastTarget != null && !SourceSpell.CastTarget.Combat.Dead)
            {
                return SourceSpell.CastTarget;
            }

            return null;
        }

        // False when nothing is left there to look from.
        public bool IsOpen()
        {
            if (Place == Places.AreaCenter)
            {
                return SourceSpell.CastArea != null;
            }

            return GetCreature() != null;
        }

        public MapInfo GetFrame()
        {
            if (Place == Places.AreaCenter)
            {
                return SourceSpell.CastArea.Frame;
            }

            return CombatFrame.FrameOf(GetCreature());
        }

        // In the frame of its own chunk (GetFrame).
        public Vector3 GetPosition()
        {
            if (Place == Places.AreaCenter)
            {
                return SourceSpell.CastArea.Origin;
            }

            return GetCreature().Position;
        }

        public Vector3 GetEyes()
        {
            return GetPosition() + Vector3.UnitZ * PracticeMath.ToUnits(EyeHeightFeet);
        }

        public bool Hears(PlayerCharacter Creature)
        {
            return HearingFeet > 0 && IsOpen() && Vector3.Distance(CombatFrame.PositionIn(Creature, GetFrame()), GetPosition()) <= PracticeMath.ToUnits(HearingFeet);
        }
    }
}
