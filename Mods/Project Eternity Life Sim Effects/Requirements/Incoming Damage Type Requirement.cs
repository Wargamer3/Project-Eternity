using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Would Take Damage moment, valid when the effect would deal damage of one of the types, as fire, or of any type for All.
    public sealed class IncomingDamageTypeRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "All";

        public IncomingDamageTypeRequirement()
            : this(null)
        {
        }

        public IncomingDamageTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Incoming Damage Type", Params)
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
            foreach (KeyValuePair<string, int> IncomingDamage in Params.DamageContext.DicDamageByType)
            {
                if (IncomingDamage.Value > 0 && DamageTypeGroups.CoversAny(_DamageTypes, IncomingDamage.Key))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            IncomingDamageTypeRequirement NewRequirement = new IncomingDamageTypeRequirement(Params);

            NewRequirement._DamageTypes = _DamageTypes;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            IncomingDamageTypeRequirement CopyRequirement = (IncomingDamageTypeRequirement)Copy;

            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage types, separated by |, such as Fire, Acid|Cold|Electricity|Fire, Physical, Energy or All.")]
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
