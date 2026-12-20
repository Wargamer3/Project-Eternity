using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user's companion of the class flies toward the creature the spell affects and, once beside it, rides on it while the spell lasts, as a witch's
    // familiar that grows wings to shelter an ally. The spell ends for a creature the companion can't reach, so its bonuses, such as cover, last only for one it rides on.
    // Added at the Spell Cast moment.
    public sealed class SpellCompanionShelterEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Companion Shelter";

        private string _CompanionClassPath = "";
        private int _FlightFeet = 30;

        public SpellCompanionShelterEffect()
            : base(Name, false)
        {
        }

        public SpellCompanionShelterEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CompanionClassPath = BR.ReadString();
            _FlightFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CompanionClassPath);
            BW.Write(_FlightFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ShelteringCompanionClassPath = _CompanionClassPath;
            Params.SpellCastContext.Outcome.ShelteringFlightFeet = _FlightFeet;

            return "Companion shelter";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCompanionShelterEffect NewEffect = new SpellCompanionShelterEffect(Params);

            NewEffect._CompanionClassPath = _CompanionClassPath;
            NewEffect._FlightFeet = _FlightFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCompanionShelterEffect CopyEffect = (SpellCompanionShelterEffect)Copy;

            _CompanionClassPath = CopyEffect._CompanionClassPath;
            _FlightFeet = CopyEffect._FlightFeet;
        }

        #region Properties

        [Category("Companion")]
        [Description("The class of the spell user's companion that flies to the creature, such as the familiar class.")]
        [DefaultValue("")]
        public string CompanionClassPath
        {
            get
            {
                return _CompanionClassPath;
            }
            set
            {
                _CompanionClassPath = value;
            }
        }

        [Category("Companion")]
        [Description("How far the companion flies toward the creature, in feet.")]
        [DefaultValue(30)]
        public int FlightFeet
        {
            get
            {
                return _FlightFeet;
            }
            set
            {
                _FlightFeet = value;
            }
        }

        #endregion
    }
}
