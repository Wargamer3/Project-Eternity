using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Whether a part may stand where the party holds it (EP_PLACE_INFO): what it would stand on, and whether the rocks, logs or grass the village starts
    /// with are in its way.
    /// </summary>
    public class VillagePlaceCheck
    {
        public bool IsAllowed;
        public bool IsWasteInWay;
        public readonly List<VillagePlacedPart> ListBase;

        public VillagePlaceCheck()
        {
            IsAllowed = false;
            IsWasteInWay = false;
            ListBase = new List<VillagePlacedPart>();
        }

        public void Clear()
        {
            IsAllowed = false;
            IsWasteInWay = false;
            ListBase.Clear();
        }
    }
}
