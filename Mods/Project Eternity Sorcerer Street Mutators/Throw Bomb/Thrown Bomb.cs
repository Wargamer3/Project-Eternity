using System;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ThrownBomb
    {
        internal const int Damage = 20;
        internal const int BlastRadius = 1;
        internal const int FuseTurns = 2;
        internal const int ExplosionFrameCount = 12;
        private const double FlightDurationSeconds = 0.6;
        private readonly SorcererStreetMap Map;
        private readonly Vector3 StartPosition;
        public readonly TerrainSorcererStreet TargetTerritory;
        public readonly int ThrowerIndex;
        private double FlightSeconds;
        private int TurnsRemaining = FuseTurns;
        private double ExplosionSeconds;
        private Vector3 FlightPosition;
        internal int ExplosionFrame => Convert.ToInt32(Math.Floor(ExplosionSeconds * 24));
        public bool HasLanded { get; private set; }
        public bool HasExploded { get; private set; }

        public Vector3 Position
        {
            get
            {
                if (HasLanded)
                {
                    return GetLandingPosition(Map, TargetTerritory);
                }
                return FlightPosition;
            }
        }

        internal ThrownBomb(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet TargetTerritory)
        {
            this.Map = Map;
            this.TargetTerritory = TargetTerritory;
            ThrowerIndex = ActivePlayerIndex;
            StartPosition = Map.ListPlayer[ActivePlayerIndex].GamePiece.Position;
            FlightPosition = StartPosition;
        }

        public ThrownBomb(BinaryReader BR, SorcererStreetMap Map)
            : this(Map, BR.ReadInt32(), Map.GetTerrain(new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle())))
        {
            TurnsRemaining = BR.ReadInt32();
            HasLanded = BR.ReadBoolean();
        }

        public void Save(BinaryWriter BW)
        {
            Vector3 LandingPosition = GetLandingPosition(Map, TargetTerritory);
            BW.Write(ThrowerIndex);
            BW.Write(LandingPosition.X);
            BW.Write(LandingPosition.Y);
            BW.Write(LandingPosition.Z);
            BW.Write(TurnsRemaining);
            BW.Write(HasLanded);
        }

        internal static Vector3 GetLandingPosition(SorcererStreetMap Map, TerrainSorcererStreet TargetTerritory)
        {
            return TargetTerritory.WorldPosition + new Vector3(Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0);
        }

        internal static Vector3 GetFlightPosition(Vector3 StartPosition, Vector3 LandingPosition, float ArcHeight, float Progress)
        {
            Vector3 Position = Vector3.Lerp(StartPosition, LandingPosition, Progress);
            Position.Z += 4f * ArcHeight * Progress * (1f - Progress);
            return Position;
        }

        public void Update(GameTime gameTime)
        {
            if (HasExploded)
            {
                ExplosionSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                return;
            }
            if (HasLanded)
            {
                return;
            }
            FlightSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (FlightSeconds >= FlightDurationSeconds)
            {
                HasLanded = true;
                if (TargetTerritory.DefendingCreature != null)
                {
                    Explode();
                }
                return;
            }
            FlightPosition = GetFlightPosition(StartPosition, GetLandingPosition(Map, TargetTerritory), Map.TileSize.Y, Convert.ToSingle(FlightSeconds / FlightDurationSeconds));
        }

        internal void AdvanceFuse()
        {
            if (HasLanded && !HasExploded && --TurnsRemaining == 0)
            {
                Explode();
            }
        }

        internal void Explode()
        {
            if (HasExploded)
            {
                return;
            }
            HasExploded = true;
            int SpellDamage = DealDamageEffect.GetSpellDamage(Damage, Map.GetGlobalCreatureAbilities().SpellDamageReduction);
            Vector3 ImpactPosition = Position;

            for (int Y = -BlastRadius; Y <= BlastRadius; ++Y)
            {
                for (int X = -BlastRadius; X <= BlastRadius; ++X)
                {
                    Vector3 CellCenter = ImpactPosition + new Vector3(X * Map.TileSize.X, Y * Map.TileSize.Y, 0);
                    TerrainSorcererStreet AffectedTerritory = Map.GetTerrain(CellCenter);
                    if (AffectedTerritory == null || AffectedTerritory.LayerIndex != TargetTerritory.LayerIndex || AffectedTerritory.DefendingCreature == null)
                    {
                        continue;
                    }

                    Player CreatureOwner = AffectedTerritory.PlayerOwner;
                    BattleCreatureInfo TargetCreature = new BattleCreatureInfo(AffectedTerritory.DefendingCreature, CreatureOwner, Map.DicTeam[CreatureOwner.TeamIndex]);
                    Map.QueueCreatureHPChange(new SpellCreatureResult(AffectedTerritory));
                    TargetCreature.ReceiveDamage(SpellDamage);
                }
            }
        }
    }
}
