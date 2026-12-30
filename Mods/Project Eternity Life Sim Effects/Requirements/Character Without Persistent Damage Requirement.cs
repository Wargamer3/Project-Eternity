using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character suffers from no persistent damage of some types.
    public sealed class CharacterWithoutPersistentDamageRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "All";

        public CharacterWithoutPersistentDamageRequirement()
            : this(null)
        {
        }

        public CharacterWithoutPersistentDamageRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Without Persistent Damage", Params)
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
            foreach (DamagePacket SufferedDamage in Params.BattleContext.Self.Combat.Persistent)
            {
                if (_DamageTypes == "All" || ("|" + _DamageTypes + "|").Contains("|" + SufferedDamage.Type + "|"))
                {
                    return false;
                }
            }

            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWithoutPersistentDamageRequirement NewRequirement = new CharacterWithoutPersistentDamageRequirement(Params);
            NewRequirement._DamageTypes = _DamageTypes;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterWithoutPersistentDamageRequirement CopyRequirement = (CharacterWithoutPersistentDamageRequirement)Copy;
            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Character")]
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
