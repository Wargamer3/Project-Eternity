using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Scene
{
    public class SceneScreen : GameScreen
    {
        public List<SceneEvent> ListActiveSceneEvent;
        public Dictionary<int, List<SceneEvent>> DicSceneEventByFrame;
        public readonly Dictionary<string, SceneObject> DicSceneObjectByName;
        private int CurrentSceneIndex;
        private bool RestartUpdate;
        private string ScenePath;
        public int MaxSceneEvent;

        public SceneScreen()
        {
            ListActiveSceneEvent = new List<SceneEvent>();
            DicSceneEventByFrame = new Dictionary<int, List<SceneEvent>>();
            DicSceneObjectByName = new Dictionary<string, SceneObject>();
            CurrentSceneIndex = 0;
            RestartUpdate = false;
        }

        public SceneScreen(string ScenePath)
            : this()
        {
            this.ScenePath = ScenePath;
        }

        public override void Load()
        {
            FileStream FS = new FileStream("Content/Scenes/" + ScenePath + ".pes", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS);

            MaxSceneEvent = BR.ReadInt32();
            Dictionary<string, SceneEvent> DicScene = LoadAllSceneEvents();

            for (int S = 0; S < MaxSceneEvent; ++S)
            {
                int SceneEventCount = BR.ReadInt32();

                DicSceneEventByFrame.Add(S, new List<SceneEvent>(SceneEventCount));
                for (int J = 0; J < SceneEventCount; ++J)
                {
                    SceneEvent NewSceneEvent = DicScene[BR.ReadString()].Copy();
                    NewSceneEvent.Load(BR);
                    DicSceneEventByFrame[S].Add(NewSceneEvent);
                }
            }


            FS.Close();
            BR.Close();
        }

        public void Save()
        {
            FileStream FS = new FileStream(ScenePath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            BW.Write(MaxSceneEvent);

            for (int S = 0; S < MaxSceneEvent; ++S)
            {
                BW.Write(DicSceneEventByFrame[S].Count);
                for (int J = 0; J < DicSceneEventByFrame[J].Count; ++J)
                {
                    BW.Write(DicSceneEventByFrame[S][J].SceneEventType);
                    DicSceneEventByFrame[S][J].Save(BW);
                }
            }

            FS.Close();
            BW.Close();
        }

        protected Dictionary<string, SceneEvent> LoadSceneEvents(Type TypeOfTimeline, params object[] Args)
        {
            Dictionary<string, SceneEvent> DicSceneEventByType = new Dictionary<string, SceneEvent>();

            string[] ArrayFiles = Directory.GetFiles("Timelines", "*.dll");
            for (int F = 0; F < ArrayFiles.Length; F++)
            {
                Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly(ArrayFiles[F]);
                if (ActiveAssembly == null)
                {
                    continue;
                }
                List<SceneEvent> ListScenes = ReflectionHelper.GetObjectsFromBaseTypes<SceneEvent>(TypeOfTimeline, ActiveAssembly.GetTypes());

                foreach (SceneEvent Instance in ListScenes)
                {
                    DicSceneEventByType.Add(Instance.SceneEventType, Instance);
                }
            }

            return DicSceneEventByType;
        }

        public static Dictionary<string, SceneEvent> LoadAllSceneEvents()
        {
            Dictionary<string, SceneEvent> DicSceneEventByType = new Dictionary<string, SceneEvent>();

            Type TypeOfScene = typeof(SceneEvent);

            string[] ArrayFiles = Directory.GetFiles("Scenes", "*.dll");
            for (int F = 0; F < ArrayFiles.Length; F++)
            {
                Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly(ArrayFiles[F]);
                if (ActiveAssembly == null)
                {
                    continue;
                }
                List<SceneEvent> ListScenes = ReflectionHelper.GetObjectsFromBaseTypes<SceneEvent>(TypeOfScene, ActiveAssembly.GetTypes());

                foreach (SceneEvent Instance in ListScenes)
                {
                    DicSceneEventByType.Add(Instance.SceneEventType, Instance);
                }
            }
            return DicSceneEventByType;
        }

        public void Goto(int Index)
        {
            CurrentSceneIndex = Index;
            ListActiveSceneEvent = DicSceneEventByFrame[CurrentSceneIndex];
            RestartUpdate = true;
        }

        public override void Update(GameTime gameTime)
        {
            if (ListActiveSceneEvent.Count == 0)
            {
                if (DicSceneEventByFrame.Count < CurrentSceneIndex)
                {
                    ++CurrentSceneIndex;
                    ListActiveSceneEvent = DicSceneEventByFrame[CurrentSceneIndex];
                }
                else
                {
                    RemoveScreen(this);
                }
            }

            for (int S = ListActiveSceneEvent.Count - 1; S >= 0; --S)
            {
                ListActiveSceneEvent[S].Update(gameTime);
                if (RestartUpdate)
                {
                    RestartUpdate = false;
                    S = ListActiveSceneEvent.Count - 1;
                }
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            for (int S = ListActiveSceneEvent.Count - 1; S >= 0; --S)
            {
                ListActiveSceneEvent[S].Draw(g);
            }
        }
    }
}
