using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class MoveManualEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Move Manual";

        int _MaxDistance = 1;

        public MoveManualEffect()
            : base(Name, false)
        {
        }

        public MoveManualEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaxDistance = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaxDistance);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            TerrainSorcererStreet SourceTerritory = TargetSpellContext.Terrain;
            TerrainSorcererStreet DestinationTerritory = TargetSpellContext.SecondaryTerrain;
            SorcererStreetMap Map = Params.Map;

            if (SourceTerritory.DefendingCreature == null || SourceTerritory.PlayerOwner == null || (DestinationTerritory.PlayerOwner != null
                && DestinationTerritory.PlayerOwner.TeamIndex == SourceTerritory.PlayerOwner.TeamIndex))
            {
                return null;
            }

            foreach (TerrainSorcererStreet ActiveTerritory in Map.GetTerritoriesWithinCreatureMovementRange(SourceTerritory, 1, _MaxDistance))
            {
                if (ActiveTerritory == DestinationTerritory)
                {
                    MoveCreatureEffect.MoveCreature(Map, SourceTerritory, DestinationTerritory, TargetSpellContext.FollowUp);
                    return "Move selected creature";
                }
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            MoveManualEffect NewEffect = new MoveManualEffect(Params);

            NewEffect._MaxDistance = _MaxDistance;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            MoveManualEffect NewEffect = (MoveManualEffect)Copy;

            _MaxDistance = NewEffect._MaxDistance;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute("Maximum number of connected spaces the selected creature can move."),
        DefaultValueAttribute(1)]
        public int MaxDistance
        {
            get
            {
                return _MaxDistance;
            }
            set
            {
                _MaxDistance = value;
            }
        }

        #endregion
    }
}
