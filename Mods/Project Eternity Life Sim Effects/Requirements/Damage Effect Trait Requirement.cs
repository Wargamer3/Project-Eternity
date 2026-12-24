using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to damage, valid when the attack or the spell that deals it has one of the traits, by name. A spell also has the trait of the tradition
    // it is cast from, and a Strike those of its weapon.
    public sealed class DamageEffectTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public DamageEffectTraitRequirement()
            : this(null)
        {
        }

        public DamageEffectTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Damage Effect Trait", Params)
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
            StrikeRoll DamageRoll = Params.BattleContext.Roll;
            if (DamageRoll == null)
            {
                return false;
            }

            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (SaveEffect.HasTraitName(DamageRoll.ListSpellTraitPath, TraitPath)
                    || (DamageRoll.Weapon != null && SaveEffect.HasTraitName(DamageRoll.Weapon.ListTraitsRelativePath, TraitPath)))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            DamageEffectTraitRequirement NewRequirement = new DamageEffectTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            DamageEffectTraitRequirement CopyRequirement = (DamageEffectTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Damage")]
        [Description("Paths of the traits, separated by |. The effect needs one of them.")]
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
