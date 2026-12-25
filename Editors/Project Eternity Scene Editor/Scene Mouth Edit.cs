using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Writes what the mouths of the scene do: their keys, from the voice of a page, and the textures they open and close with.
    /// </summary>
    public static class SceneMouthEdit
    {
        /// <summary>
        /// Writes the mouth movement of a voice on the timeline of its page, in place of what the model did there.
        /// </summary>
        public static void WriteKeys(SceneDialoguePage VoicedPage, string ModelName, VoiceMouthMovement MouthMovement)
        {
            CinematicScene PageMotion = VoicedPage.Motion;
            foreach (SceneMouthKey PreviousKey in new List<SceneMouthKey>(PageMotion.ListMouthKey))
            {
                if (PreviousKey.ModelName == ModelName)
                {
                    PageMotion.ListMouthKey.Remove(PreviousKey);
                }
            }

            bool MouthOpen = false;
            int VoiceLength = MouthMovement.ArrayOpenFrame.Length;
            for (int F = 0; F < VoiceLength; F++)
            {
                if (MouthMovement.ArrayOpenFrame[F] != MouthOpen)
                {
                    MouthOpen = !MouthOpen;
                    AddMouthKey(PageMotion, ModelName, VoicedPage.VoiceDelay + F, MouthOpen);
                }
            }

            if (MouthOpen)
            {
                AddMouthKey(PageMotion, ModelName, VoicedPage.VoiceDelay + VoiceLength, false);
            }

            PageMotion.FrameCount = Math.Max(PageMotion.FrameCount, VoicedPage.VoiceDelay + VoiceLength + 1);
        }

        private static void AddMouthKey(CinematicScene PageMotion, string ModelName, int Frame, bool Open)
        {
            SceneMouthKey MouthKey = new SceneMouthKey();
            MouthKey.Frame = Frame;
            MouthKey.ModelName = ModelName;
            MouthKey.Open = Open;
            MouthKey.AddToScene(PageMotion);
        }

        /// <summary>
        /// The model with mouth textures that says a page; empty when there is none.
        /// </summary>
        public static string GetSpeakingModelName(CinematicScene Scene, SceneDialoguePage Page)
        {
            foreach (SceneMouthTexture MouthTexture in Scene.ListMouthTexture)
            {
                if (Scene.ModelSaysPage(MouthTexture.ModelName, Page))
                {
                    return MouthTexture.ModelName;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Starts a new mouth texture from the face its model shows on its frame of the whole scene.
        /// </summary>
        public static void FillTexture(CinematicScene JoinedScene, SceneMouthTexture MouthTexture)
        {
            SceneTexture ShownTexture = null;
            foreach (SceneTexture TextureCue in JoinedScene.ListTexture)
            {
                if (TextureCue.ModelName == MouthTexture.ModelName && TextureCue.Frame <= MouthTexture.Frame && (ShownTexture == null || TextureCue.Frame >= ShownTexture.Frame))
                {
                    ShownTexture = TextureCue;
                }
            }

            if (ShownTexture != null)
            {
                MouthTexture.Material = ShownTexture.Material;
                MouthTexture.ClosedTexture = ShownTexture.TexturePath;
            }
        }
    }
}
