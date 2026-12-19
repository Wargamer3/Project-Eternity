using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lets the Athletics maneuvers of the character target larger creatures, as Titan Wrestler does.
    public sealed class PassiveAthleticsManeuverSizeLimitEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Athletics Maneuver Size Limit";

        private int _SizeLimit = 2;

        public PassiveAthleticsManeuverSizeLimitEffect()
            : base(Name, false)
        {
        }

        public PassiveAthleticsManeuverSizeLimitEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SizeLimit = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SizeLimit);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Combat.AthleticsManeuverSizeLimit = Math.Max(TraitOwner.Combat.AthleticsManeuverSizeLimit, _SizeLimit);

            return "Athletics maneuvers up to " + _SizeLimit + " sizes larger";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveAthleticsManeuverSizeLimitEffect NewEffect = new PassiveAthleticsManeuverSizeLimitEffect(Params);

            NewEffect._SizeLimit = _SizeLimit;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveAthleticsManeuverSizeLimitEffect CopyEffect = (PassiveAthleticsManeuverSizeLimitEffect)Copy;

            _SizeLimit = CopyEffect._SizeLimit;
        }

        #region Properties

        [Category("Athletics")]
        [Description("Number of sizes larger than the character a creature can be and still be targeted by its Athletics maneuvers.")]
        [DefaultValue(2)]
        public int SizeLimit
        {
            get
            {
                return _SizeLimit;
            }
            set
            {
                _SizeLimit = value;
            }
        }

        #endregion
    }
}
