using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The two roads a path switch chooses from. Its other road always stays open.
    /// </summary>
    public class PathSwitchExits
    {
        public enum Exits : byte { Down, Right, Up, Left }

        public readonly int X;
        public readonly int Y;
        private Exits _FirstExit;
        private Exits _SecondExit;

        public PathSwitchExits(int X, int Y)
        {
            this.X = X;
            this.Y = Y;
            _FirstExit = Exits.Up;
            _SecondExit = Exits.Down;
        }

        public PathSwitchExits(int X, int Y, BinaryReader BR)
        {
            this.X = X;
            this.Y = Y;
            _FirstExit = (Exits)BR.ReadByte();
            _SecondExit = (Exits)BR.ReadByte();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_FirstExit));
            BW.Write(Convert.ToByte(_SecondExit));
        }

        public float GetDirection(bool IsSecondExit)
        {
            if (IsSecondExit)
            {
                return Convert.ToByte(_SecondExit) * 90f;
            }

            return Convert.ToByte(_FirstExit) * 90f;
        }

        public override string ToString()
        {
            return "Path Switch " + X + ", " + Y;
        }

        #region Properties

        [Category("Path Switch")]
        [Description("The road that is open when the match starts.")]
        [DefaultValue(Exits.Up)]
        public Exits FirstExit
        {
            get
            {
                return _FirstExit;
            }
            set
            {
                _FirstExit = value;
            }
        }

        [Category("Path Switch")]
        [Description("The road that opens when the path switches of the board change.")]
        [DefaultValue(Exits.Down)]
        public Exits SecondExit
        {
            get
            {
                return _SecondExit;
            }
            set
            {
                _SecondExit = value;
            }
        }

        #endregion
    }
}
