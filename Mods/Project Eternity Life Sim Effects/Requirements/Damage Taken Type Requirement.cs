using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Took Damage and Dealt Damage moments, valid when the creature took damage of one of the types after its resistances, as fire or piercing.
    public sealed class DamageTakenTypeRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "All";

        public DamageTakenTypeRequirement()
            : this(null)
        {
        }

        public DamageTakenTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Damage Taken Type", Params)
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
            foreach (KeyValuePair<string, int> TakenDamage in Params.DamageContext.DicDamageTakenByType)
            {
                if (TakenDamage.Value > 0 && DamageTypeGroups.CoversAny(_DamageTypes, TakenDamage.Key))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            DamageTakenTypeRequirement NewRequirement = new DamageTakenTypeRequirement(Params);

            NewRequirement._DamageTypes = _DamageTypes;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            DamageTakenTypeRequirement CopyRequirement = (DamageTakenTypeRequirement)Copy;

            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage types, separated by |, such as Acid|Cold|Electricity|Fire|Sonic, Physical, Energy, Bleed or All.")]
        [DefaultValue("All")]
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
