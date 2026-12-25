using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while a spell with one of the traits affects the other creature, as a polymorph effect.
    public sealed class OpponentAffectedByTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public OpponentAffectedByTraitRequirement()
            : this(null)
        {
        }

        public OpponentAffectedByTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Affected By Trait", Params)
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
            foreach (ActiveSpell AffectingSpell in Params.BattleContext.Opponent.ActiveSpells.GetAffectingSpells())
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
            OpponentAffectedByTraitRequirement NewRequirement = new OpponentAffectedByTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentAffectedByTraitRequirement CopyRequirement = (OpponentAffectedByTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Opponent")]
        [Description("Paths of the traits under Life Sim/Traits, separated by |.")]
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
