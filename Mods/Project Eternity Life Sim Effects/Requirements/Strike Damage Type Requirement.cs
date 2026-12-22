using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike deals damage of one of the types, its weapon's or one of its packets', as a Strike that deals physical damage.
    public sealed class StrikeDamageTypeRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "Physical";

        public StrikeDamageTypeRequirement()
            : this(null)
        {
        }

        public StrikeDamageTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Damage Type", Params)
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
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (Roll.Weapon != null && DamageTypeGroups.CoversAny(_DamageTypes, Roll.Weapon.DamageType))
            {
                return true;
            }

            foreach (DamagePacket StrikePacket in Roll.Packets)
            {
                if (DamageTypeGroups.CoversAny(_DamageTypes, StrikePacket.Type))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeDamageTypeRequirement NewRequirement = new StrikeDamageTypeRequirement(Params);

            NewRequirement._DamageTypes = _DamageTypes;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeDamageTypeRequirement CopyRequirement = (StrikeDamageTypeRequirement)Copy;

            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Strike")]
        [Description("The damage types, separated by |, such as Physical, Fire or All.")]
        [DefaultValue("Physical")]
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
