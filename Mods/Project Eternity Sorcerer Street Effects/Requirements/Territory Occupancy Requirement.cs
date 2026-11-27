using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TerritoryOccupancyRequirement : SorcererStreetRequirement
    {

        public enum Occupancies { Occupied, Vacant }

        private Occupancies _Occupancy = Occupancies.Occupied;

        public TerritoryOccupancyRequirement()
            : this(null)
        {
        }

        public TerritoryOccupancyRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Territory Occupancy", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Occupancy = (Occupancies)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Occupancy);
        }

        public override bool CanActivatePassive()
        {
            TerrainSorcererStreet TargetTerritory = Params.GlobalContext.ActiveTerrain;
            if (_Occupancy == Occupancies.Vacant)
            {
                return TargetTerritory.DefendingCreature == null && TargetTerritory.PlayerOwner == null;
            }
            return TargetTerritory.DefendingCreature != null;
        }

        public override BaseSkillRequirement Copy()
        {
            TerritoryOccupancyRequirement NewRequirement = new TerritoryOccupancyRequirement(Params);
            NewRequirement.CopyMembers(this);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TerritoryOccupancyRequirement CopyRequirement = (TerritoryOccupancyRequirement)Copy;
            _Occupancy = CopyRequirement._Occupancy;
        }

        #region Properties

        [Category("Requirement")]
        [Description("Require an occupied territory or vacant unowned creature land.")]
        [DefaultValue(Occupancies.Occupied)]
        public Occupancies Occupancy
        {
            get
            {
                return _Occupancy;
            }
            set
            {
                _Occupancy = value;
            }
        }

        #endregion
    }
}
