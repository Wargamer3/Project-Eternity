using System.IO;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A craft of the player's garage being customized, as the original's vehicle in FICustomizationGameInfo: the craft as it is shown, the craft as
    /// last accepted, which AcceptVehicleChanges keeps and RevertVehicleChanges goes back to, and the craft as last saved to its file, which
    /// IsShipDirty compares with and RevertAllVehicleChanges goes back to. Its front places its decal, as the original's SetDecalParameters does.
    /// </summary>
    public class RacingCraftEdit
    {
        private const string FrontCategory = "Front";

        public readonly string CraftFilePath;
        public readonly RacingVehicle Vehicle;
        public readonly RacingShipSelectClass CraftClass;
        private byte[] ArrayAcceptedCraft;
        private byte[] ArraySavedCraft;
        public RacingCraft Craft { get; private set; }

        public RacingCraftEdit(string CraftFilePath, RacingVehicle Vehicle, RacingShipSelectClass CraftClass)
        {
            this.CraftFilePath = CraftFilePath;
            this.Vehicle = Vehicle;
            this.CraftClass = CraftClass;

            ArraySavedCraft = File.ReadAllBytes(CraftFilePath);
            ArrayAcceptedCraft = ArraySavedCraft;
            Craft = new RacingCraft(ArraySavedCraft);
        }

        public void AcceptChanges()
        {
            ArrayAcceptedCraft = Craft.GetBytes();
        }

        public void RevertChanges()
        {
            Craft = new RacingCraft(ArrayAcceptedCraft);
        }

        public bool HasChangesToAccept()
        {
            return !AreSame(Craft.GetBytes(), ArrayAcceptedCraft);
        }

        /// <summary>
        /// The original's IsShipDirty: the accepted craft differs from its file.
        /// </summary>
        public bool HasChangesToSave()
        {
            return !AreSame(ArrayAcceptedCraft, ArraySavedCraft);
        }

        /// <summary>
        /// Writes the accepted craft to its file.
        /// </summary>
        public void SaveChanges()
        {
            Craft = new RacingCraft(ArrayAcceptedCraft);
            Craft.SaveFile(CraftFilePath);
            ArraySavedCraft = ArrayAcceptedCraft;
        }

        public void RevertAllChanges()
        {
            ArrayAcceptedCraft = ArraySavedCraft;
            Craft = new RacingCraft(ArraySavedCraft);
        }

        /// <summary>
        /// Puts the decal where the craft's front places it, after the front or the decal changes.
        /// </summary>
        public void PlaceDecal()
        {
            ShipStylePart CraftFront = Vehicle.GetStylePart(Craft.GetStylePartName(Vehicle, FrontCategory));
            Craft.Paint.DecalScaleU = CraftFront.DecalScaleU;
            Craft.Paint.DecalScaleV = CraftFront.DecalScaleV;
            Craft.Paint.DecalOffsetU = CraftFront.DecalOffsetU;
            Craft.Paint.DecalOffsetV = CraftFront.DecalOffsetV;
        }

        private static bool AreSame(byte[] ArrayFirst, byte[] ArraySecond)
        {
            if (ArrayFirst.Length != ArraySecond.Length)
            {
                return false;
            }

            for (int B = 0; B < ArrayFirst.Length; ++B)
            {
                if (ArrayFirst[B] != ArraySecond[B])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
