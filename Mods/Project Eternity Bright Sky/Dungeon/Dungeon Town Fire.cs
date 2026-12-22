using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town part's fire (EnterPartsEffect, InitEditEffect, DrawEditEffect): a fire function of the part's scene.scn records, drawn by the
    /// dungeon torches' CFireOmni at its frame's place moved by the record's position, its size the record's first parameter. A three-layer
    /// fire (3) draws the flame and the glow, a two-layer one (5, 13) the glow, a one-layer one (12) the flame. It burns from its start to its
    /// end hour (CheckEditEffect), while its frame and every frame above it are shown (an object timer can hide them).
    /// </summary>
    public class DungeonTownFire
    {
        public readonly DungeonSceneFunction Function;
        public readonly PlacedPartModel PlacedModel;
        public readonly Vector3 Position;
        public readonly int Layers;
        public readonly DungeonFirePoint FirePoint;

        /// <summary>
        /// The frame's name and those of the frames above it, nearest first.
        /// </summary>
        public readonly List<string> ListFrameChainName;

        public DungeonTownFire(DungeonSceneFunction Function, PlacedPartModel PlacedModel, Vector3 Position, List<string> ListFrameChainName)
        {
            this.Function = Function;
            this.PlacedModel = PlacedModel;
            this.Position = Position;
            this.ListFrameChainName = ListFrameChainName;
            Layers = GetLayers(Function.Kind);
            FirePoint = new DungeonFirePoint(Position, Position, Layers, Function.Parameters.X);
        }

        /// <summary>
        /// DrawEditEffect's fire_kind for a function kind: 3 (flame and glow) for a three-layer fire, 1 (flame) for a one-layer one, 2 (glow)
        /// for a two-layer one; 0 for a function that is no fire.
        /// </summary>
        public static int GetLayers(int Kind)
        {
            if (Kind == DungeonSceneFunction.FireLargeKind)
            {
                return DungeonFirePoint.TorchLayers;
            }

            if (Kind == DungeonSceneFunction.FireSmallKind)
            {
                return DungeonFirePoint.FlameLayer;
            }

            if (Kind == DungeonSceneFunction.FireMediumKind || Kind == DungeonSceneFunction.FireDoubleKind)
            {
                return DungeonFirePoint.GlowLayer;
            }

            return 0;
        }

        /// <summary>
        /// Whether the record is a chimney's smoke, which burns by the same rules and has no fire of its own (DungeonTownPuffs).
        /// </summary>
        public static bool IsSmoke(DungeonSceneFunction Function)
        {
            return Function.Kind == DungeonSceneFunction.SmokeKind;
        }

        public static bool IsFire(DungeonSceneFunction Function)
        {
            return GetLayers(Function.Kind) != 0;
        }

        /// <summary>
        /// Whether the fire burns at the clock: in its hours, its frames all shown.
        /// </summary>
        public bool IsBurning(float Clock)
        {
            if (!Function.IsOn(Clock))
            {
                return false;
            }

            foreach (string FrameName in ListFrameChainName)
            {
                if (PlacedModel.IsObjectHidden(FrameName))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
