using System;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds where the world's logic plays a scene.
    public static class LogicSceneSearch
    {
        // The areas whose events lead to a node that plays the scene and counts its positions from that origin.
        public static List<WorldArea> GetAreas(WorldLogic Logic, string SceneName, WorldLogic.SceneOrigins Origin)
        {
            List<WorldArea> ListSceneArea = new List<WorldArea>();
            foreach (MapScript StartingScript in Logic.ListMapScript)
            {
                if (StartingScript.MapScriptType == MapScriptTypes.Event && LeadsToScene(Logic, StartingScript, SceneName, Origin))
                {
                    AddAreas(Logic, StartingScript, ListSceneArea);
                }
            }

            return ListSceneArea;
        }

        private static bool LeadsToScene(WorldLogic Logic, MapScript StartingScript, string SceneName, WorldLogic.SceneOrigins Origin)
        {
            List<MapScript> ListReachedScript = new List<MapScript>();
            ListReachedScript.Add(StartingScript);
            for (int S = 0; S < ListReachedScript.Count; S++)
            {
                if (PlaysScene(ListReachedScript[S], SceneName, Origin))
                {
                    return true;
                }

                foreach (List<EventInfo> ListLink in ListReachedScript[S].ArrayEvents)
                {
                    foreach (EventInfo ActiveLink in ListLink)
                    {
                        MapScript LinkedScript = Logic.ListMapScript[ActiveLink.LinkedScriptIndex];
                        if (!ListReachedScript.Contains(LinkedScript))
                        {
                            ListReachedScript.Add(LinkedScript);
                        }
                    }
                }
            }

            return false;
        }

        private static bool PlaysScene(MapScript ReachedScript, string SceneName, WorldLogic.SceneOrigins Origin)
        {
            bool NamesScene = false;
            bool HasOrigin = false;
            foreach (PropertyDescriptor Setting in LogicGraph.GetProperties(ReachedScript))
            {
                if (Setting.PropertyType == typeof(LogicListedName))
                {
                    LogicListedName ListedName = LogicGraph.GetListedNameSetting(ReachedScript, Setting);
                    NamesScene |= ListedName.Source == LogicListedName.Sources.Scene && string.Equals(ListedName.Name, SceneName, StringComparison.OrdinalIgnoreCase);
                }
                else if (Setting.PropertyType == typeof(WorldLogic.SceneOrigins))
                {
                    HasOrigin = Setting.GetValue(ReachedScript).ToString() == Origin.ToString();
                }
            }

            return NamesScene && HasOrigin;
        }

        private static void AddAreas(WorldLogic Logic, MapScript StartingScript, List<WorldArea> ListSceneArea)
        {
            foreach (PropertyDescriptor Setting in LogicGraph.GetProperties(StartingScript))
            {
                if (Setting.PropertyType != typeof(WorldAreaName))
                {
                    continue;
                }

                WorldArea NamedArea = Logic.GetArea(Setting.GetValue(StartingScript).ToString());
                if (NamedArea != null)
                {
                    ListSceneArea.Add(NamedArea);
                }
            }
        }
    }
}
