using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One ship of a vehicle type, as the original's vehicle profiles: the vehicle it is, the style part it picks in each category,
    /// its wings, engine, hull and brakes, each by name among the parts the vehicle offers, and its paint.
    /// The game's crafts are in Content/Racing/Crafts, and the crafts the player builds in the garage are in User data/Profiles/Racing/Crafts.
    /// </summary>
    public class RacingCraft
    {
        public const string ContentCraftsFolder = "Content/Racing/Crafts/";
        public const string PlayerCraftsFolder = "User data/Profiles/Racing/Crafts/";
        public const string CraftExtension = ".perc";

        private string _VehiclePath = "";
        private List<string> _ListStylePartName;
        private string _WingName = "";
        private string _EngineName = "";
        private string _HullName = "";
        private string _BrakeName = "";
        private ShipPaint _Paint;

        public RacingCraft()
        {
            _ListStylePartName = new List<string>();
            _Paint = new ShipPaint();
        }

        /// <summary>
        /// A craft of the vehicle with the first part it offers in each category.
        /// </summary>
        public RacingCraft(string VehiclePath, RacingVehicle Vehicle)
            : this()
        {
            _VehiclePath = VehiclePath;
            foreach (string Category in Vehicle.GetListStyleCategory())
            {
                _ListStylePartName.Add(Vehicle.GetListStylePart(Category)[0].Name);
            }

            _WingName = Vehicle.ListWing[0].Name;
            _EngineName = Vehicle.ListEngine[0].Name;
            _HullName = Vehicle.ListHull[0].Name;
            _BrakeName = Vehicle.ListBrake[0].Name;
        }

        public RacingCraft(string CraftFilePath)
            : this(File.ReadAllBytes(CraftFilePath))
        {
        }

        /// <summary>
        /// The craft as GetBytes and its file keep it.
        /// </summary>
        public RacingCraft(byte[] ArrayCraftByte)
        {
            MemoryStream MS = new MemoryStream(ArrayCraftByte);
            BinaryReader BR = new BinaryReader(MS, Encoding.UTF8);

            _VehiclePath = BR.ReadString();
            int StylePartCount = BR.ReadInt32();
            _ListStylePartName = new List<string>(StylePartCount);
            for (int S = 0; S < StylePartCount; ++S)
            {
                _ListStylePartName.Add(BR.ReadString());
            }

            _WingName = BR.ReadString();
            _EngineName = BR.ReadString();
            _HullName = BR.ReadString();
            _BrakeName = BR.ReadString();
            _Paint = new ShipPaint(BR);

            BR.Close();
            MS.Close();
        }

        /// <summary>
        /// CraftPath is relative to Content/Racing/Crafts, without the extension.
        /// </summary>
        public static string GetContentCraftFilePath(string CraftPath)
        {
            return ContentCraftsFolder + CraftPath + CraftExtension;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_VehiclePath);
            BW.Write(_ListStylePartName.Count);
            foreach (string SavedStylePartName in _ListStylePartName)
            {
                BW.Write(SavedStylePartName);
            }

            BW.Write(_WingName);
            BW.Write(_EngineName);
            BW.Write(_HullName);
            BW.Write(_BrakeName);
            _Paint.Save(BW);
        }

        /// <summary>
        /// The craft as its file keeps it.
        /// </summary>
        public byte[] GetBytes()
        {
            MemoryStream MS = new MemoryStream();
            BinaryWriter BW = new BinaryWriter(MS, Encoding.UTF8);
            Save(BW);
            BW.Close();
            return MS.ToArray();
        }

        /// <summary>
        /// Writes the craft to the file, making its folder when it is missing.
        /// </summary>
        public void SaveFile(string CraftFilePath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CraftFilePath));
            FileStream FS = new FileStream(CraftFilePath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            Save(BW);

            BW.Close();
            FS.Close();
        }

        /// <summary>
        /// The model parts drawn for the craft from the vehicle's part folder: its style parts, then its wings when they have a model.
        /// </summary>
        public List<string> GetListModelPart(RacingVehicle Vehicle)
        {
            List<string> ListModelPart = new List<string>();
            foreach (string StylePartName in _ListStylePartName)
            {
                ListModelPart.Add(Vehicle.GetStylePart(StylePartName).ModelPart);
            }

            string WingModelPart = Vehicle.GetWing(_WingName).ModelPart;
            if (WingModelPart.Length > 0)
            {
                ListModelPart.Add(WingModelPart);
            }

            return ListModelPart;
        }

        /// <summary>
        /// The name of the craft's style part in the category, or an empty string when it has none.
        /// </summary>
        public string GetStylePartName(RacingVehicle Vehicle, string Category)
        {
            foreach (string StylePartName in _ListStylePartName)
            {
                if (Vehicle.GetStylePart(StylePartName).GetCategory() == Category)
                {
                    return StylePartName;
                }
            }

            return "";
        }

        /// <summary>
        /// Puts the style part in place of the craft's part of its category.
        /// </summary>
        public void SetStylePart(RacingVehicle Vehicle, ShipStylePart ChosenStylePart)
        {
            string Category = ChosenStylePart.GetCategory();
            for (int S = 0; S < _ListStylePartName.Count; ++S)
            {
                if (Vehicle.GetStylePart(_ListStylePartName[S]).GetCategory() == Category)
                {
                    _ListStylePartName[S] = ChosenStylePart.Name;
                    return;
                }
            }

            _ListStylePartName.Add(ChosenStylePart.Name);
        }

        #region Properties

        [Category("Craft"),
        Description("The craft's vehicle type, relative to Content/Racing/Vehicles, without the extension, such as A Type."),
        DefaultValue("")]
        public string VehiclePath
        {
            get
            {
                return _VehiclePath;
            }
            set
            {
                _VehiclePath = value;
            }
        }

        [Category("Parts"),
        Description("The names of the style parts the craft picks among those its vehicle offers, one per category.")]
        public List<string> ListStylePartName
        {
            get
            {
                return _ListStylePartName;
            }
            set
            {
                _ListStylePartName = value;
            }
        }

        [Category("Parts"),
        Description("The name of the wings the craft picks among those its vehicle offers."),
        DefaultValue("")]
        public string WingName
        {
            get
            {
                return _WingName;
            }
            set
            {
                _WingName = value;
            }
        }

        [Category("Parts"),
        Description("The name of the engine the craft picks among those its vehicle offers."),
        DefaultValue("")]
        public string EngineName
        {
            get
            {
                return _EngineName;
            }
            set
            {
                _EngineName = value;
            }
        }

        [Category("Parts"),
        Description("The name of the hull the craft picks among those its vehicle offers."),
        DefaultValue("")]
        public string HullName
        {
            get
            {
                return _HullName;
            }
            set
            {
                _HullName = value;
            }
        }

        [Category("Parts"),
        Description("The name of the brakes the craft picks among those its vehicle offers."),
        DefaultValue("")]
        public string BrakeName
        {
            get
            {
                return _BrakeName;
            }
            set
            {
                _BrakeName = value;
            }
        }

        [Category("Paint"),
        Description("Base color of the body and the decal over the decal parts.")]
        public ShipPaint Paint
        {
            get
            {
                return _Paint;
            }
            set
            {
                _Paint = value;
            }
        }

        #endregion
    }
}
