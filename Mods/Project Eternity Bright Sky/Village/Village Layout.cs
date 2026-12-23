using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a village's .cfg says beside its event boxes: the parts it always has (FIX_EPARTS), the ones it starts with (INIT_EPARTS), the pieces of its
    /// river (EDIT_RIVER) and its water (WATER_SURFACE, WATER_DRAW).
    /// </summary>
    public class VillageLayout
    {
        private const float FullColor = 128f;

        public readonly List<VillageStartPart> ListFixedPart;
        public readonly List<VillageStartPart> ListStartPart;

        /// <summary>
        /// The templates of the river's pieces by their numbers, the models that cut the ground over each and the water's model.
        /// </summary>
        public readonly Dictionary<int, string> DicRiverTemplate;
        public readonly Dictionary<int, string> DicRiverMask;
        public string WaterModelName;

        /// <summary>
        /// MASK_PARTS_NAME: the model that cuts the ground under a part of the village, empty when none does, and that part's number.
        /// </summary>
        public string PondMaskName;
        public int PondPartNumber;

        /// <summary>
        /// WATER_DRAW's height of the water.
        /// </summary>
        public float WaterHeight;

        /// <summary>
        /// WATER_VERTEX, WATER_PARAM and WATER_SHAKE.
        /// </summary>
        private GridMapStatement WaterGrid;
        private GridMapStatement WaterMotion;
        private GridMapStatement WaterShake;

        public VillageLayout(string Text)
        {
            ListFixedPart = new List<VillageStartPart>();
            ListStartPart = new List<VillageStartPart>();
            DicRiverTemplate = new Dictionary<int, string>();
            DicRiverMask = new Dictionary<int, string>();
            WaterModelName = string.Empty;
            PondMaskName = string.Empty;
            PondPartNumber = 0;
            WaterHeight = 0f;
            WaterGrid = null;
            WaterMotion = null;
            WaterShake = null;
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(Text))
            {
                switch (ActiveStatement.Tag)
                {
                    case "FIX_EPARTS":
                        ListFixedPart.Add(new VillageStartPart(ActiveStatement));
                        break;

                    case "INIT_EPARTS":
                        ListStartPart.Add(new VillageStartPart(ActiveStatement));
                        break;

                    case "RIVER_PARTS_NAME":
                        DicRiverTemplate[ActiveStatement.GetInteger(0)] = ActiveStatement.GetText(1);
                        DicRiverMask[ActiveStatement.GetInteger(0)] = ActiveStatement.GetText(2);
                        break;

                    case "WATER_PARTS_NAME":
                        WaterModelName = ActiveStatement.GetText(0);
                        break;

                    case "MASK_PARTS_NAME":
                        PondMaskName = ActiveStatement.GetText(1);
                        PondPartNumber = ActiveStatement.GetInteger(2);
                        break;

                    case "WATER_VERTEX":
                        WaterGrid = ActiveStatement;
                        break;

                    case "WATER_PARAM":
                        WaterMotion = ActiveStatement;
                        break;

                    case "WATER_SHAKE":
                        WaterShake = ActiveStatement;
                        break;

                    case "WATER_DRAW":
                        WaterHeight = ActiveStatement.GetNumber(3);
                        break;
                }
            }
        }

        public bool HasRiver
        {
            get
            {
                return DicRiverTemplate.Count > 0;
            }
        }

        /// <summary>
        /// The water's ripples, which leave the colours behind them as they are.
        /// </summary>
        public DungeonWaterSurfaceInfo CreateRipples()
        {
            Vector3 CornerA = new Vector3(WaterGrid.GetNumber(2), WaterGrid.GetNumber(3), WaterGrid.GetNumber(4));
            Vector3 CornerB = new Vector3(WaterGrid.GetNumber(5), WaterGrid.GetNumber(6), WaterGrid.GetNumber(7));
            Vector4 Motion = new Vector4(WaterMotion.GetNumber(0), WaterMotion.GetNumber(1), WaterMotion.GetNumber(2), WaterMotion.GetNumber(3));
            DungeonWaterSurfaceInfo Info = new DungeonWaterSurfaceInfo(string.Empty, WaterGrid.GetInteger(0), WaterGrid.GetInteger(1), CornerA, CornerB, Vector3.Zero,
                Motion, new Vector3(FullColor), new bool[3], DungeonWaterSurfaceInfo.NoPart);
            Info.AddRipple(WaterShake.GetInteger(0), WaterShake.GetInteger(1), WaterShake.GetNumber(2), 0f);
            return Info;
        }
    }
}
