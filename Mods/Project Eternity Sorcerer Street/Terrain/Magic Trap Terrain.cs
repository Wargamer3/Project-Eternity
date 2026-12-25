using System;
using System.IO;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Takes magic from the players who come with a high roll and gives everything back to the first one who comes with a low roll.
    /// </summary>
    public sealed class MagicTrapTerrain : TerrainSorcererStreet
    {
        private const int LowestLosingRoll = 6;
        private const int HighestWinningRoll = 3;
        private const int LossPercent = 20;
        private const int MaximumPooledMagic = 9999;
        private const string LossSoundPath = "SFX/Sorcerer Street/Terrain/Magic Trap Loss.wav";
        private const string GainSoundPath = "SFX/Sorcerer Street/Terrain/Magic Trap Gain.wav";

        public int PooledMagic;

        public MagicTrapTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(X, Y, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
        }

        public override void SaveMatchState(BinaryWriter BW)
        {
            BW.Write(PooledMagic);
        }

        public override void LoadMatchState(BinaryReader BR)
        {
            PooledMagic = BR.ReadInt32();
        }

        public int GetGoldChange(int Gold, int Roll)
        {
            if (Roll >= LowestLosingRoll)
            {
                return -Math.Max(0, Gold) * LossPercent / 100;
            }

            if (Roll >= 0 && Roll <= HighestWinningRoll)
            {
                return PooledMagic;
            }

            return 0;
        }

        public override string GetStateText(SorcererStreetMap Map)
        {
            return PooledMagic + "G";
        }

        public override long GetArrivalValueForAI(Player Visitor, int Roll)
        {
            return GetGoldChange(Visitor.Gold, Roll);
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            Player ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            ActionPanelSorcererStreet NextPanel = null;
            if (MovementRemaining <= 0)
            {
                SorcererStreetAudio.PlayLandStop(Map, ActivePlayer, this, MovementRemaining, false);
                NextPanel = new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false);
            }

            int GoldChange = GetGoldChange(ActivePlayer.Gold, ActivePlayer.TurnRoll);
            if (GoldChange != 0)
            {
                PooledMagic = Math.Min(MaximumPooledMagic, PooledMagic - GoldChange);
                ActivePlayer.Gold += GoldChange;
                Map.UpdateTotalMagic();
                string ChangeText = " gained " + GoldChange + "G.";
                string ChangeSoundPath = GainSoundPath;
                if (GoldChange < 0)
                {
                    ChangeText = " lost " + -GoldChange + "G.";
                    ChangeSoundPath = LossSoundPath;
                }

                SorcererStreetAudio.PlayBoardSound(Map, ChangeSoundPath);

                NextPanel = new ActionPanelSystemMessage(Map, ActivePlayerIndex, "Magic Trap\n" + ActivePlayer.Name + ChangeText, NextPanel);
            }

            if (NextPanel != null)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(NextPanel);
            }
        }
    }
}
