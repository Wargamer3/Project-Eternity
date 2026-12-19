using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The look of a ship, as the vehicle file keeps it: the shapes its model is built from and the size of its engine flames.
    /// Every size is a share of the hull box, so the model always spans what collides. A new vehicle starts with a fuselage with a pointed nose and a canopy,
    /// a tail fin, and wings out to the hull's sides with an engine nacelle at each tip. The fuselage takes the decal.
    /// A ship can instead be drawn from model parts: one GLB per category (Body, Wings, Front...) from a part folder such as Racing/Ships/A Type,
    /// whose files are Racing/Ships/A Type/Wings/A_wings_12.glb. Its craft picks the parts. The shapes are then not drawn,
    /// and the engine flames come out of the parts' exhausts.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class ShipModelLayout
    {
        private float _NozzleRadius = 0.06f;
        private List<ShipPartLayout> _ListPart;
        private string _PartFolder = "";

        public ShipModelLayout()
        {
            _ListPart = new List<ShipPartLayout>();
            _ListPart.Add(new ShipPartLayout(ShipPartLayout.Shapes.Cylinder, ShipModelPart.Paints.Body, -0.06f, 0f, 0f, 0.36f, 0.16f, 0.38f, false, false, true));
            _ListPart.Add(new ShipPartLayout(ShipPartLayout.Shapes.Cone, ShipModelPart.Paints.Body, 0.4f, 0f, 0f, 0.1f, 0.16f, 0.38f, false, false, false));
            _ListPart.Add(new ShipPartLayout(ShipPartLayout.Shapes.Sphere, ShipModelPart.Paints.Canopy, 0.1f, 0f, 0.3f, 0.14f, 0.08f, 0.2f, false, false, false));
            _ListPart.Add(new ShipPartLayout(ShipPartLayout.Shapes.Box, ShipModelPart.Paints.Trim, -0.32f, 0f, 0.36f, 0.09f, 0.015f, 0.22f, false, false, false));
            _ListPart.Add(new ShipPartLayout(ShipPartLayout.Shapes.Box, ShipModelPart.Paints.Trim, -0.1f, 0.29f, -0.1f, 0.16f, 0.14f, 0.07f, true, false, false));
            _ListPart.Add(new ShipPartLayout(ShipPartLayout.Shapes.Cylinder, ShipModelPart.Paints.Nacelle, -0.18f, 0.42f, 0f, 0.24f, 0.08f, 0.3f, true, true, false));
        }

        public ShipModelLayout(BinaryReader BR)
        {
            _NozzleRadius = BR.ReadSingle();

            int PartCount = BR.ReadInt32();
            _ListPart = new List<ShipPartLayout>(PartCount);
            for (int P = 0; P < PartCount; ++P)
            {
                _ListPart.Add(new ShipPartLayout(BR));
            }

            _PartFolder = BR.ReadString();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_NozzleRadius);

            BW.Write(_ListPart.Count);
            foreach (ShipPartLayout ActivePart in _ListPart)
            {
                ActivePart.Save(BW);
            }

            BW.Write(_PartFolder);
        }

        /// <summary>
        /// The folder a part path starts with: Wings for Wings/A_wings_12.
        /// </summary>
        public static string GetPartCategory(string ModelPart)
        {
            int SeparatorIndex = ModelPart.IndexOf('/');
            if (SeparatorIndex < 0)
            {
                return "";
            }

            return ModelPart.Substring(0, SeparatorIndex);
        }

        #region Properties

        [Category("Model"),
        Description("Radius of the engine flames where they leave the nozzles, as a share of the hull's width."),
        DefaultValue(0.06f)]
        public float NozzleRadius
        {
            get
            {
                return _NozzleRadius;
            }
            set
            {
                _NozzleRadius = value;
            }
        }

        [Category("Model"),
        Description("The shapes the ship's model is built from, drawn in this order.")]
        public List<ShipPartLayout> ListPart
        {
            get
            {
                return _ListPart;
            }
            set
            {
                _ListPart = value;
            }
        }

        [Category("Model"),
        Description("Content folder of the ship's model parts, such as Racing/Ships/A Type, with a folder per category. Empty draws the shapes instead."),
        DefaultValue("")]
        public string PartFolder
        {
            get
            {
                return _PartFolder;
            }
            set
            {
                _PartFolder = value;
            }
        }

        #endregion
    }
}
