using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetTilesetPreset : TilesetPreset
    {
        public class SorcererStreetTilesetPresetInformation : TilesetPresetInformation
        {
            public SorcererStreetTilesetPresetInformation(string TilesetName, int TilesetWidth, int TilesetHeight, int TileSizeX, int TileSizeY, int TilesetIndex)
                : base(TilesetName, TilesetWidth, TilesetHeight, TileSizeX, TileSizeY, TilesetIndex)
            {
            }

            public SorcererStreetTilesetPresetInformation(BinaryReader BR, int TileSizeX, int TileSizeY, int TilesetIndex)
                : base(BR, TileSizeX, TileSizeY, TilesetIndex)
            {
            }

            public override Terrain CreateTerrain(int X, int Y, int TileSizeX, int TileSizeY)
            {
                return new TerrainSorcererStreet(X, Y, TileSizeX, TileSizeY, 0, 0, 0);
            }

            protected override Terrain ReadTerrain(BinaryReader BR, int X, int Y, int LayerIndex, int LayerDepth)
            {
                return new TerrainSorcererStreet(BR, X, Y, 0, 0, LayerIndex, 0, LayerDepth);
            }
        }

        public SorcererStreetTilesetPreset(string TilesetName, int TilesetWidth, int TilesetHeight, int TileSizeX, int TileSizeY, int TilesetIndex)
            :base (TilesetName, TilesetWidth, TilesetHeight, TileSizeX, TileSizeY, TilesetIndex)
        {
        }

        public SorcererStreetTilesetPreset(BinaryReader BR, int TileSizeX, int TileSizeY, int Index, bool LoadBackgroundPaths = true)
            : base(BR, TileSizeX, TileSizeY, Index, LoadBackgroundPaths)
        {
        }

        protected override TilesetPresetInformation CreateTerrain(string TilesetName, int TilesetWidth, int TilesetHeight, int TileSizeX, int TileSizeY, int TilesetIndex)
        {
            return new SorcererStreetTilesetPresetInformation(TilesetName, TilesetWidth, TilesetHeight, TileSizeX, TileSizeY, TilesetIndex);
        }

        protected override TilesetPresetInformation ReadTerrain(BinaryReader BR, int TileSizeX, int TileSizeY, int TilesetIndex)
        {
            return new SorcererStreetTilesetPresetInformation(BR, TileSizeX, TileSizeY, TilesetIndex);
        }

        public static SorcererStreetTilesetPreset FromFile(string FilePath, int TilesetIndex = 0)
        {
            FileStream FS = new FileStream(ProjectEternity.Core.ContentPaths.GetReadPath("Content/Sorcerer Street/Tilesets presets/" + FilePath + ".pet"), FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.Unicode);
            BR.BaseStream.Seek(0, SeekOrigin.Begin);

            int TileSizeX = BR.ReadInt32();
            int TileSizeY = BR.ReadInt32();

            SorcererStreetTilesetPreset NewTilesetPreset = new SorcererStreetTilesetPreset(BR, TileSizeX, TileSizeY, TilesetIndex);
            NewTilesetPreset.RelativePath = FilePath;

            BR.Close();
            FS.Close();

            return NewTilesetPreset;
        }
    }

    public class TerrainSorcererStreet : Terrain
    {
        public const string NotAssigned = "Not Assigned";
        public const string Castle = "Castle";
        public const string FireElement = "Fire";
        public const string WaterElement = "Water";
        public const string EarthElement = "Earth";
        public const string AirElement = "Air";
        public const string NeutralElement = "Neutral";
        public const string MorphElement = "Morph";
        public const string MultiElement = "Multi-Element";
        public const string EastTower = "East Tower";
        public const string WestTower = "West Tower";
        public const string SouthTower = "South Tower";
        public const string NorthTower = "North Tower";
        public const string Shrine = "Shrine";
        public const string LightShrine = "Light Shrine";
        public const string DarkShrine = "Dark Shrine";
        public const string Temple = "Temple";
        public const string FortuneTeller = "Fortune Teller";
        public const string Fountain = "Fountain";
        public const string CardShop = "Card Shop";
        public const string Warp = "Warp";
        public const string ForcedWarpCircle = "Forced Warp Circle";
        public const string Bridge = "Bridge";
        public const string MapChangeSwitch = "Map Change Switch";
        public const int DefaultBaseValue = 100;

        public CreatureCard DefendingCreature;
        public Player PlayerOwner;
        public Enchant Enchant;//Its effects run on the first player who stops here, then it ends.
        public int BaseValue;//80,100,120
        public int CurrentToll;
        public int CurrentValue;
        public float TollMultiplier;
        public int ValueModifier;
        public int LandLevel;

        public TerrainSorcererStreet(Terrain Other, Point Position, int LayerIndex)
            : base(Other, Position, LayerIndex)
        {
            TerrainTypeIndex = Other.TerrainTypeIndex;
            TollMultiplier = 1;
            BaseValue = DefaultBaseValue;
        }

        /// <summary>
        /// Used to create the empty array of the map.
        /// </summary>
        public TerrainSorcererStreet(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth)
        {
            TerrainTypeIndex = 0;
            TollMultiplier = 1;
            BaseValue = DefaultBaseValue;
            LandLevel = 1;
        }

        public TerrainSorcererStreet(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth)
        {
            this.TerrainTypeIndex = TerrainTypeIndex;
            TollMultiplier = 1;
            BaseValue = DefaultBaseValue;
            LandLevel = 1;
        }

        public TerrainSorcererStreet(BinaryReader BR, int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth)
        {
            TerrainTypeIndex = BR.ReadByte();
            Height = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(TerrainTypeIndex);
            BW.Write(Height);
        }

        public static bool IsCreatureLand(string Type)
        {
            return Type == NeutralElement || Type == FireElement || Type == WaterElement || Type == EarthElement || Type == AirElement || Type == MultiElement || Type == MorphElement;
        }

        public static string GetMorphLandElement(CreatureCard ArrivingCreature)
        {
            CreatureCard.ElementalAffinity[] ArrayCreatureAffinity = ArrivingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity;
            if (ArrayCreatureAffinity.Length > 1)
            {
                return MultiElement;
            }

            if (ArrayCreatureAffinity.Length == 1)
            {
                return ArrayCreatureAffinity[0].ToString();
            }

            return NeutralElement;
        }

        public bool CanBeInvadedBy(Player Invader)
        {
            return DefendingCreature != null && PlayerOwner.TeamIndex != Invader.TeamIndex && !Invader.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).InvasionLimit
                && !DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).InvasionProtection;
        }

        /// <summary>
        /// Whether spells cannot change the element of the land.
        /// </summary>
        public bool IsElementProtected(GlobalCreatureAbilities GlobalAbilities)
        {
            return GlobalAbilities.ProtectTerritoryElement
                || (DefendingCreature != null && DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).LandElementLock);
        }

        public void UpdateValue(int ChainLevel, CreatureCard Defender)
        {
            CurrentToll = CalculateToll(ChainLevel, LandLevel, Defender);
            CurrentValue = CalculateValue(ChainLevel);
        }

        public int CalculateToll(int ChainLevel, int Level, CreatureCard Defender)
        {
            return (int)(BaseValue / 5 * Math.Pow(2, Level - 1) * GetChainMultiplierInTenths(ChainLevel) / 10 * TollMultiplier * Defender.TollMultiplier) + ValueModifier;
        }

        public int CalculateValue(int ChainLevel)
        {
            return CalculateValue(ChainLevel, LandLevel);
        }

        public int CalculateValue(int ChainLevel, int Level)
        {
            return (int)(BaseValue * Math.Pow(2, Math.Max(1, Level) - 1) * GetChainMultiplierInTenths(ChainLevel) / 10);
        }

        private static int GetChainMultiplierInTenths(int ChainLevel)
        {
            if (ChainLevel >= 5)
            {
                return 22;
            }

            switch (ChainLevel)
            {
                case 4:
                    return 20;

                case 3:
                    return 18;

                case 2:
                    return 15;

                default:
                    return 10;
            }
        }

        public virtual TerrainSorcererStreet GetTransportDestination(SorcererStreetMap Map, int MovementRemaining, out float Direction)
        {
            Direction = ProjectEternity.Core.Units.UnitMapComponent.DirectionNone;
            return null;
        }

        public virtual void PreloadContent(SorcererStreetMap Map, List<string> ListAnimationPath)
        {
        }

        public virtual void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
        }

        protected static bool HasSpecialTerrainLimit(Player ActivePlayer)
        {
            return ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).SpecialTerrainLimit;
        }

        protected static void ShowSpecialTerrainLimit(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            ActionPanelSorcererStreet NextPanel = null;
            if (MovementRemaining <= 0)
            {
                NextPanel = new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false);
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSystemMessage(Map, ActivePlayerIndex, "Cannot be used due to\nan enchantment effect", NextPanel));
        }
    }
}
