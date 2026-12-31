using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Those who fall from the islands of a floor in the open sky don't fall for long: the wind that bears the islands carries them back to where they last stood firm, hurt by the
    // way they fell.
    public sealed class SkyFall
    {
        const float CaughtDepth = 8f * PracticeMath.UnitsPerMeter;
        // One stands firm this far inside the rim, in meters, or this far from the side of a bridge, in cells, with the feet this close to the ground.
        const float FirmInside = 0.9f;
        const float FirmLane = 0.35f;
        const float FirmHeight = 0.4f * PracticeMath.UnitsPerMeter;

        readonly SkyLand Sky;
        // The first corner of the floor in the world.
        readonly Vector2 Origin;
        // In the world, the height last.
        readonly Dictionary<PlayerCharacter, Vector3> DicFootingByBody;

        public SkyFall(SkyLand Sky, Vector2 Origin)
        {
            this.Sky = Sky;
            this.Origin = Origin;
            DicFootingByBody = new Dictionary<PlayerCharacter, Vector3>();
        }

        public void Update(NavMapGameManager Manager, List<PlayerCharacter> ListBody)
        {
            foreach (PlayerCharacter Body in ListBody)
            {
                Vector3 WorldPoint = ArenaGround.GetWorldPosition(Body);
                Vector3 Footing;
                if (IsFirm(WorldPoint))
                {
                    DicFootingByBody[Body] = WorldPoint;
                }
                else if (DicFootingByBody.TryGetValue(Body, out Footing) && WorldPoint.Z < Footing.Z - CaughtDepth)
                {
                    CarryBack(Manager, Body, Footing);
                }
            }
        }

        bool IsFirm(Vector3 WorldPoint)
        {
            Vector2 FloorPoint = new Vector2(WorldPoint.X, WorldPoint.Y) - Origin;
            if (MathF.Abs(WorldPoint.Z - Sky.GetHeight(FloorPoint.X, FloorPoint.Y)) > FirmHeight)
            {
                return false;
            }

            if (Sky.GetInside(FloorPoint.X, FloorPoint.Y) >= FirmInside)
            {
                return true;
            }

            Vector2 Cell = FloorPoint / DungeonKit.CellSize;
            SkyBridge Bridge = Sky.Chain.GetBridge(Cell);
            return Bridge != null && Bridge.GetSideDistance(Cell) >= FirmLane;
        }

        static void CarryBack(NavMapGameManager Manager, PlayerCharacter Body, Vector3 Footing)
        {
            WorldTravel.StandAt(Manager, Body, Footing);
            Body.Logs.AddLog("Fell off the island. The wind carried " + Body.Name + " back.");
            if (Body.CurrentHP <= 0)
            {
                return;
            }

            float FallFeet = CaughtDepth / PracticeMath.ToUnits(1f);
            if (Body.Combat.CombatEncounter != null)
            {
                Body.Combat.Fall.Reset(Body, Footing.Z);
                CombatFallRule.Active.ApplyLanding(Body, FallFeet, 0f, 0f, 0f, null, ConditionRules.GetFallArrest(Body));
            }
            else
            {
                // Outside a fight, nobody dies of it.
                Body.CurrentHP = Math.Max(1, Body.CurrentHP - Convert.ToInt32(MathF.Floor(FallFeet * 0.5f)));
            }
        }
    }
}
