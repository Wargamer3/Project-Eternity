using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character needs no free hand for some maneuvers, as one that Trips with its tongue.
    public sealed class PassiveHandlessManeuversEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Handless Maneuvers";

        private string _Maneuvers = "Disarm|Reposition|Trip";

        public PassiveHandlessManeuversEffect()
            : base(Name, false)
        {
        }

        public PassiveHandlessManeuversEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Maneuvers = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Maneuvers);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (string ManeuverName in _Maneuvers.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.BattleContext.Self.Combat.ListHandlessManeuver.Add(ManeuverName);
            }

            return "Handless maneuvers";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveHandlessManeuversEffect NewEffect = new PassiveHandlessManeuversEffect(Params);
            NewEffect._Maneuvers = _Maneuvers;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveHandlessManeuversEffect CopyEffect = (PassiveHandlessManeuversEffect)Copy;
            _Maneuvers = CopyEffect._Maneuvers;
        }

        #region Properties

        [Category("Maneuver")]
        [Description("The maneuvers, separated by |: Disarm, Reposition, Shove or Trip.")]
        [DefaultValue("Disarm|Reposition|Trip")]
        public string Maneuvers
        {
            get
            {
                return _Maneuvers;
            }

            set
            {
                _Maneuvers = value;
            }
        }

        #endregion
    }
}
