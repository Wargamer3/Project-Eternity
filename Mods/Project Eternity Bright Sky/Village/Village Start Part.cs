using System.ComponentModel;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part a village has from the start (FIX_EPARTS or INIT_EPARTS number, x, y, z, turn).
    /// </summary>
    public class VillageStartPart
    {
        private int _PartNumber;
        private float _X;
        private float _Y;
        private float _Z;
        private int _Turn;

        public VillageStartPart()
        {
            _PartNumber = VillagePart.Rock;
            _X = 0f;
            _Y = 0f;
            _Z = 0f;
            _Turn = 0;
        }

        public VillageStartPart(GridMapStatement ActiveStatement)
        {
            _PartNumber = ActiveStatement.GetInteger(0);
            _X = ActiveStatement.GetNumber(1);
            _Y = ActiveStatement.GetNumber(2);
            _Z = ActiveStatement.GetNumber(3);
            _Turn = ActiveStatement.GetInteger(4);
        }

        public Vector3 Position
        {
            get
            {
                return new Vector3(_X, _Y, _Z);
            }
        }

        #region Properties

        [Category("Start"),
        Description("The part. The village has to have it among those the party can place there.")]
        public int PartNumber
        {
            get
            {
                return _PartNumber;
            }
            set
            {
                _PartNumber = value;
            }
        }

        [Category("Start"),
        Description("Where it stands, from west to east. 0 is the middle of the village.")]
        public float X
        {
            get
            {
                return _X;
            }
            set
            {
                _X = value;
            }
        }

        [Category("Start"),
        Description("How high it stands.")]
        public float Y
        {
            get
            {
                return _Y;
            }
            set
            {
                _Y = value;
            }
        }

        [Category("Start"),
        Description("Where it stands, from north to south. 0 is the middle of the village.")]
        public float Z
        {
            get
            {
                return _Z;
            }
            set
            {
                _Z = value;
            }
        }

        [Category("Start"),
        Description("How it is turned, in steps of 15 degrees: 6 is a quarter turn.")]
        public int Turn
        {
            get
            {
                return _Turn;
            }
            set
            {
                _Turn = value;
            }
        }

        #endregion
    }
}
