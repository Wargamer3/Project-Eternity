using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A moved creature that invades arrives on the defender's land: ES_002 and EM_323 on the land
    /// and the placement sound together, with no creature action. The invader stays hidden until the arrival ends and its battle starts.</summary>
    public sealed class ActionPanelSpellInvasionArrival : ActionPanelSorcererStreet
    {
        // The arrival is over after 45 frames, while its land effects keep playing.
        private const double ArrivalTime = 45d / 60d;

        private readonly SpellInvasion Invasion;
        private double ElapsedSeconds;

        public ActionPanelSpellInvasionArrival(SorcererStreetMap Map, SpellInvasion Invasion)
            : base("Spell Invasion Arrival", Map, false)
        {
            this.Invasion = Invasion;
        }

        public override void OnSelect()
        {
            Map.LandEffects.StartEffect(Invasion.Destination, LandEffectHelper.CreatureRelocationLandingAsset);
            Map.LandEffects.StartEffect(Invasion.Destination, LandEffectHelper.CreatureRelocationAsset);
            SorcererStreetAudio.PlayCreaturePlacement(Map);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            ElapsedSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (ElapsedSeconds < ArrivalTime)
            {
                return;
            }

            Map.CreatureActions.StopAction(Invasion.Invader);
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelSpellInvasion(Map, Invasion));
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        // Spell invasions are local-only, like ActionPanelSpellInvasion.
        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellInvasionArrival(Map, Invasion);
        }
    }
}
