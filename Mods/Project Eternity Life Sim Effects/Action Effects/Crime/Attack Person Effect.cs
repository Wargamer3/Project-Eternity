using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The user attacks someone who is not an enemy, once the player has confirmed it. Those who see it can tell.
    /// </summary>
    public sealed class AttackPersonEffect : ActionEffect
    {
        public const string AttackPersonEffectName = "Attack Person";

        private double _Hours = 4d;

        public AttackPersonEffect()
            : base(AttackPersonEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Hours);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            AttackPersonEffect LoadedEffect = new AttackPersonEffect();
            LoadedEffect._Hours = BR.ReadDouble();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Attacker = Params.ActivationContext.User;
            PlayerCharacter Victim = Params.ActivationContext.Target;
            return SocialStep.CanMeet(Attacker, Victim) && WorkSchedule.GetPerson(Victim) != null && TownLife.Game.HasCrimes && !AttitudeRules.IsOfHousehold(Victim)
                && !TownLife.Game.Encounters.Relations.IsHostile(Attacker, Victim);
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Attacker = Params.ActivationContext.User;
            PlayerCharacter Victim = Params.ActivationContext.Target;
            PlayerOverseer Player = Params.User;
            NavMapGameManager MapManager = Params.RootMapContainer;
            List<ActionPanel> ListChoice = new List<ActionPanel>();
            ListChoice.Add(new ActionPanelLeaveBe(Player, MapManager, Player.ActionHolder));
            ListChoice.Add(new ActionPanelAttackPerson(Player, MapManager, Player.ActionHolder, Attacker, Victim, _Hours));
            Player.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Player, MapManager, Player.ActionHolder, "Attack " + Victim.Name + "? It is a crime.", ListChoice));
        }

        public override void ActivateAutomatedAction()
        {
        }

        #region Properties

        [Category("Attack")]
        [Description("How many hours of the world the two stay enemies.")]
        [DefaultValue(4d)]
        public double Hours
        {
            get
            {
                return _Hours;
            }

            set
            {
                _Hours = value;
            }
        }

        #endregion
    }
}
