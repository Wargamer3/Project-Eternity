using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments once the damage is taken, valid when the effect that dealt it inflicts persistent damage of one of the types, as an attack that leaves a
    // bleeding wound.
    public sealed class TriggeringEffectInflictsPersistentRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "Bleed";

        public TriggeringEffectInflictsPersistentRequirement()
            : this(null)
        {
        }

        public TriggeringEffectInflictsPersistentRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Effect Inflicts Persistent", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
        }

        public override bool CanActivatePassive()
        {
            foreach (string InflictedType in Params.DamageContext.ListInflictedPersistentType)
            {
                if (DamageTypeGroups.CoversAny(_DamageTypes, InflictedType))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            TriggeringEffectInflictsPersistentRequirement NewRequirement = new TriggeringEffectInflictsPersistentRequirement(Params);

            NewRequirement._DamageTypes = _DamageTypes;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TriggeringEffectInflictsPersistentRequirement CopyRequirement = (TriggeringEffectInflictsPersistentRequirement)Copy;

            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Damage")]
        [Description("The persistent damage types, separated by |, such as Bleed.")]
        [DefaultValue("Bleed")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        #endregion
    }
}
