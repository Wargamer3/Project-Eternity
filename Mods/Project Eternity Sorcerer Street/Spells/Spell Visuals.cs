using System;
using System.IO;
using System.Linq;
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
        private readonly Dictionary<string, FMOD.FMODSound> DicLoadedSoundByPath;

        public SpellVisuals(SorcererStreetMap Map)
        {
            this.Map = Map;
            DicLoadedVisualByPath = new Dictionary<string, ProjectEternity.Core.Rendering.EffectPlayer>(StringComparer.OrdinalIgnoreCase);
            DicLoadedSoundByPath = new Dictionary<string, FMOD.FMODSound>(StringComparer.OrdinalIgnoreCase);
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

        /// <summary>
        /// The returned sound plays data that stays loaded for the whole match, so releasing it only ends its own playback.
        /// </summary>
        public FMOD.FMODSound GetSound(string SoundPath)
        {
            LoadSound(SoundPath);
            return new FMOD.FMODSound(DicLoadedSoundByPath[SoundPath]);
        }

        private void LoadSound(string SoundPath)
        {
            if (!DicLoadedSoundByPath.ContainsKey(SoundPath))
            {
                FMOD.FMODSound LoadedSound = new FMOD.FMODSound(GameScreen.FMODSystem, SoundPath);
                LoadedSound.SetLoop(false);
                DicLoadedSoundByPath.Add(SoundPath, LoadedSound);
            }
        }

        public void Preload(Player SpellOwner)
        {
            if (Map.IsServer || Map.Content == null || GameScreen.GraphicsDevice == null)
            {
                return;
            }

            if (SpellOwner.Inventory == null)
            {
                return;
            }

            PreloadCards(SpellOwner.ListCardInDeck);
            PreloadCards(SpellOwner.ListCardInHand);
        }

        private void PreloadCards(IEnumerable<Card> ListCard)
        {
            foreach (Card PreloadedCard in ListCard)
            {
                foreach (ManualSkill CardSkill in PreloadedCard.ListSpell)
                {
                    PreloadEffects(CardSkill.ListEffect);
                }

                PreloadSkills(PreloadedCard.ListActiveSkill);
            }

            List<string> ListWorldAnimationPath = new List<string>();
            foreach (SpellCard PreloadedCard in ListCard.OfType<SpellCard>())
            {
                if (PreloadedCard.AnimationSettings != null)
                {
                    SpellAnimationSettings CardAnimation = PreloadedCard.AnimationSettings.ResolveAssets();
                    if (CardAnimation.UsesWorldAnimation)
                    {
                        ListWorldAnimationPath.Add(CardAnimation.Visual);
                    }
                    else
                    {
                        GetVisual(CardAnimation);
                    }

                    PreloadSound(CardAnimation.Announcement);
                    PreloadSound(CardAnimation.Sound);
                }
            }

            Map.WorldAnimations.Preload(ListWorldAnimationPath);
        }

        public void PreloadSkills(List<BaseAutomaticSkill> ListSkill)
        {
            foreach (BaseAutomaticSkill PreloadedSkill in ListSkill)
            {
                foreach (BaseSkillActivation SkillActivation in PreloadedSkill.CurrentSkillLevel.ListActivation)
                {
                    PreloadEffects(SkillActivation.ListEffect);
                }
            }
        }

        private static void PreloadEffects(List<BaseEffect> ListEffect)
        {
            foreach (SorcererStreetEffect CardEffect in ListEffect.OfType<SorcererStreetEffect>())
            {
                CardEffect.PreloadContent();
            }
        }

        private void PreloadSound(string SoundPath)
        {
            if (GameScreen.FMODSystem != null && !string.IsNullOrEmpty(SoundPath))
            {
                LoadSound(SoundPath);
            }
        }

        public void Unload()
        {
            foreach (ProjectEternity.Core.Rendering.EffectPlayer LoadedVisual in DicLoadedVisualByPath.Values)
            {
                LoadedVisual.Dispose();
            }

            DicLoadedVisualByPath.Clear();

            foreach (FMOD.FMODSound LoadedSound in DicLoadedSoundByPath.Values)
            {
                FMOD.SoundSystem.ReleaseSound(LoadedSound);
            }

            DicLoadedSoundByPath.Clear();
        }
    }
}
