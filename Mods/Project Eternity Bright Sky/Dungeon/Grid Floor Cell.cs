namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One cell of a Dark Cloud 2 floor grid: the part index it places (-1 empty), its attribute, its kind and open sides as the generator built
    /// them, the side a corridor enters a room cell from, and the room it belongs to (-1 for corridors).
    /// </summary>
    public class GridFloorCell
    {
        public const int NoPart = -1;
        public const int NoRoom = -1;

        public int Part;
        public int Attribute;
        public int Kind;
        public int Link;
        public int Entrance;
        public int Room;

        public bool IsEmpty
        {
            get
            {
                return Kind == 0;
            }
        }

        public bool IsCorridor
        {
            get
            {
                return Kind == GridPartsInfo.KindCorridor;
            }
        }

        public bool IsRoom
        {
            get
            {
                return Room != NoRoom;
            }
        }

        public GridFloorCell()
        {
            Clear();
        }

        public void Clear()
        {
            Part = NoPart;
            Attribute = 0;
            Kind = 0;
            Link = 0;
            Entrance = 0;
            Room = NoRoom;
        }
    }
}
