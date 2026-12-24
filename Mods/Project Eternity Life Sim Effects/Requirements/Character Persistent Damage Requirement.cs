using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character takes persistent damage of one of the types, as one that burns.
    public sealed class CharacterPersistentDamageRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "All";

        public CharacterPersistentDamageRequirement()
            : this(null)
        {
        }

        public CharacterPersistentDamageRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Persistent Damage", Params)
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
            foreach (DamagePacket PersistentDamage in Params.BattleContext.Self.Combat.Persistent)
            {
                if (DamageTypeGroups.CoversAny(_DamageTypes, PersistentDamage.Type))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterPersistentDamageRequirement NewRequirement = new CharacterPersistentDamageRequirement(Params);
            NewRequirement._DamageTypes = _DamageTypes;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterPersistentDamageRequirement CopyRequirement = (CharacterPersistentDamageRequirement)Copy;
            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Damage")]
        [Description("The types of damage, separated by |, or All.")]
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
