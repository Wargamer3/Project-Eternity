using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CRandomCircle: up to three rings on the floor that start event 1120 when the player steps onto one (CheckEvent, 20 around it), drawn
    /// within 1000 of the player with the floor's ring model (ring_loop.chr of the dungeon pack, its ループ motion) and shown on the mini map.
    /// </summary>
    public class ActionRandomCircles
    {
        public const int CircleCount = 3;
        public const float EventRadius = 20f;
        public const float DrawDistance = 1000f;

        /// <summary>
        /// The ring's motion of the floor (ring_loop.chr's info.cfg).
        /// </summary>
        public const string LoopMotion = "ループ";

        /// <summary>
        /// A KEY line counts key frames a 30 Hz tick; MonsterMotion keeps them a 60 Hz tick.
        /// </summary>
        private const float KeySpeedRatio = 0.5f;

        private readonly Vector3[] ArrayPosition;
        private readonly bool[] ArrayActive;

        /// <summary>
        /// The circle the player last stood on, or -1 for none.
        /// </summary>
        public int Hit;

        private CharacterModel Model;
        private ActionMotion Motion;

        public ActionRandomCircles()
        {
            ArrayPosition = new Vector3[CircleCount];
            ArrayActive = new bool[CircleCount];
            Hit = -1;
        }

        /// <summary>
        /// The floor ring's model and its motion (looping from the floor's start), loaded once.
        /// </summary>
        public void SetModel(CharacterModel Model, ActionMotion Motion)
        {
            this.Model = Model;
            this.Motion = Motion;
            if (Motion != null)
            {
                Motion.SetMotion(LoopMotion, ActionMotion.Restart);
            }
        }

        /// <summary>
        /// The frame the floor ring stands on (_GET_RNDC_MOT_NOWT), for the event's ring to start where it was.
        /// </summary>
        public float GetMotionFrame()
        {
            if (Motion == null)
            {
                return 0f;
            }

            return Motion.Frame;
        }

        public void Clear()
        {
            for (int C = 0; C < CircleCount; ++C)
            {
                ArrayActive[C] = false;
            }

            Hit = -1;
        }

        /// <summary>
        /// SetCircle: the first free circle put at Position, or -1 when all three are on the floor.
        /// </summary>
        public int SetCircle(Vector3 Position)
        {
            for (int C = 0; C < CircleCount; ++C)
            {
                if (!ArrayActive[C])
                {
                    ArrayPosition[C] = Position;
                    ArrayActive[C] = true;
                    return C;
                }
            }

            return -1;
        }

        /// <summary>
        /// CheckArea: false when a circle on the floor is closer than Radius.
        /// </summary>
        public bool CheckArea(Vector3 Position, float Radius)
        {
            for (int C = 0; C < CircleCount; ++C)
            {
                if (ArrayActive[C] && Vector3.Distance(ArrayPosition[C], Position) < Radius)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// CheckEvent: the circle within 20 of Position (kept as Hit), or -1.
        /// </summary>
        public int CheckEvent(Vector3 Position)
        {
            for (int C = 0; C < CircleCount; ++C)
            {
                if (ArrayActive[C] && Vector3.Distance(ArrayPosition[C], Position) <= EventRadius)
                {
                    Hit = C;
                    return C;
                }
            }

            Hit = -1;
            return -1;
        }

        /// <summary>
        /// GetPosition: the circle of that index, or the one last stood on for -1.
        /// </summary>
        public bool GetPosition(int Index, out Vector3 Position)
        {
            Position = Vector3.Zero;
            if (Index == -1)
            {
                Index = Hit;
            }

            if (Index < 0 || Index >= CircleCount)
            {
                return false;
            }

            Position = ArrayPosition[Index];
            return true;
        }

        /// <summary>
        /// _RANDOM_CIRCLE_OFF: the circle of that index, or the one last stood on for -1, leaves the floor.
        /// </summary>
        public void TurnOff(int Index)
        {
            if (Index == -1)
            {
                Index = Hit;
            }

            if (Index >= 0 && Index < CircleCount)
            {
                ArrayActive[Index] = false;
            }
        }

        /// <summary>
        /// The circles on the floor, for the mini map's symbols.
        /// </summary>
        public void GetActivePositions(List<Vector3> ListPosition)
        {
            ListPosition.Clear();
            for (int C = 0; C < CircleCount; ++C)
            {
                if (ArrayActive[C])
                {
                    ListPosition.Add(ArrayPosition[C]);
                }
            }
        }

        /// <summary>
        /// CRandomCircle::Step: the ring's motion a tick.
        /// </summary>
        public void Step()
        {
            if (Motion != null)
            {
                Motion.NormalDrive();
            }
        }

        /// <summary>
        /// CRandomCircle::Draw: each circle within 1000 of the player, unturned.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Vector3 PlayerPosition)
        {
            if (Model == null)
            {
                return;
            }

            for (int C = 0; C < CircleCount; ++C)
            {
                if (ArrayActive[C] && Vector3.Distance(PlayerPosition, ArrayPosition[C]) < DrawDistance)
                {
                    Motion.Pose(Model);
                    Model.SetUnlit();
                    Model.SetColor(new Vector3(CharacterModel.FullIntensity));
                    Model.Draw(g, gameTime, ModelEffect, View, Projection, Matrix.CreateTranslation(ArrayPosition[C]), 1f);
                }
            }
        }

        /// <summary>
        /// The KEY lines of a model's info.cfg (KEY "name", start, end, speed) as the motions of an ActionMotion, or null when the file is missing.
        /// </summary>
        public static ActionMotion ReadMotionKeys(string ScriptPath, List<string> ListLoadError)
        {
            if (!File.Exists(ScriptPath))
            {
                ListLoadError.Add("Missing " + ScriptPath);
                return null;
            }

            List<MonsterMotion> ListMotion = new List<MonsterMotion>();
            List<string> ListMotionName = new List<string>();
            string Text = CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(ScriptPath));
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(Text))
            {
                if (ActiveStatement.Tag == "KEY")
                {
                    ListMotionName.Add(ActiveStatement.GetText(0));
                    ListMotion.Add(new MonsterMotion(ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2), ActiveStatement.GetNumber(3) * KeySpeedRatio));
                }
            }

            return new ActionMotion(ListMotion, ListMotionName);
        }
    }
}
