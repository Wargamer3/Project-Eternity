using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the triggering attack targets, or the triggering effect damages, has one of the traits.
    public sealed class ThreatenedCreatureTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public ThreatenedCreatureTraitRequirement()
            : this(null)
        {
        }

        public ThreatenedCreatureTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Threatened Creature Trait", Params)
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
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.BattleContext.ThreatenedCreature.HasCreatureTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            ThreatenedCreatureTraitRequirement NewRequirement = new ThreatenedCreatureTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ThreatenedCreatureTraitRequirement CopyRequirement = (ThreatenedCreatureTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The traits, by their paths under Life Sim/Traits, separated by |.")]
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
