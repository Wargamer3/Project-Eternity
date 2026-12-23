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

        public CharacterSize(PlayerCharacter Owner)
        {
            this.Owner = Owner;
            ListIncreaseLargestSize = new List<CharacterAncestry.CharacterSizes>();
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

        // The size of the creature's battle form, otherwise its size grown by its increases, then by the spells that affect it.
        public CharacterAncestry.CharacterSizes GetSize()
        {
            if (Owner.BattleForm.HasSize())
            {
                return Owner.BattleForm.GetSize();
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
