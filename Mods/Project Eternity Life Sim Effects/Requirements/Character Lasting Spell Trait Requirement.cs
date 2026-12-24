using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while a spell the character cast still lasts and has one of the traits, as a composition.
    public sealed class CharacterLastingSpellTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public CharacterLastingSpellTraitRequirement()
            : this(null)
        {
        }

        public CharacterLastingSpellTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Lasting Spell Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
        }

        public override bool CanActivatePassive()
        {
            foreach (ActiveSpell LastingSpell in Params.BattleContext.Self.ActiveSpells.GetCastSpells())
            {
                foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    if (LastingSpell.CastSpell.HasTrait(TraitPath))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterLastingSpellTraitRequirement NewRequirement = new CharacterLastingSpellTraitRequirement(Params);

            NewRequirement._TraitPaths = _TraitPaths;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterLastingSpellTraitRequirement CopyRequirement = (CharacterLastingSpellTraitRequirement)Copy;

            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Traits")]
        [Description("The trait paths under Life Sim/Traits, separated by |.")]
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

        #endregion
    }
}
