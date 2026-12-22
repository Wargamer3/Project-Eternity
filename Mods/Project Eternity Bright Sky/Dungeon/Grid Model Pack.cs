using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The info.cfg of a Dark Cloud 2 .pcp model pack: the TYPE of each MDS it holds. TYPE 0 is drawn, 1 is the floor and wall collision
    /// characters meet (LoadCollisionFile), 2 the collision only the camera meets, 3 a
    /// character pack with motions of its own; DrawSub skips every odd type.
    /// </summary>
    public class GridModelPack
    {
        public const int TypeDrawn = 0;
        public const int TypeCollision = 1;
        public const int TypeCamera = 2;
        public const int TypeCharacter = 3;
        public const int NoType = -1;

        public readonly Dictionary<string, int> DicTypeByModelName;

        public GridModelPack()
        {
            DicTypeByModelName = new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase);
        }

        public static GridModelPack Parse(string Text)
        {
            GridModelPack NewPack = new GridModelPack();
            string ActiveModelName = string.Empty;

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(Text))
            {
                if (ActiveStatement.Tag == "MDS")
                {
                    ActiveModelName = ActiveStatement.GetText(0);
                    if (!NewPack.DicTypeByModelName.ContainsKey(ActiveModelName))
                    {
                        NewPack.DicTypeByModelName.Add(ActiveModelName, TypeDrawn);
                    }
                }
                else if (ActiveStatement.Tag == "TYPE" && ActiveModelName.Length > 0)
                {
                    NewPack.DicTypeByModelName[ActiveModelName] = ActiveStatement.GetInteger(0);
                }
                else if (ActiveStatement.Tag == "MDS_END")
                {
                    ActiveModelName = string.Empty;
                }
            }

            return NewPack;
        }

        public int GetModelType(string ModelName)
        {
            int Type;
            if (DicTypeByModelName.TryGetValue(ModelName, out Type))
            {
                return Type;
            }

            return NoType;
        }
    }
}
