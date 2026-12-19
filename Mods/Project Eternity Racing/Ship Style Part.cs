using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A part a vehicle offers only for its look, such as a body, a front or a tail, as the original's style part profiles:
    /// its name and its model part. Its category is the model part's folder, and a craft picks one part of each category by name.
    /// A front also places the paint's decal, as the original's decal style part profiles: the decal's texture coordinates are the part's,
    /// scaled then offset (FIVehicle.SetDecalParameters, default.xex 0x82C5C0B8). Other parts keep a scale of 1 and an offset of 0.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class ShipStylePart
    {
        private string _Name = "";
        private string _ModelPart = "";
        private float _DecalScaleU = 1f;
        private float _DecalScaleV = 1f;
        private float _DecalOffsetU = 0f;
        private float _DecalOffsetV = 0f;

        public ShipStylePart()
        {
        }

        public ShipStylePart(string Name, string ModelPart)
        {
            _Name = Name;
            _ModelPart = ModelPart;
        }

        public ShipStylePart(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _ModelPart = BR.ReadString();
            _DecalScaleU = BR.ReadSingle();
            _DecalScaleV = BR.ReadSingle();
            _DecalOffsetU = BR.ReadSingle();
            _DecalOffsetV = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_ModelPart);
            BW.Write(_DecalScaleU);
            BW.Write(_DecalScaleV);
            BW.Write(_DecalOffsetU);
            BW.Write(_DecalOffsetV);
        }

        public string GetCategory()
        {
            return ShipModelLayout.GetPartCategory(_ModelPart);
        }

        #region Properties

        [Category("Part"),
        Description("The name the garage shows for this part."),
        DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("Part"),
        Description("The model part drawn for it, from the vehicle's part folder, as its category and file name without extension, such as Front/A_front_04."),
        DefaultValue("")]
        public string ModelPart
        {
            get
            {
                return _ModelPart;
            }
            set
            {
                _ModelPart = value;
            }
        }

        [Category("Decal"),
        Description("For a front, times the paint's decal fits around the part. Higher makes it narrower."),
        DefaultValue(1f)]
        public float DecalScaleU
        {
            get
            {
                return _DecalScaleU;
            }
            set
            {
                _DecalScaleU = value;
            }
        }

        [Category("Decal"),
        Description("For a front, times the paint's decal fits along the part. Higher makes it shorter."),
        DefaultValue(1f)]
        public float DecalScaleV
        {
            get
            {
                return _DecalScaleV;
            }
            set
            {
                _DecalScaleV = value;
            }
        }

        [Category("Decal"),
        Description("For a front, added to the decal's U after the scale."),
        DefaultValue(0f)]
        public float DecalOffsetU
        {
            get
            {
                return _DecalOffsetU;
            }
            set
            {
                _DecalOffsetU = value;
            }
        }

        [Category("Decal"),
        Description("For a front, added to the decal's V after the scale."),
        DefaultValue(0f)]
        public float DecalOffsetV
        {
            get
            {
                return _DecalOffsetV;
            }
            set
            {
                _DecalOffsetV = value;
            }
        }

        #endregion
    }
}
