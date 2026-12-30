using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for one of the maneuvers.
    public sealed class ManeuverIsNamedRequirement : LifeSimRequirement
    {
        private string _ManeuverNames = "Trip";

        public ManeuverIsNamedRequirement()
            : this(null)
        {
        }

        public ManeuverIsNamedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Maneuver Is Named", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ManeuverNames = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ManeuverNames);
        }

        public override bool CanActivatePassive()
        {
            return Array.IndexOf(_ManeuverNames.Split('|', StringSplitOptions.TrimEntries), Params.GestureContext.ManeuverName) >= 0;
        }

        public override BaseSkillRequirement Copy()
        {
            ManeuverIsNamedRequirement NewRequirement = new ManeuverIsNamedRequirement(Params);
            NewRequirement._ManeuverNames = _ManeuverNames;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ManeuverIsNamedRequirement CopyRequirement = (ManeuverIsNamedRequirement)Copy;
            _ManeuverNames = CopyRequirement._ManeuverNames;
        }

        #region Properties

        [Category("Maneuver")]
        [Description("Trip, Shove, Grapple, Disarm, Reposition, Feint or Escape, separated by |.")]
        [DefaultValue("Trip")]
        public string ManeuverNames
        {
            get
            {
                return _ManeuverNames;
            }
            set
            {
                _ManeuverNames = value;
            }
        }

        #endregion
    }
}
