using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has between a minimum and a maximum of companions that fit every filter, such as a familiar, an animal companion that is Large or larger, a mature one, or one with a jaws attack.
    // An empty filter accepts every companion. A maximum of 0 with a minimum of 0 means the character has no such companion.
    public sealed class CompanionUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Companion";

        private string _CompanionNames = "";
        private string _ClassPaths = "";
        private string _AncestryPaths = "";
        private string _TraitPaths = "";
        private string _UnarmedAttackNames = "";
        private CharacterAncestry.CharacterSizes _MinimumSize = CharacterAncestry.CharacterSizes.Tiny;
        private int _MinimumCount = 1;
        private int _MaximumCount = -1;

        public CompanionUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            int CompanionCount = 0;
            foreach (CharacterCompanion OwnedCompanion in Params.Owner.Companions.ListCompanion)
            {
                if (IsCompanionAccepted(OwnedCompanion))
                {
                    ++CompanionCount;
                }
            }

            if (CompanionCount < _MinimumCount)
            {
                return false;
            }

            return _MaximumCount < 0 || CompanionCount <= _MaximumCount;
        }

        private bool IsCompanionAccepted(CharacterCompanion OwnedCompanion)
        {
            if (!IsListed(_CompanionNames, OwnedCompanion.CompanionName) || !IsListed(_ClassPaths, OwnedCompanion.ClassPath) || !IsListed(_AncestryPaths, OwnedCompanion.AncestryPath))
            {
                return false;
            }

            if (OwnedCompanion.Creature.CreatureSize.GetSize() < _MinimumSize || !HasListedUnarmedAttack(OwnedCompanion.Creature))
            {
                return false;
            }

            string[] ArrayTraitPath = _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (ArrayTraitPath.Length == 0)
            {
                return true;
            }

            foreach (string TraitPath in ArrayTraitPath)
            {
                if (OwnedCompanion.Creature.HasCreatureTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasListedUnarmedAttack(PlayerCharacter CompanionCreature)
        {
            if (_UnarmedAttackNames.Length == 0)
            {
                return true;
            }

            foreach (NaturalAttack OwnedAttack in CompanionCreature.ListNaturalAttack)
            {
                if (IsListed(_UnarmedAttackNames, OwnedAttack.AttackName))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsListed(string ListedValues, string Value)
        {
            string[] ArrayListedValue = ListedValues.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (ArrayListedValue.Length == 0)
            {
                return true;
            }

            foreach (string ListedValue in ArrayListedValue)
            {
                if (ListedValue == Value)
                {
                    return true;
                }
            }

            return false;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_CompanionNames);
            BW.Write(_ClassPaths);
            BW.Write(_AncestryPaths);
            BW.Write(_TraitPaths);
            BW.Write(_UnarmedAttackNames);
            BW.Write((byte)_MinimumSize);
            BW.Write(_MinimumCount);
            BW.Write(_MaximumCount);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new CompanionUnlockRequirementEvaluator
            {
                _CompanionNames = _CompanionNames,
                _ClassPaths = _ClassPaths,
                _AncestryPaths = _AncestryPaths,
                _TraitPaths = _TraitPaths,
                _UnarmedAttackNames = _UnarmedAttackNames,
                _MinimumSize = _MinimumSize,
                _MinimumCount = _MinimumCount,
                _MaximumCount = _MaximumCount,
            };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new CompanionUnlockRequirementEvaluator
            {
                _CompanionNames = BR.ReadString(),
                _ClassPaths = BR.ReadString(),
                _AncestryPaths = BR.ReadString(),
                _TraitPaths = BR.ReadString(),
                _UnarmedAttackNames = BR.ReadString(),
                _MinimumSize = (CharacterAncestry.CharacterSizes)BR.ReadByte(),
                _MinimumCount = BR.ReadInt32(),
                _MaximumCount = BR.ReadInt32(),
            };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Names of the accepted companions, as their Companion unlockables name them, separated by |, such as Animal Companion. Empty accepts every companion.")]
        [DefaultValue("")]
        public string CompanionNames
        {
            get
            {
                return _CompanionNames;
            }

            set
            {
                _CompanionNames = value;
            }
        }

        [Category("Requirement")]
        [Description("Paths of the companion classes accepted, relative to Life Sim/Classes, without the file extension, separated by |, such as Pathfinder 2e/Companions/Familiar. Empty accepts every class.")]
        [DefaultValue("")]
        public string ClassPaths
        {
            get
            {
                return _ClassPaths;
            }

            set
            {
                _ClassPaths = value;
            }
        }

        [Category("Requirement")]
        [Description("Accepted companion types: ancestry paths relative to Life Sim/Ancestries, without the file extension, separated by |, such as a horse. Empty accepts every type.")]
        [DefaultValue("")]
        public string AncestryPaths
        {
            get
            {
                return _AncestryPaths;
            }

            set
            {
                _AncestryPaths = value;
            }
        }

        [Category("Requirement")]
        [Description("The companion has at least one of these traits, such as Mature, Wings or a jaws attack: paths relative to Life Sim/Traits, without the file extension, separated by |. Empty accepts every companion.")]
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

        [Category("Requirement")]
        [Description("The companion has at least one unarmed attack of these kinds, such as Jaws or Claw, as its Unarmed Attack unlockables name them, separated by |. Empty accepts every companion.")]
        [DefaultValue("")]
        public string UnarmedAttackNames
        {
            get
            {
                return _UnarmedAttackNames;
            }

            set
            {
                _UnarmedAttackNames = value;
            }
        }

        [Category("Requirement")]
        [Description("Smallest accepted companion size.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Tiny)]
        public CharacterAncestry.CharacterSizes MinimumSize
        {
            get
            {
                return _MinimumSize;
            }

            set
            {
                _MinimumSize = value;
            }
        }

        [Category("Requirement")]
        [Description("Fewest accepted companions the character has, such as 2 for multiple animal companions.")]
        [DefaultValue(1)]
        public int MinimumCount
        {
            get
            {
                return _MinimumCount;
            }

            set
            {
                _MinimumCount = value;
            }
        }

        [Category("Requirement")]
        [Description("Most accepted companions the character has. -1 means no maximum; 0 with a minimum of 0 means the character has none.")]
        [DefaultValue(-1)]
        public int MaximumCount
        {
            get
            {
                return _MaximumCount;
            }

            set
            {
                _MaximumCount = value;
            }
        }

        #endregion
    }
}
