using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PlayerTerritoryCountRequirement : SorcererStreetRequirement
    {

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

        private Elements _TerritoryElements = Elements.All;
        private int _MinimumCount;

        public PlayerTerritoryCountRequirement()
            : this(null)
        {
        }

        public PlayerTerritoryCountRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Player Territory Count", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            TerritoryElements = (Elements)BR.ReadByte();
            MinimumCount = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)TerritoryElements);
            BW.Write(MinimumCount);
        }

        public override bool CanActivatePassive()
        {
            if (MinimumCount == 0)
            {
                return true;
            }

            Player SpellUser = Params.GlobalContext.SpellContext.SpellUser;
            List<string> ListTerrainType = Params.Map.TerrainHolder.ListTerrainType;
            int MatchingTerritoryCount = 0;
            foreach (TerrainSorcererStreet Territory in SpellUser.ListSummonedCreature)
            {
                string TerrainType = ListTerrainType[Territory.TerrainTypeIndex];
                if ((TerritoryElements & GetTerritoryElement(TerrainType)) != Elements.None)
                {
                    MatchingTerritoryCount++;
                    if (MatchingTerritoryCount == MinimumCount)
                    {
                        return true;
                    }
                }
            }

            return false;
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
            PlayerTerritoryCountRequirement NewRequirement = new PlayerTerritoryCountRequirement(Params);
            NewRequirement.TerritoryElements = TerritoryElements;
            NewRequirement.MinimumCount = MinimumCount;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            PlayerTerritoryCountRequirement CopyRequirement = (PlayerTerritoryCountRequirement)Copy;
            TerritoryElements = CopyRequirement.TerritoryElements;
            MinimumCount = CopyRequirement.MinimumCount;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The territory elements included in the player's count.")]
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

        [Category("Requirement")]
        [Description("The minimum number of territories the player must own.")]
        [DefaultValue(0)]
        public int MinimumCount
        {
            get
            {
                return _MinimumCount;
            }
            set
            {
                _MinimumCount = value;
            }
        }

        #endregion
    }
}
