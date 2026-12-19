using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The parts of a Dark Cloud 2 map file that a dungeon floor needs: its texture and model packs (IMG, PCP) and its PARTS templates with
    /// their event boxes (FUNC_EVENT_DATA).
    /// A floor's library map, such as map/d/d01/f01/d01f01.map, holds a template for every part the parts table names; the floor generator
    /// chooses which template each grid cell places. The first template of a name wins, as CMap::SearchParts finds it.
    /// </summary>
    public class GridMapScript
    {
        public readonly List<string> ListTexturePack;
        public readonly List<string> ListModelPack;
        public readonly Dictionary<string, GridMapTemplate> DicTemplateByName;

        /// <summary>
        /// DEF_FOOT: the step sounds of ground whose polygon gives none (map_info.def_foot).
        /// </summary>
        public int DefaultFootSound;

        public GridMapScript()
        {
            ListTexturePack = new List<string>();
            ListModelPack = new List<string>();
            DicTemplateByName = new Dictionary<string, GridMapTemplate>();
            DefaultFootSound = 0;
        }

        public static GridMapScript Parse(string Text)
        {
            GridMapScript NewScript = new GridMapScript();
            GridMapTemplate ActiveTemplate = null;
            GridMapPiece ActivePiece = null;
            GridMapEvent ActiveEvent = null;

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(Text))
            {
                switch (ActiveStatement.Tag)
                {
                    case "IMG":
                        NewScript.ListTexturePack.Add(ActiveStatement.GetText(0));
                        break;

                    case "PCP":
                        NewScript.ListModelPack.Add(ActiveStatement.GetText(0));
                        break;

                    case "DEF_FOOT":
                        NewScript.DefaultFootSound = ActiveStatement.GetInteger(0);
                        break;

                    case "PARTS":
                        ActiveTemplate = new GridMapTemplate(ActiveStatement.GetText(0));
                        if (!NewScript.DicTemplateByName.ContainsKey(ActiveTemplate.Name))
                        {
                            NewScript.DicTemplateByName.Add(ActiveTemplate.Name, ActiveTemplate);
                        }
                        break;

                    case "MOVE_FLAG":
                        if (ActiveTemplate != null)
                        {
                            ActiveTemplate.MoveFlag = ReadMoveFlag(ActiveStatement);
                        }
                        break;

                    case "PARTS_END":
                        ActiveTemplate = null;
                        break;

                    case "PIECE":
                        ActivePiece = new GridMapPiece(ActiveStatement.GetText(0), ActiveStatement.ListArgument.Count < 2 || ActiveStatement.GetNumber(1) != 0f);
                        if (ActiveTemplate != null)
                        {
                            ActiveTemplate.ListPiece.Add(ActivePiece);
                        }
                        break;

                    case "PIECE_NAME":
                        if (ActivePiece != null)
                        {
                            ActivePiece.Name = ActiveStatement.GetText(0);
                        }
                        break;

                    case "PIECE_POS":
                        if (ActivePiece != null)
                        {
                            ActivePiece.Position = ReadVector(ActiveStatement);
                        }
                        break;

                    case "PIECE_ROT":
                        if (ActivePiece != null)
                        {
                            ActivePiece.Rotation = ReadVector(ActiveStatement);
                        }
                        break;

                    case "PIECE_SCALE":
                        if (ActivePiece != null)
                        {
                            ActivePiece.Scale = ReadVector(ActiveStatement);
                        }
                        break;

                    case "PIECE_COL_TYPE":
                        if (ActivePiece != null)
                        {
                            ActivePiece.CollisionType = ActiveStatement.GetInteger(0);
                        }
                        break;

                    case "PIECE_TIME":
                        if (ActivePiece != null)
                        {
                            ActivePiece.StartHour = ActiveStatement.GetInteger(0);
                            ActivePiece.EndHour = ActiveStatement.GetInteger(1);
                        }
                        break;

                    case "PIECE_END":
                        ActivePiece = null;
                        break;

                    case "FUNC_DATA":
                        ActiveEvent = null;
                        break;

                    case "FUNC_EVENT_DATA":
                        ActiveEvent = new GridMapEvent(ActiveStatement.GetInteger(2));
                        break;

                    case "FUNC_POS":
                        if (ActiveEvent != null && ActiveStatement.ListArgument.Count >= 9)
                        {
                            ActiveEvent.Position = new Vector3(ActiveStatement.GetNumber(0), ActiveStatement.GetNumber(1), ActiveStatement.GetNumber(2));
                            ActiveEvent.Rotation = new Vector3(ActiveStatement.GetNumber(3), ActiveStatement.GetNumber(4), ActiveStatement.GetNumber(5));
                            ActiveEvent.Scale = new Vector3(ActiveStatement.GetNumber(6), ActiveStatement.GetNumber(7), ActiveStatement.GetNumber(8));
                        }
                        break;

                    case "FUNC_DATA_END":
                        if (ActiveEvent != null && ActiveTemplate != null)
                        {
                            ActiveTemplate.ListEvent.Add(ActiveEvent);
                        }

                        ActiveEvent = null;
                        break;
                }
            }

            return NewScript;
        }

        /// <summary>
        /// mapMOVE_FLAG: negative X, negative Z, positive X, positive Z, each a wall when not 0.
        /// </summary>
        private static int ReadMoveFlag(GridMapStatement ActiveStatement)
        {
            int[] ArrayWall = { GridMapTemplate.WallNegativeX, GridMapTemplate.WallNegativeZ, GridMapTemplate.WallPositiveX, GridMapTemplate.WallPositiveZ };
            int MoveFlag = 0;
            for (int W = 0; W < ArrayWall.Length && W < ActiveStatement.ListArgument.Count; ++W)
            {
                if (ActiveStatement.GetInteger(W) != 0)
                {
                    MoveFlag |= ArrayWall[W];
                }
            }

            return MoveFlag;
        }

        public GridMapTemplate GetTemplate(string Name)
        {
            GridMapTemplate FoundTemplate;
            if (DicTemplateByName.TryGetValue(Name, out FoundTemplate))
            {
                return FoundTemplate;
            }

            return null;
        }

        private static Vector3 ReadVector(GridMapStatement ActiveStatement)
        {
            return new Vector3(ActiveStatement.GetNumber(0), ActiveStatement.GetNumber(1), ActiveStatement.GetNumber(2));
        }
    }
}
