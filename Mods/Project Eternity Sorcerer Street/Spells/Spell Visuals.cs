using System;
using System.IO;
using System.Linq;
using ProjectEternity.GameScreens.AnimationScreen;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SpellVisuals
    {
        private readonly SorcererStreetMap Map;
        private readonly Dictionary<string, ProjectEternity.Core.Rendering.EffectPlayer> DicLoadedVisualByPath;

        private readonly Dictionary<string, List<WorldAnimation>> DicWorldAnimationByPath;
        private readonly HashSet<WorldAnimation> SetPlayingWorldAnimation;

        public SpellVisuals(SorcererStreetMap Map)
        {
            this.Map = Map;
            DicWorldAnimationByPath = new Dictionary<string, List<WorldAnimation>>(StringComparer.OrdinalIgnoreCase);
            SetPlayingWorldAnimation = new HashSet<WorldAnimation>();
            DicLoadedVisualByPath = new Dictionary<string, ProjectEternity.Core.Rendering.EffectPlayer>(StringComparer.OrdinalIgnoreCase);
        }

        public ProjectEternity.Core.Rendering.EffectPlayer GetVisual(SpellAnimationSettings ActiveSpellAnimationSettings)
        {
            string VisualPath = Path.GetFullPath(ActiveSpellAnimationSettings.Visual);
            if (!DicLoadedVisualByPath.TryGetValue(VisualPath, out ProjectEternity.Core.Rendering.EffectPlayer VisualModel))
            {
                VisualModel = new ProjectEternity.Core.Rendering.EffectPlayer(GameScreen.GraphicsDevice, Map.Content, VisualPath, null, SorcererStreetModelLighting.Default);
                DicLoadedVisualByPath.Add(VisualPath, VisualModel);
            }

            return VisualModel;
        }

        private List<WorldAnimation> GetWorldAnimations(string VisualPath)
        {
            List<WorldAnimation> ListWorldAnimation;
            if (!DicWorldAnimationByPath.TryGetValue(VisualPath, out ListWorldAnimation))
            {
                ListWorldAnimation = new List<WorldAnimation> { new WorldAnimation(VisualPath, Map.Content) };
                DicWorldAnimationByPath.Add(VisualPath, ListWorldAnimation);
            }
            return ListWorldAnimation;
        }

        public WorldAnimation StartWorldAnimation(string VisualPath)
        {
            List<WorldAnimation> ListWorldAnimation = GetWorldAnimations(VisualPath);
            foreach (WorldAnimation LoadedAnimation in ListWorldAnimation)
            {
                if (SetPlayingWorldAnimation.Add(LoadedAnimation))
                {
                    return LoadedAnimation;
                }
            }

            WorldAnimation AdditionalAnimation = new WorldAnimation(VisualPath, Map.Content);
            ListWorldAnimation.Add(AdditionalAnimation);
            SetPlayingWorldAnimation.Add(AdditionalAnimation);
            return AdditionalAnimation;
        }

        public void StopWorldAnimation(WorldAnimation PlayingAnimation)
        {
            if (SetPlayingWorldAnimation.Remove(PlayingAnimation))
            {
                PlayingAnimation.StopActiveSounds();
                for (int L = 0; L < PlayingAnimation.ListAnimationLayer.Count; L++)
                {
                    PlayingAnimation.ListAnimationLayer[L].ResetAnimationLayer();
                }
                PlayingAnimation.ActiveKeyFrame = 0;
            }
        }

        public void Preload(Player SpellOwner)
        {
            if (Map.IsServer || Map.Content == null || GameScreen.GraphicsDevice == null)
            {
                return;
            }

            // Startup pads the player list with empty slots created by Player(null, Params).
            if (SpellOwner.Inventory == null)
            {
                return;
            }

            PreloadCards(SpellOwner.ListCardInDeck);
            PreloadCards(SpellOwner.ListCardInHand);
        }

        private void PreloadCards(IEnumerable<Card> ListCard)
        {
            foreach (SpellCard PreloadedCard in ListCard.OfType<SpellCard>())
            {
                foreach (ManualSkill CardSkill in PreloadedCard.ListSpell)
                {
                    foreach (SorcererStreetEffect SkillEffect in CardSkill.ListEffect.OfType<SorcererStreetEffect>())
                    {
                        SkillEffect.PreloadContent();
                    }
                }

                if (PreloadedCard.AnimationSettings != null)
                {
                    SpellAnimationSettings CardAnimation = PreloadedCard.AnimationSettings.ResolveAssets();
                    if (CardAnimation.UsesWorldAnimation)
                    {
                        GetWorldAnimations(CardAnimation.Visual);
                    }
                    else
                    {
                        GetVisual(CardAnimation);
                    }
                }
            }
        }

        public void Unload()
        {
            foreach (ProjectEternity.Core.Rendering.EffectPlayer LoadedVisual in DicLoadedVisualByPath.Values)
            {
                LoadedVisual.Dispose();
            }

            DicLoadedVisualByPath.Clear();
            foreach (List<WorldAnimation> ListWorldAnimation in DicWorldAnimationByPath.Values)
            {
                foreach (WorldAnimation LoadedAnimation in ListWorldAnimation)
                {
                    LoadedAnimation.StopActiveSounds();
                    LoadedAnimation.Unload();
                }
            }
            DicWorldAnimationByPath.Clear();
            SetPlayingWorldAnimation.Clear();
        }
    }
}
