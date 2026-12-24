using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while a spell or an action with one of the traits affects the character, whoever cast it, as a polymorph effect.
    public sealed class CharacterAffectedByTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public CharacterAffectedByTraitRequirement()
            : this(null)
        {
        }

        public CharacterAffectedByTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Affected By Trait", Params)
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
            foreach (ActiveSpell AffectingSpell in Params.BattleContext.Self.ActiveSpells.GetAffectingSpells())
            {
                foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    if (AffectingSpell.CastSpell.HasTrait(TraitPath))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterAffectedByTraitRequirement NewRequirement = new CharacterAffectedByTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterAffectedByTraitRequirement CopyRequirement = (CharacterAffectedByTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Requirement")]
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
