using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell summons a bestiary creature with one of the traits and none of the excluded ones, up to the level its rank allows. The creatures it can summon
    // become the spell's choices, the strongest first. Added at the Spell Cast moment.
    public sealed class SpellSummonEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Summon";

        private string _TraitPaths = "";
        private string _ExcludedTraitPaths = "";
        private int[] _ArrayMaxLevelByRank;

        public SpellSummonEffect()
            : base(Name, false)
        {
            _ArrayMaxLevelByRank = new int[] { -1, 1, 2, 3, 5, 7, 9, 11, 13, 15 };
        }

        public SpellSummonEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
            _ArrayMaxLevelByRank = new int[] { -1, 1, 2, 3, 5, 7, 9, 11, 13, 15 };
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _ExcludedTraitPaths = BR.ReadString();
            _ArrayMaxLevelByRank = new int[BR.ReadInt32()];
            for (int R = 0; R < _ArrayMaxLevelByRank.Length; R++)
            {
                _ArrayMaxLevelByRank[R] = BR.ReadInt32();
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_ExcludedTraitPaths);
            BW.Write(_ArrayMaxLevelByRank.Length);
            foreach (int RankMaxLevel in _ArrayMaxLevelByRank)
            {
                BW.Write(RankMaxLevel);
            }
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellSummon Summon = SpellCastContext.Summon;
            Summon.IsSummoning = true;
            Summon.MaxLevel = _ArrayMaxLevelByRank[Math.Clamp(SpellCastContext.CastRank, 1, _ArrayMaxLevelByRank.Length) - 1];
            Summon.ListTraitPath.AddRange(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            Summon.ListExcludedTraitPath.AddRange(_ExcludedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            SpellCastContext.LastingSpell.SummonsCreature = true;
            List<BestiaryEntry> ListCreature = new List<BestiaryEntry>();
            foreach (BestiaryEntry Creature in LifeSimCharacterParams.GetBestiaryEntries())
            {
                if (Summon.CanSummon(Creature))
                {
                    int Index = 0;
                    while (Index < ListCreature.Count && !IsStronger(Creature, ListCreature[Index]))
                    {
                        Index++;
                    }

                    ListCreature.Insert(Index, Creature);
                }
            }

            foreach (BestiaryEntry Creature in ListCreature)
            {
                SpellCastContext.ListCastChoice.Add(Creature.RelativePath);
            }

            return "Summon";
        }

        // A higher level first, then the name in order.
        private static bool IsStronger(BestiaryEntry First, BestiaryEntry Second)
        {
            if (First.Level != Second.Level)
            {
                return First.Level > Second.Level;
            }

            return string.CompareOrdinal(First.Name, Second.Name) < 0;
        }

        protected override BaseEffect DoCopy()
        {
            SpellSummonEffect NewEffect = new SpellSummonEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._ExcludedTraitPaths = _ExcludedTraitPaths;
            NewEffect._ArrayMaxLevelByRank = (int[])_ArrayMaxLevelByRank.Clone();
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSummonEffect CopyEffect = (SpellSummonEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
            _ExcludedTraitPaths = CopyEffect._ExcludedTraitPaths;
            _ArrayMaxLevelByRank = (int[])CopyEffect._ArrayMaxLevelByRank.Clone();
        }

        #region Properties

        [Category("Summon")]
        [Description("Traits the summoned creature must have one of, such as the Animal trait, separated by |.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Summon")]
        [Description("Traits the summoned creature must not have, such as the Uncommon and Rare traits, separated by |.")]
        [DefaultValue("")]
        public string ExcludedTraitPaths
        {
            get
            {
                return _ExcludedTraitPaths;
            }
            set
            {
                _ExcludedTraitPaths = value;
            }
        }

        [Category("Summon")]
        [Description("Highest level of the summoned creature for each spell rank, from rank 1.")]
        public int[] MaxLevelByRank
        {
            get
            {
                return _ArrayMaxLevelByRank;
            }
            set
            {
                _ArrayMaxLevelByRank = value;
            }
        }

        #endregion
    }
}
