using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>One phase of the animation played when a spell is cast. Each phase is a panel: it plays, then puts the next phase in its place.</summary>
    public abstract class ActionPanelSpellAnimation : ActionPanelSorcererStreet
    {
        protected readonly SpellAnimationContent ActiveSpellAnimation;

        protected ActionPanelSpellAnimation(string Name, SorcererStreetMap Map, SpellAnimationContent ActiveSpellAnimation)
            : base(Name, Map, false)
        {
            this.ActiveSpellAnimation = ActiveSpellAnimation;
        }

        public override void OnSelect()
        {
        }

        protected override void OnCancelPanel()
        {
            ActiveSpellAnimation.Cancel();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected void StartNextPhase(ActionPanelSpellAnimation NextPhase)
        {
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(NextPhase);
        }

        protected ActionPanelSpellAnimation GetPhaseAfterCreature(int CreatureResultIndex)
        {
            int NextCreatureIndex = ActiveSpellAnimation.GetNextCreatureHPChangeIndex(CreatureResultIndex + 1);
            if (NextCreatureIndex < ActiveSpellAnimation.ListCreatureResult.Count)
            {
                return new ActionPanelSpellCreatureHPChangePhase(Map, ActiveSpellAnimation, NextCreatureIndex);
            }

            return new ActionPanelSpellAnimationEndPhase(Map, ActiveSpellAnimation);
        }

        protected ActionPanelSpellAnimation GetPhaseAfterCasting()
        {
            if (ActiveSpellAnimation.SpellCamera != null)
            {
                return new ActionPanelSpellCameraReturnPhase(Map, ActiveSpellAnimation);
            }

            return new ActionPanelSpellEffectsPhase(Map, ActiveSpellAnimation);
        }

        public bool ControlsAnimation(CreatureCard Creature)
        {
            return ActiveSpellAnimation.ControlsAnimation(Creature);
        }

        public virtual Vector3 GetCreatureScale(CreatureCard Creature)
        {
            return Vector3.One;
        }

        public void DrawEffect(Matrix View, Matrix Projection)
        {
            ActiveSpellAnimation.DrawEffect(View, Projection);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
