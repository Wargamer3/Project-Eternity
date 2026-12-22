using System;
using System.IO;
using System.Globalization;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetTerritoryOwnedRequirement : SorcererStreetRequirement
    {
        public enum Targets { Self, Opponent, SpellUser }

        [Flags]
        public enum Elements
        {
            None = 0,
            Neutral = 1,
            Fire = 2,
            Water = 4,
            Earth = 8,
            Air = 16,
            Multi = 32,
            Morph = 64,
            All = Neutral | Fire | Water | Earth | Air | Multi | Morph
        }

        private Targets _Target;
        private Operators.LogicOperators _LogicOperator;
        private Elements _TerritoryElements;
        private string _TerritoryCount;

        public SorcererStreetTerritoryOwnedRequirement()
            : this(null)
        {
        }

        public SorcererStreetTerritoryOwnedRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Territory Owned", Params)
        {
            _Target = Targets.Self;
            _LogicOperator = Operators.LogicOperators.GreaterOrEqual;
            _TerritoryElements = Elements.All;
            _TerritoryCount = string.Empty;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_LogicOperator);
            BW.Write((byte)_TerritoryElements);
            BW.Write(_TerritoryCount);
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
            _TerritoryElements = (Elements)BR.ReadByte();
            _TerritoryCount = BR.ReadString();
        }

        public override bool CanActivatePassive()
        {
            List<string> ListTerrainType = Params.GlobalContext.TerrainHolder.ListTerrainType;
            int OwnedTerritories = 0;
            if (_Target == Targets.SpellUser)
            {
                foreach (TerrainSorcererStreet Territory in Params.GlobalContext.SpellContext.SpellUser.ListSummonedCreature)
                {
                    if ((_TerritoryElements & GetTerritoryElement(ListTerrainType[Territory.TerrainTypeIndex])) != Elements.None)
                    {
                        OwnedTerritories++;
                    }
                }
            }
            else
            {
                Team OwnerTeam = Params.GlobalContext.SelfCreature.OwnerTeam;
                if (_Target == Targets.Opponent)
                {
                    OwnerTeam = Params.GlobalContext.OpponentCreature.OwnerTeam;
                }

                foreach (KeyValuePair<byte, byte> TerritoryCountByTerrainType in OwnerTeam.DicCreatureCountByElementType)
                {
                    if ((_TerritoryElements & GetTerritoryElement(ListTerrainType[TerritoryCountByTerrainType.Key])) != Elements.None)
                    {
                        OwnedTerritories += TerritoryCountByTerrainType.Value;
                    }
                }
            }

            int RequiredTerritories = int.Parse(Params.ActiveParser.Evaluate(_TerritoryCount), CultureInfo.InvariantCulture);
            return Operators.CompareValue(_LogicOperator, OwnedTerritories, RequiredTerritories);
        }

        private static Elements GetTerritoryElement(string TerrainType)
        {
            switch (TerrainType)
            {
                case TerrainSorcererStreet.NeutralElement:
                    return Elements.Neutral;

                case TerrainSorcererStreet.FireElement:
                    return Elements.Fire;

                case TerrainSorcererStreet.WaterElement:
                    return Elements.Water;

                case TerrainSorcererStreet.EarthElement:
                    return Elements.Earth;

                case TerrainSorcererStreet.AirElement:
                    return Elements.Air;

                case TerrainSorcererStreet.MultiElement:
                    return Elements.Multi;

                case TerrainSorcererStreet.MorphElement:
                    return Elements.Morph;

                default:
                    return Elements.None;
            }
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetTerritoryOwnedRequirement NewRequirement = new SorcererStreetTerritoryOwnedRequirement(Params);

            NewRequirement._Target = _Target;
            NewRequirement._LogicOperator = _LogicOperator;
            NewRequirement._TerritoryElements = _TerritoryElements;
            NewRequirement._TerritoryCount = _TerritoryCount;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetTerritoryOwnedRequirement CopyRequirement = (SorcererStreetTerritoryOwnedRequirement)Copy;

            _Target = CopyRequirement._Target;
            _LogicOperator = CopyRequirement._LogicOperator;
            _TerritoryElements = CopyRequirement._TerritoryElements;
            _TerritoryCount = CopyRequirement._TerritoryCount;
        }

        #region Properties

        [Category("Effects")]
        [Description("Whose lands are counted: the team of the battle's Self or Opponent creature, or the spell user alone.")]
        [DefaultValue(Targets.Self)]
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

        [Category("Effects")]
        [Description("How the land count is compared to Territory Count.")]
        [DefaultValue(Operators.LogicOperators.GreaterOrEqual)]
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

        [Category("Effects")]
        [Description("Land types that are counted.")]
        [DefaultValue(Elements.All)]
        public Elements TerritoryElements
        {
            get
            {
                return _TerritoryElements;
            }
            set
            {
                _TerritoryElements = value;
            }
        }

        [Category("Effects")]
        [Description("Formula for the number of lands to compare against.")]
        [DefaultValue("")]
        public string TerritoryCount
        {
            get
            {
                return _TerritoryCount;
            }
            set
            {
                _TerritoryCount = value;
            }
        }

        #endregion
    }
}
