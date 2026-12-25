using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character knows a spell that has every one of the traits, as a domain spell of fire.
    public sealed class CharacterKnowsSpellWithTraitsRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";
        private bool _Excluded = false;

        public CharacterKnowsSpellWithTraitsRequirement()
            : this(null)
        {
        }

        public CharacterKnowsSpellWithTraitsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Knows Spell With Traits", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            foreach (KnownSpell OwnedSpell in Params.BattleContext.Self.Spells.GetSpells())
            {
                if (HasEveryTrait(OwnedSpell.LearnedSpell))
                {
                    return !_Excluded;
                }
            }

            return _Excluded;
        }

        private bool HasEveryTrait(Spell LearnedSpell)
        {
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (!LearnedSpell.HasTrait(TraitPath))
                {
                    return false;
                }
            }

            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterKnowsSpellWithTraitsRequirement NewRequirement = new CharacterKnowsSpellWithTraitsRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterKnowsSpellWithTraitsRequirement CopyRequirement = (CharacterKnowsSpellWithTraitsRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the traits relative to Life Sim/Traits, separated by |. One spell must have all of them.")]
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
        [Description("Valid while the character knows no such spell instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }

            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
