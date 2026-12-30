using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The images a spell makes: what they look like, where they stand, how they strike, and how they end. One hit is enough to dispel any of them.
    public sealed class SpellImageRules
    {
        // At the middle of each area the spell places, beside the spell user, or behind the target.
        public enum Places : byte { AreaCenters, BesideSpellUser, BehindTarget }

        public readonly string ImageName;
        // The bestiary creature it looks like. Empty for the spell user itself.
        public readonly string LikenessPath;
        public readonly CharacterAncestry.CharacterSizes Size;
        public readonly int SpeedFeet;
        public readonly Places Place;
        // The Strike it makes with the actions a Sustain gives it. Empty for an image that only stands there.
        public string StrikeName;
        public int StrikeDice;
        public int StrikeDieFace;
        public int StrikeDicePerRank;
        // How many bodies it is made of, as a troop, and their size.
        public int BodyCount;
        public CharacterAncestry.CharacterSizes BodySize;
        // Nobody else than the creatures the spell affects sees it.
        public bool SeenOnlyByAffected;
        // The flat check its user makes when one of several is hit, for the others to stay. 0 when all of them end with it.
        public int ShatterDifficulty;
        // It is as much its user as the user itself: they have the same Hit Points, and a blow doesn't dispel it.
        public bool SharesLife;
        // Its defenses and its actions, when it is more than a likeness. Null for one the first blow dispels.
        public SpellImageBody Body;

        public SpellImageRules(string ImageName, string LikenessPath, CharacterAncestry.CharacterSizes Size, int SpeedFeet, Places Place)
        {
            this.ImageName = ImageName;
            this.LikenessPath = LikenessPath;
            this.Size = Size;
            this.SpeedFeet = SpeedFeet;
            this.Place = Place;
            StrikeName = string.Empty;
            BodyCount = 1;
            BodySize = CharacterAncestry.CharacterSizes.Medium;
        }

        // It has the DC of the spell as its Armor Class, and its saves follow from it.
        public BestiaryEntry CreateEntry(ActiveSpell CallingSpell)
        {
            PlayerCharacter SpellUser = CallingSpell.SpellUser;
            BestiaryEntry Entry = SpellDecoy.CreateDouble(SpellUser);
            Entry.Name = ImageName;
            if (LikenessPath.Length > 0)
            {
                BestiaryEntry Likeness = new BestiaryEntry(LikenessPath);
                Entry.ModelPath = Likeness.ModelPath;
                Entry.CreatureTrait = Likeness.CreatureTrait;
                Entry.Size = Size;
                Entry.SpeedFeet = SpeedFeet;
                Entry.ArmorClass = CallingSpell.DifficultyClass;
                Entry.Fortitude = CallingSpell.DifficultyClass - 10;
                Entry.Reflex = CallingSpell.DifficultyClass - 10;
                Entry.Will = CallingSpell.DifficultyClass - 10;
            }

            if (StrikeName.Length > 0)
            {
                int DiceCount = GetStrikeDice(CallingSpell.CastRank, CallingSpell.CastSpell);
                BestiaryStrike ImageStrike = new BestiaryStrike();
                ImageStrike.Name = StrikeName;
                ImageStrike.AttackBonus = SpellUser.Combat.GetBestSpellAttackModifier();
                ImageStrike.Damage = DiceCount + "d" + StrikeDieFace;
                ImageStrike.DamageType = "Mental";
                ImageStrike.TechniqueName = WeaponTechnique.BareHandsName;
                ImageStrike.Traits = "Pathfinder 2e/Traits/Nonlethal [f333705ccb]";
                Entry.ListStrike.Add(ImageStrike);
            }

            if (Body != null)
            {
                Entry.SpeedFeet = SpeedFeet;
                Body.Shape(Entry, CallingSpell.CastSpell.GetHeightenSteps(CallingSpell.CastRank));
            }

            return Entry;
        }

        public bool CanStrike()
        {
            return StrikeName.Length > 0;
        }

        // True when it has something to do on the turn of its user.
        public bool CanAct()
        {
            return CanStrike() || (Body != null && Body.AbilityPaths.Length > 0);
        }

        public int GetAverageStrikeDamage(int CastRank, Spell CallingSpell)
        {
            return GetStrikeDice(CastRank, CallingSpell) * (StrikeDieFace + 1) / 2;
        }

        private int GetStrikeDice(int CastRank, Spell CallingSpell)
        {
            return StrikeDice + StrikeDicePerRank * (CastRank - CallingSpell.Rank);
        }
    }
}
