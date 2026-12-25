using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check the user of the spell makes is one of an Athletics maneuver, as a Grapple, with what helps or hinders that maneuver. Runs at the Spell Cast moment, after the
    // check is added.
    public sealed class SpellCheckManeuverEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Maneuver";

        private string _ManeuverName = "Grapple";
        private bool _IsAttack = false;
        private bool _MovesCreature = false;
        private int _SizeStep = 0;

        public SpellCheckManeuverEffect()
            : base(Name, false)
        {
        }

        public SpellCheckManeuverEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ManeuverName = BR.ReadString();
            _IsAttack = BR.ReadBoolean();
            _MovesCreature = BR.ReadBoolean();
            _SizeStep = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ManeuverName);
            BW.Write(_IsAttack);
            BW.Write(_MovesCreature);
            BW.Write(_SizeStep);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellUserCheck UserCheck = Params.SpellCastContext.Outcome.UserCheck;
            UserCheck.ManeuverName = _ManeuverName;
            UserCheck.IsAttack = _IsAttack;
            UserCheck.MovesCreature = _MovesCreature;
            UserCheck.SizeStep = _SizeStep;
            return _ManeuverName + " check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckManeuverEffect NewEffect = new SpellCheckManeuverEffect(Params);
            NewEffect._ManeuverName = _ManeuverName;
            NewEffect._IsAttack = _IsAttack;
            NewEffect._MovesCreature = _MovesCreature;
            NewEffect._SizeStep = _SizeStep;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckManeuverEffect CopyEffect = (SpellCheckManeuverEffect)Copy;
            _ManeuverName = CopyEffect._ManeuverName;
            _IsAttack = CopyEffect._IsAttack;
            _MovesCreature = CopyEffect._MovesCreature;
            _SizeStep = CopyEffect._SizeStep;
        }

        #region Properties

        [Category("Check")]
        [Description("The name of the maneuver: Disarm, Grapple, Shove, Trip or the name of the action.")]
        [DefaultValue("Grapple")]
        public string ManeuverName
        {
            get
            {
                return _ManeuverName;
            }
            set
            {
                _ManeuverName = value;
            }
        }

        [Category("Check")]
        [Description("The check has the multiple attack penalty, and counts for it.")]
        [DefaultValue(false)]
        public bool IsAttack
        {
            get
            {
                return _IsAttack;
            }
            set
            {
                _IsAttack = value;
            }
        }

        [Category("Check")]
        [Description("The maneuver takes the creature from where it stands, which some stances resist.")]
        [DefaultValue(false)]
        public bool MovesCreature
        {
            get
            {
                return _MovesCreature;
            }
            set
            {
                _MovesCreature = value;
            }
        }

        [Category("Check")]
        [Description("The circumstance penalty for each size the creature is larger than the user, up to two sizes, or the bonus for each size it is smaller. 0 for none.")]
        [DefaultValue(0)]
        public int SizeStep
        {
            get
            {
                return _SizeStep;
            }
            set
            {
                _SizeStep = value;
            }
        }

        #endregion
    }
}
