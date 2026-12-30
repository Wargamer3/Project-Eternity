using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The size a creature's traits give it on top of its ancestry, such as a horse raised Large or a mature companion that grows.
    // Read through GetSize, so a character whose unlockables were never read keeps its ancestry's size.
    public sealed class CharacterSize
    {
        private readonly PlayerCharacter Owner;
        private bool HasTraitBaseSize;
        private CharacterAncestry.CharacterSizes TraitBaseSize;
        // Each increase grows the creature by one size if it is at most this size, such as a mature companion that grows when it is Medium or smaller.
        private readonly List<CharacterAncestry.CharacterSizes> ListIncreaseLargestSize;
        // What its traits and feats make it grow to, as a spell that never ends would: it is drawn bigger, but its own size stays the same.
        private readonly List<PassiveGrowth> ListPassiveGrowth;

        public CharacterSize(PlayerCharacter Owner)
        {
            this.Owner = Owner;
            ListIncreaseLargestSize = new List<CharacterAncestry.CharacterSizes>();
            ListPassiveGrowth = new List<PassiveGrowth>();
        }

        public void ClearTraitSizes()
        {
            HasTraitBaseSize = false;
            ListIncreaseLargestSize.Clear();
        }

        public void SetTraitBaseSize(CharacterAncestry.CharacterSizes BaseSize)
        {
            HasTraitBaseSize = true;
            TraitBaseSize = BaseSize;
        }

        public void AddIncrease(CharacterAncestry.CharacterSizes LargestGrowingSize)
        {
            ListIncreaseLargestSize.Add(LargestGrowingSize);
        }

        public void ClearPassiveGrowths()
        {
            ListPassiveGrowth.Clear();
        }

        public void AddPassiveGrowth(PassiveGrowth Growth)
        {
            ListPassiveGrowth.Add(Growth);
        }

        // The largest size its traits and feats make a creature of its own size grow to.
        public CharacterAncestry.CharacterSizes GetPassiveSize(CharacterAncestry.CharacterSizes OwnSize)
        {
            CharacterAncestry.CharacterSizes LargestSize = GetLargestPassiveSize();
            if (LargestSize > OwnSize)
            {
                return LargestSize;
            }

            return OwnSize;
        }

        // The largest size its traits and feats give it, whatever its own. Tiny for none.
        public CharacterAncestry.CharacterSizes GetLargestPassiveSize()
        {
            CharacterAncestry.CharacterSizes LargestSize = CharacterAncestry.CharacterSizes.Tiny;
            foreach (PassiveGrowth Growth in ListPassiveGrowth)
            {
                if (Growth.Size > LargestSize)
                {
                    LargestSize = Growth.Size;
                }
            }

            return LargestSize;
        }

        // How much farther this growth makes it reach, in feet. Nothing for a creature already of that size without it.
        public int GetPassiveReachFeet()
        {
            CharacterAncestry.CharacterSizes OwnSize = GetOwnSize();
            int BestFeet = 0;
            foreach (PassiveGrowth Growth in ListPassiveGrowth)
            {
                if (Growth.Size > OwnSize)
                {
                    BestFeet = Math.Max(BestFeet, Growth.GetReachFeet(OwnSize));
                }
            }

            return BestFeet;
        }

        // The size of the creature's battle form, otherwise its size grown by its increases, then by the spells that affect it.
        public CharacterAncestry.CharacterSizes GetSize()
        {
            if (Owner.BattleForm.HasSize())
            {
                return Owner.ActiveSpells.GetGrownFormSize(Owner.BattleForm.GetSize());
            }

            return Owner.ActiveSpells.GetGrownSize(GetOwnSize());
        }

        // The size of the creature without its spells: the one of its ancestry or its traits, grown by its increases.
        public CharacterAncestry.CharacterSizes GetOwnSize()
        {
            CharacterAncestry.CharacterSizes CurrentSize = Owner.Ancestry.Size;
            if (HasTraitBaseSize)
            {
                CurrentSize = TraitBaseSize;
            }

            foreach (CharacterAncestry.CharacterSizes LargestGrowingSize in ListIncreaseLargestSize)
            {
                if (CurrentSize <= LargestGrowingSize && CurrentSize < CharacterAncestry.CharacterSizes.Gargantuan)
                {
                    ++CurrentSize;
                }
            }

            return CurrentSize;
        }

        // The radius of the space the creature takes in an encounter: a Small or Medium creature takes a 5-foot square, a Large one a 10-foot square, a Tiny one
        // a quarter of a square.
        public float GetSpaceRadiusUnits()
        {
            return GetSpaceRadiusUnits(GetSize());
        }

        public static float GetSpaceRadiusUnits(CharacterAncestry.CharacterSizes Size)
        {
            switch (Size)
            {
                case CharacterAncestry.CharacterSizes.Tiny:
                    return PracticeMath.ToUnits(1.25f);

                case CharacterAncestry.CharacterSizes.Large:
                    return PracticeMath.ToUnits(5f);

                case CharacterAncestry.CharacterSizes.Huge:
                    return PracticeMath.ToUnits(7.5f);

                case CharacterAncestry.CharacterSizes.Gargantuan:
                    return PracticeMath.ToUnits(10f);

                default:
                    return PracticeMath.ToUnits(2.5f);
            }
        }
    }
}
