using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSpellInvasionArrival : ActionPanelSorcererStreet
    {
        private const double ArrivalTime = 45d / 60d;

        private readonly SpellInvasion Invasion;
        private double ElapsedSeconds;
        private bool Started;

        public ActionPanelSpellInvasionArrival(SorcererStreetMap Map, SpellInvasion Invasion)
            : base("Spell Invasion Arrival", Map, false)
        {
            this.Invasion = Invasion;
        }

        public override void OnSelect()
        {
            if (Started)
            {
                return;
            }

            Started = true;
            Map.LandEffects.StartEffect(Invasion.Destination, LandEffectHelper.CreatureRelocationLandingAsset);
            Map.LandEffects.StartEffect(Invasion.Destination, LandEffectHelper.CreatureRelocationAsset);
            SorcererStreetAudio.PlayCreaturePlacement(Map);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            OnSelect();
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
