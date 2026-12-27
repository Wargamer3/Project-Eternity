using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The treasure boxes of a finished map (CMapTreasureBox, FUNC_EVENT_DATA "t_box"): each holds one kind of item, and is gone for good once opened.
    /// </summary>
    public class TownTreasureBoxes
    {
        public const string ModelPath = "map/itembox.chr__itembox.mds";

        /// <summary>
        /// CEditEvent::Step: the lid's sound, and its turn until the item shows.
        /// </summary>
        public const string SoundBank = "BS_110";
        public const int SoundLid = 0x3C;
        private const string LidFrame = "top";
        private const int WaitTicks = 3;
        private const float LidSpeed = 0.05f;
        private const float LidEnd = 1f;

        private readonly List<GridPlacedEvent> ListBox;

        /// <summary>
        /// The boxes opened so far, by the flags the map gives them.
        /// </summary>
        public readonly List<int> ListOpenedFlag;

        /// <summary>
        /// The box whose lid turns, or null.
        /// </summary>
        public GridPlacedEvent OpenedBox;
        private int TickCount;
        private float LidTurn;

        public TownTreasureBoxes(List<int> ListOpenedFlag)
        {
            ListBox = new List<GridPlacedEvent>();
            this.ListOpenedFlag = ListOpenedFlag;
            OpenedBox = null;
            TickCount = 0;
            LidTurn = 0f;
        }

        public void Save(BinaryWriter BW)
        {
            BrightSky2SaveData.WriteNumbers(BW, ListOpenedFlag);
        }

        public void Load(BinaryReader BR)
        {
            BrightSky2SaveData.ReadNumbers(BR, ListOpenedFlag);
        }

        /// <summary>
        /// CreateTrBox and UpdateTrBoxFlag: the boxes of the map the party comes to.
        /// </summary>
        public void SetFloor(GridFloor Floor)
        {
            ListBox.Clear();
            OpenedBox = null;
            foreach (GridPlacedEvent ActiveEvent in Floor.ListEvent)
            {
                if (ActiveEvent.Definition.IsTreasureBox)
                {
                    if (ListOpenedFlag.Contains(ActiveEvent.Definition.Flag))
                    {
                        ActiveEvent.IsShown = false;
                    }

                    ListBox.Add(ActiveEvent);
                }
            }
        }

        public GridPlacedEvent GetBox(Vector3 Position)
        {
            foreach (GridPlacedEvent ActiveBox in ListBox)
            {
                if (ActiveBox.Contains(Position))
                {
                    return ActiveBox;
                }
            }

            return null;
        }

        public void Open(GridPlacedEvent Box)
        {
            OpenedBox = Box;
            TickCount = 0;
            LidTurn = 0f;
        }

        /// <summary>
        /// One tick of the lid; true once the item shows and the box is gone.
        /// </summary>
        public bool StepLid()
        {
            ++TickCount;
            if (TickCount <= WaitTicks)
            {
                return false;
            }

            LidTurn += LidSpeed;
            if (LidTurn <= LidEnd)
            {
                return false;
            }

            OpenedBox.IsShown = false;
            ListOpenedFlag.Add(OpenedBox.Definition.Flag);
            OpenedBox = null;
            return true;
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting, CharacterModel Model)
        {
            foreach (GridPlacedEvent ActiveBox in ListBox)
            {
                if (!ActiveBox.IsShown)
                {
                    continue;
                }

                float ShownTurn = 0f;
                if (ActiveBox == OpenedBox)
                {
                    ShownTurn = LidTurn;
                }

                Matrix BoxWorld = Matrix.CreateRotationY(ActiveBox.GetAngle()) * Matrix.CreateTranslation(ActiveBox.World.Translation);
                Model.SetNodeTransform(LidFrame, Matrix.CreateRotationX(-ShownTurn));
                Model.ApplyNodeTransforms();
                Model.SetLighting(Lighting, Lighting.Ambient, BoxWorld);
                Model.SetColor(new Vector3(CharacterModel.FullIntensity));
                Model.Draw(g, gameTime, ModelEffect, View, Projection, BoxWorld, 1f);
            }
        }
    }
}
