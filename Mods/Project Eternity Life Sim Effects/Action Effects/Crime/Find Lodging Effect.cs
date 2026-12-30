using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The character spends some hours to find someone of the town who takes it in for a day.
    /// </summary>
    public sealed class FindLodgingEffect : ActionEffect
    {
        public const string FindLodgingEffectName = "Find Lodging";

        private double _SearchHours = 8d;
        private double _StayHours = 24d;
        private string _NeededFeat = string.Empty;

        public FindLodgingEffect()
            : base(FindLodgingEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SearchHours);
            BW.Write(_StayHours);
            BW.Write(_NeededFeat);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            FindLodgingEffect LoadedEffect = new FindLodgingEffect();
            LoadedEffect._SearchHours = BR.ReadDouble();
            LoadedEffect._StayHours = BR.ReadDouble();
            LoadedEffect._NeededFeat = BR.ReadString();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Traveler = Params.Owner;
            return (_NeededFeat.Length == 0 || Traveler.HasFeat(_NeededFeat)) && Traveler.TimedActivity.CanBegin() && !Traveler.Lodging.HasHost() && TownLife.GetTownAround(Traveler) >= 0;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            Params.Owner.TimedActivity.Begin(new FindLodgingActivity(_SearchHours, _StayHours));
        }

        public override void ActivateAutomatedAction()
        {
        }

        #region Properties

        [Category("Lodging")]
        [Description("How many hours of the world it takes to find someone.")]
        [DefaultValue(8d)]
        public double SearchHours
        {
            get
            {
                return _SearchHours;
            }

            set
            {
                _SearchHours = value;
            }
        }

        [Category("Lodging")]
        [Description("How many hours the character is welcome.")]
        [DefaultValue(24d)]
        public double StayHours
        {
            get
            {
                return _StayHours;
            }

            set
            {
                _StayHours = value;
            }
        }

        [Category("Lodging")]
        [Description("The path of the feat the character must have, under Life Sim/Feats. Empty for an action everyone has.")]
        [DefaultValue("")]
        public string NeededFeat
        {
            get
            {
                return _NeededFeat;
            }

            set
            {
                _NeededFeat = value;
            }
        }

        #endregion
    }
}
