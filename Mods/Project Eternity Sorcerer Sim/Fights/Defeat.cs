using System;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What happens to a sorcerer who falls in a fight: they wake up where they last slept, with less money and a tired companion. They never lose a card.
    /// </summary>
    public sealed class Defeat
    {
        // Where someone who never slept anywhere wakes up.
        private const string RestAreaName = "Rest";
        private const string StartAreaName = "Start";
        private const uint LostMoneyPercent = 10;
        private const float WakingLift = 2f;

        private readonly NavMapGameManager MapManager;
        private readonly PlayerOverseer FallenPlayer;
        private readonly Sorcerer FallenSorcerer;
        public readonly uint LostMoney;
        // Whether a creature that walks with them has to rest too.
        public readonly bool TiresCompanion;

        public Defeat(NavMapGameManager MapManager, PlayerOverseer FallenPlayer, Sorcerer FallenSorcerer)
        {
            this.MapManager = MapManager;
            this.FallenPlayer = FallenPlayer;
            this.FallenSorcerer = FallenSorcerer;
            LostMoney = FallenSorcerer.Money * LostMoneyPercent / 100u;
            TiresCompanion = FallenSorcerer.Companion != null && !FallenSorcerer.Companion.IsTired;
        }

        public void WakeUp()
        {
            PlayerCharacter Body = FallenSorcerer.Body;
            Body.Combat.Dead = false;
            Body.HealthRecovery.RecoverFully();
            while (Body.Orders.TopObjective() != null)
            {
                Body.Orders.PopTopObjective();
            }

            BringToRest(Body);
            if (TiresCompanion)
            {
                FallenSorcerer.TireCompanion();
            }

            FallenSorcerer.PayMoney(LostMoney);
            FallenPlayer.UpdateCharacterSave(true, false);
        }

        private void BringToRest(PlayerCharacter Body)
        {
            Vector3 WakingPoint = GetWakingPoint();
            Vector3 Ground;
            MapInfo RestChunk = ArenaGround.GetChunkAt(new Vector2(WakingPoint.X, WakingPoint.Y), out Ground);
            Ground.Z = Math.Max(Ground.Z, WakingPoint.Z) + WakingLift;
            MapManager.AwakeMap(RestChunk);
            RestChunk.Adopt(Body);
            Body.Movement.SetPosition(Ground);
        }

        // In the world.
        private Vector3 GetWakingPoint()
        {
            if (FallenSorcerer.RestPoint != Vector3.Zero)
            {
                return FallenSorcerer.RestPoint;
            }

            WorldArea RestArea = WorldStream.Slot.Logic.GetArea(RestAreaName);
            if (RestArea == null)
            {
                RestArea = WorldStream.Slot.Logic.GetArea(StartAreaName);
            }

            // The ground is paved there, above the land.
            Vector2 RestPlace = RestArea.GetCenter();
            BuildingZone RestLot = WorldStream.Lots.At(RestPlace.X, RestPlace.Y);
            if (RestLot == null)
            {
                return new Vector3(RestPlace, 0f);
            }

            return new Vector3(RestPlace, RestLot.Level);
        }
    }
}
