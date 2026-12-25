using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// Every text file of Dark Cloud 2: what is said in its scenes, by the townspeople and by the monsters, and the texts of its menus.
    /// </summary>
    public class DarkCloud2DialogueFiles
    {
        private const string StoryFolder = "event/";
        private const string OpeningFolder = "event/opening/";
        private const string TalkFolder = "event/talk/";
        private const string ChapterFolderStart = "event/e";
        private const string ChapterFolderEnd = "00/";
        private const string TextPattern = "*" + BrightSky2Content.StoryTextEnd;

        /// <summary>
        /// A name that starts so is a file its author's program left there.
        /// </summary>
        private const char LeftFileMark = '$';

        private static readonly string[] ArrayMessagePath =
        {
            BrightSky2Content.MenuDataFolder + BrightSky2Content.EventMessageName, BrightSky2Content.MenuDataFolder + BrightSky2Content.SystemMessageName,
            BrightSky2Content.DungeonMessagePath, BrightSky2Content.MenuDataFolder + BrightSky2Content.MenuMessageName,
            BrightSky2Content.MenuDataFolder + BrightSky2Content.MonsterBoxMessageName, BrightSky2Content.MenuDataFolder + BrightSky2Content.FloorMapMessageName
        };

        private static readonly string[] ArrayMessageTitle = { "Events and towns", "Menu windows", "Dungeons", "Menus", "Monster box", "Floor map" };

        /// <summary>
        /// The texts of the items, which the item editor has.
        /// </summary>
        private const int FirstItemMessage = ActionItemMenu.DescriptionMessageBase;
        private const int LastItemMessage = FirstItemMessage + 999;

        private readonly List<EditedStoryFile> ListStoryFile;
        private readonly List<EditedMessageFile> ListMessageFile;

        public readonly List<DialogueGroup> ListScene;
        public readonly List<DialogueGroup> ListTalk;
        public readonly List<DialogueGroup> ListMonsterTalk;
        public readonly List<MessageGroup> ListMessage;

        public DarkCloud2DialogueFiles(List<string> ListLoadError)
        {
            ListStoryFile = new List<EditedStoryFile>();
            ListMessageFile = new List<EditedMessageFile>();
            ListScene = new List<DialogueGroup>();
            ListTalk = new List<DialogueGroup>();
            ListMonsterTalk = new List<DialogueGroup>();
            ListMessage = new List<MessageGroup>();
            ReadScenes();
            for (int C = BrightSky2Content.FirstTalkTextChapter; C <= BrightSky2Content.LastTalkTextChapter; ++C)
            {
                AddFile(ListTalk, "Chapter " + C, BrightSky2Content.GetTalkTextPath(C), ListLoadError);
            }

            foreach (GridDungeon ActiveDungeon in GridDungeon.ArrayDungeon)
            {
                AddFile(ListMonsterTalk, ActiveDungeon.Title, BrightSky2Content.GetMonsterTalkPath(ActiveDungeon.Number), ListLoadError);
            }

            for (int M = 0; M < ArrayMessagePath.Length; ++M)
            {
                EditedMessageFile Messages = new EditedMessageFile(BrightSky2Content.DataPath + ArrayMessagePath[M], ListLoadError);
                ListMessageFile.Add(Messages);
                ListMessage.Add(new MessageGroup(ArrayMessageTitle[M], Messages, FirstItemMessage, LastItemMessage));
            }
        }

        private void ReadScenes()
        {
            if (!Directory.Exists(BrightSky2Content.DataPath + StoryFolder))
            {
                return;
            }

            List<string> ListPath = new List<string>();
            foreach (string FilePath in Directory.GetFiles(BrightSky2Content.DataPath + StoryFolder, TextPattern, SearchOption.AllDirectories))
            {
                string RelativePath = FilePath.Substring(BrightSky2Content.DataPath.Length).Replace('\\', '/');
                if (!RelativePath.StartsWith(TalkFolder) && Path.GetFileName(RelativePath)[0] != LeftFileMark)
                {
                    ListPath.Add(RelativePath);
                }
            }

            ListPath.Sort(StringComparer.Ordinal);
            foreach (string RelativePath in ListPath)
            {
                AddFile(ListScene, GetSceneTitle(RelativePath), RelativePath, null);
            }
        }

        private void AddFile(List<DialogueGroup> ListGroup, string Title, string RelativePath, List<string> ListLoadError)
        {
            string FilePath = BrightSky2Content.DataPath + RelativePath;
            if (!File.Exists(FilePath))
            {
                ListLoadError.Add("Missing " + FilePath);
                return;
            }

            EditedStoryFile StoryFile = new EditedStoryFile(FilePath);
            ListStoryFile.Add(StoryFile);
            ListGroup.Add(new DialogueGroup(Title, StoryFile));
        }

        /// <summary>
        /// The scenes of a chapter are in a folder of its number (event/e100 to event/e800), those of the prologue in event/e00.
        /// </summary>
        private static string GetSceneTitle(string RelativePath)
        {
            string FileName = Path.GetFileName(RelativePath);
            string SceneName = FileName.Substring(0, FileName.Length - BrightSky2Content.StoryTextEnd.Length);
            if (RelativePath.StartsWith(OpeningFolder))
            {
                return "Opening - " + SceneName;
            }

            if (RelativePath == BrightSky2Content.DefeatTextPath)
            {
                return "Bosses who beat the party";
            }

            int NumberStart = ChapterFolderStart.Length;
            if (RelativePath.StartsWith(ChapterFolderStart) && RelativePath.Substring(NumberStart + 1).StartsWith(ChapterFolderEnd))
            {
                return "Chapter " + RelativePath[NumberStart] + " - " + SceneName;
            }

            return "Prologue - " + SceneName;
        }

        public void Save()
        {
            foreach (EditedStoryFile ActiveFile in ListStoryFile)
            {
                ActiveFile.Save();
            }

            foreach (EditedMessageFile ActiveFile in ListMessageFile)
            {
                ActiveFile.Save();
            }
        }
    }
}
