using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Rendering;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Keeps the animations played on the board loaded, so playing one again reads no file.
    /// </summary>
    public sealed class WorldAnimationPool
    {
        private readonly SorcererStreetMap Map;
        private readonly Dictionary<string, List<WorldAnimation>> DicListWorldAnimationByPath;
        private readonly HashSet<WorldAnimation> SetPlayingAnimation;

        public WorldAnimationPool(SorcererStreetMap Map)
        {
            this.Map = Map;
            DicListWorldAnimationByPath = new Dictionary<string, List<WorldAnimation>>(StringComparer.OrdinalIgnoreCase);
            SetPlayingAnimation = new HashSet<WorldAnimation>();
        }

        public string GetAnimationPath(string AnimationName)
        {
            return ContentPaths.GetReadPath(Path.Combine(Map.Content.RootDirectory, "Animations", AnimationName + ".pea"));
        }

        public void Preload(List<string> ListAnimationPath)
        {
            if (Map.IsServer || Map.Content == null || GameScreen.GraphicsDevice == null)
            {
                return;
            }

            ModelLibrary AnimationLibrary = new ModelLibrary();
            List<WorldAnimation> ListNewAnimation = new List<WorldAnimation>(ListAnimationPath.Count);
            foreach (string AnimationPath in ListAnimationPath)
            {
                if (!DicListWorldAnimationByPath.ContainsKey(AnimationPath))
                {
                    WorldAnimation NewAnimation = new WorldAnimation(AnimationPath, Map.Content);
                    NewAnimation.ReadModels(AnimationLibrary);
                    ListNewAnimation.Add(NewAnimation);
                    DicListWorldAnimationByPath.Add(AnimationPath, new List<WorldAnimation> { NewAnimation });
                }
            }

            foreach (WorldAnimation NewAnimation in ListNewAnimation)
            {
                NewAnimation.LoadResources(GameScreen.GraphicsDevice);
            }
        }

        public WorldAnimation StartAnimation(string AnimationPath)
        {
            List<WorldAnimation> ListWorldAnimation;
            if (!DicListWorldAnimationByPath.TryGetValue(AnimationPath, out ListWorldAnimation))
            {
                ListWorldAnimation = new List<WorldAnimation>();
                DicListWorldAnimationByPath.Add(AnimationPath, ListWorldAnimation);
            }

            foreach (WorldAnimation LoadedAnimation in ListWorldAnimation)
            {
                if (SetPlayingAnimation.Add(LoadedAnimation))
                {
                    return LoadedAnimation;
                }
            }

            WorldAnimation AdditionalAnimation = new WorldAnimation(AnimationPath, Map.Content);
            ListWorldAnimation.Add(AdditionalAnimation);
            SetPlayingAnimation.Add(AdditionalAnimation);
            return AdditionalAnimation;
        }

        public void StopAnimation(WorldAnimation PlayingAnimation)
        {
            if (SetPlayingAnimation.Remove(PlayingAnimation))
            {
                PlayingAnimation.Restart();
            }
        }

        public void Unload()
        {
            foreach (List<WorldAnimation> ListWorldAnimation in DicListWorldAnimationByPath.Values)
            {
                foreach (WorldAnimation LoadedAnimation in ListWorldAnimation)
                {
                    LoadedAnimation.Unload();
                }
            }

            DicListWorldAnimationByPath.Clear();
            SetPlayingAnimation.Clear();
        }
    }
}
