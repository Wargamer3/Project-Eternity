using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetTerriotryLevelRequirement : SorcererStreetRequirement
    {

        public enum Targets { Self, Opponent, Secondary }

        private Targets _Target;
        private Operators.LogicOperators _LogicOperator;
        private string _TerritoryLevel;

        public SorcererStreetTerriotryLevelRequirement()
            : this(null)
        {
        }

        public SorcererStreetTerriotryLevelRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Territory Level", Params)
        {
            _Target = Targets.Self;
            _LogicOperator = Operators.LogicOperators.GreaterOrEqual;
            _TerritoryLevel = "0";
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_LogicOperator);
            BW.Write(_TerritoryLevel);
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
            _TerritoryLevel = BR.ReadString();
        }

        public override bool CanActivatePassive()
        {
            int TerritoryLevel = Params.GlobalContext.ActiveTerrain.LandLevel;
            if (_Target == Targets.Secondary)
            {
                TerritoryLevel = Params.GlobalSpellContext.SecondaryTerrain.LandLevel;
            }

            int RequiredTerritoryLevel = int.Parse(Params.ActiveParser.Evaluate(_TerritoryLevel), System.Globalization.CultureInfo.InvariantCulture);
            return Operators.CompareValue(LogicOperator, TerritoryLevel, RequiredTerritoryLevel);
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetTerriotryLevelRequirement NewRequirement = new SorcererStreetTerriotryLevelRequirement(Params);

            NewRequirement._Target = _Target;
            NewRequirement._LogicOperator = _LogicOperator;
            NewRequirement._TerritoryLevel = _TerritoryLevel;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetTerriotryLevelRequirement CopyRequirement = (SorcererStreetTerriotryLevelRequirement)Copy;

            _Target = CopyRequirement._Target;
            _LogicOperator = CopyRequirement._LogicOperator;
            _TerritoryLevel = CopyRequirement._TerritoryLevel;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute("Read the active territory level, or the second selected territory level."),
        DefaultValueAttribute(Targets.Self)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute("How the territory level is compared with the configured expression."),
        DefaultValueAttribute(Operators.LogicOperators.GreaterOrEqual)]
        public Operators.LogicOperators LogicOperator
        {
            get
            {
                return _LogicOperator;
            }
            set
            {
                _LogicOperator = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute("The required territory level or a formula such as targetplayer.highestterritorylevel."),
        DefaultValueAttribute("0")]
        public string TerritoryLevel
        {
            get
            {
                return _TerritoryLevel;
            }
            set
            {
                _TerritoryLevel = value;
            }
        }

        #endregion
    }
}
