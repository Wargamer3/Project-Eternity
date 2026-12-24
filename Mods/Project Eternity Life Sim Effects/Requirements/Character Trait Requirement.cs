using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character has one of the traits, as the instinct that shapes its rage, or when the user of the spell has one, as the one whose rage an ally shares.
    public sealed class CharacterTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";
        private bool _OnSpellUser = false;

        public CharacterTraitRequirement()
            : this(null)
        {
        }

        public CharacterTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _OnSpellUser = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_OnSpellUser);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter TraitBearer = Params.BattleContext.Self;
            if (_OnSpellUser)
            {
                TraitBearer = Params.SpellCastContext.LastingSpell.SpellUser;
            }

            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (TraitBearer.HasCreatureTrait(TraitPath) || TraitBearer.ActiveSpells.HasSharedTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterTraitRequirement NewRequirement = new CharacterTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            NewRequirement._OnSpellUser = _OnSpellUser;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterTraitRequirement CopyRequirement = (CharacterTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
            _OnSpellUser = CopyRequirement._OnSpellUser;
        }

        #region Properties

        [Category("Trait")]
        [Description("Paths of the traits under Life Sim/Traits, without the extension, separated by |. One of them is enough.")]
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

        [Category("Trait")]
        [Description("True for the traits of the user of the lasting spell instead of those of the character.")]
        [DefaultValue(false)]
        public bool OnSpellUser
        {
            get
            {
                return _OnSpellUser;
            }
            set
            {
                _OnSpellUser = value;
            }
        }

        #endregion
    }
}
