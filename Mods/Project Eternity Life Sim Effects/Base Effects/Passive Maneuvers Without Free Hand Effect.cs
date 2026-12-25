using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character disarms, grapples, shoves and trips without a free hand. For Refresh Passive Bonuses.
    public sealed class PassiveManeuversWithoutFreeHandEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Maneuvers Without Free Hand";

        private bool _NeedsMonasticWeapon = false;

        public PassiveManeuversWithoutFreeHandEffect()
            : base(Name, false)
        {
        }

        public PassiveManeuversWithoutFreeHandEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _NeedsMonasticWeapon = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_NeedsMonasticWeapon);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat ManeuverCombat = Params.BattleContext.Self.Combat;
            if (_NeedsMonasticWeapon)
            {
                ManeuverCombat.MonasticManeuversWithoutFreeHand = true;
            }
            else
            {
                ManeuverCombat.ManeuversWithoutFreeHand = true;
            }

            return "Maneuvers without a free hand";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveManeuversWithoutFreeHandEffect NewEffect = new PassiveManeuversWithoutFreeHandEffect(Params);
            NewEffect._NeedsMonasticWeapon = _NeedsMonasticWeapon;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveManeuversWithoutFreeHandEffect CopyEffect = (PassiveManeuversWithoutFreeHandEffect)Copy;
            _NeedsMonasticWeapon = CopyEffect._NeedsMonasticWeapon;
        }

        #region Properties

        [Category("Maneuvers")]
        [Description("True for a character that needs in its hands a melee weapon its abilities can use in place of an unarmed attack, as a monk its monastic weapon.")]
        [DefaultValue(false)]
        public bool NeedsMonasticWeapon
        {
            get
            {
                return _NeedsMonasticWeapon;
            }

            set
            {
                _NeedsMonasticWeapon = value;
            }
        }

        #endregion
    }
}
