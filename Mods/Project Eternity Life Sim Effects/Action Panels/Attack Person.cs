using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The player confirms the attack on someone who is not an enemy.
    public sealed class ActionPanelAttackPerson : ActionPanelLifeSimPlayer
    {
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter Victim;
        private readonly double Hours;

        public ActionPanelAttackPerson(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, PlayerCharacter Attacker, PlayerCharacter Victim, double Hours)
            : base("AttackPerson", Owner, MapManager, Panels, true)
        {
            this.Attacker = Attacker;
            this.Victim = Victim;
            this.Hours = Hours;
        }

        public override void OnSelect()
        {
            Victim.RelationshipWith(Attacker).StartFeud(Victim.SimHour + Hours);
            Law.Commit(CrimeKinds.Assault, Attacker, Victim, true);
            CloseMenus();
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoUpdate(GameTime gameTime)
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
            return new ActionPanelAttackPerson(Owner, MapManager, ListActionMenuChoice, Attacker, Victim, Hours);
        }

        public override string ToString()
        {
            return "Attack " + Victim.Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
