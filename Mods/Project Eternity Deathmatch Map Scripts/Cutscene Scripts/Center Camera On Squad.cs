using System;
using System.IO;
using System.Drawing;
using System.ComponentModel;
using ProjectEternity.Core.Scripts;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public sealed partial class DeathmatchCutsceneScriptHolder
    {
        public class ScriptCenterCameraOnSquad : DeathmatchMapScript
        {
            private Point CursorPosition;
            private uint _SquadID;

            public ScriptCenterCameraOnSquad()
                : this(null)
            {
            }

            public ScriptCenterCameraOnSquad(DeathmatchMap Map)
                : base(Map, 150, 50, "Center Camera On Squad", new string[] { "Center" }, new string[] { "Camera Centered" })
            {
            }

            public override void ExecuteTrigger(int Index)
            {
                IsActive = true;

                foreach (Player ActivePlayer in Map.ListPlayer)
                {
                    foreach (Core.Units.Squad ActiveSquad in ActivePlayer.ListSquad)
                    {
                        if (ActiveSquad.ID == _SquadID)
                        {
                            CursorPosition = new Point((int)ActiveSquad.X, (int)ActiveSquad.Y);
                            return;
                        }
                    }
                }
            }

            public override void Update(Microsoft.Xna.Framework.GameTime gameTime)
            {
                bool IsFinished = !Map.UpdateCamera(gameTime);

                float DistanceX = CursorPosition.X - Map.CursorPosition.X;
                float DistanceY = CursorPosition.Y - Map.CursorPosition.Y;
                if (DistanceX != 0 || DistanceY != 0)
                {
                    Map.CursorPosition.X += Math.Sign(DistanceX) * Math.Min(Map.TileSize.X, Math.Abs(DistanceX));
                    Map.CursorPosition.Y += Math.Sign(DistanceY) * Math.Min(Map.TileSize.Y, Math.Abs(DistanceY));
                    IsFinished = false;
                }

                if (IsFinished)
                {
                    ExecuteEvent(this, 0);
                    IsEnded = true;
                }
            }

            public override void Draw(CustomSpriteBatch g)
            {
                throw new NotImplementedException();
            }

            public override void Load(BinaryReader BR)
            {
                _SquadID = BR.ReadUInt32();
            }

            public override void Save(BinaryWriter BW)
            {
                BW.Write(_SquadID);
            }

            protected override CutsceneScript DoCopyScript()
            {
                return new ScriptCenterCameraOnSquad(Map);
            }

            #region Properties

            [CategoryAttribute("Camera Attributes"),
            DescriptionAttribute("Squad to center cursor on."),
            DefaultValueAttribute(0)]
            public uint SquadID
            {
                get
                {
                    return _SquadID;
                }
                set
                {
                    _SquadID = value;
                }
            }

            #endregion
        }
    }
}
