using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The user takes the time to put on a disguise: the residents take them for a stranger until they see through it.
    /// </summary>
    public sealed class ImpersonateEffect : ActionEffect
    {
        private const string Skill = "Deception";
        private const double MinutesPerHour = 60d;
        private const double PercentPerWhole = 100d;

        private double _Minutes = 10d;

        public ImpersonateEffect()
            : base(CharacterDisguise.ImpersonateName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Minutes);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            ImpersonateEffect LoadedEffect = new ImpersonateEffect();
            LoadedEffect._Minutes = BR.ReadDouble();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return TownLife.Game.HasCrimes && Params.Owner.TimedActivity.CanBegin() && Params.Owner.Combat.CombatEncounter == null;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Impostor = Params.Owner;
            string SkillPath = SocialCheck.GetSkill(Impostor, null, CharacterDisguise.ImpersonateName, Skill);
            double Hours = _Minutes / MinutesPerHour * Impostor.SocialTraining.GetTimePercent(CharacterDisguise.ImpersonateName, SkillPath) / PercentPerWhole;
            ImpersonateActivity NewDisguise = new ImpersonateActivity(SkillPath, false, Hours);
            if (!Impostor.SocialTraining.HasUsualDisguise)
            {
                Impostor.TimedActivity.Begin(NewDisguise);
                return;
            }

            PlayerOverseer Player = Params.User;
            NavMapGameManager MapManager = Params.RootMapContainer;
            List<ActionPanel> ListChoice = new List<ActionPanel>();
            ListChoice.Add(new ActionPanelActivityChoice(Player, MapManager, Player.ActionHolder, Impostor, new ImpersonateActivity(SkillPath, true, 0d), "The one you keep at hand"));
            ListChoice.Add(new ActionPanelActivityChoice(Player, MapManager, Player.ActionHolder, Impostor, NewDisguise, "A new one"));
            Player.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Player, MapManager, Player.ActionHolder, "Which disguise?", ListChoice));
        }

        public override void ActivateAutomatedAction()
        {
        }

        #region Properties

        [Category("Disguise")]
        [Description("How many minutes it takes to put on a new disguise.")]
        [DefaultValue(10d)]
        public double Minutes
        {
            get
            {
                return _Minutes;
            }

            set
            {
                _Minutes = value;
            }
        }

        #endregion
    }
}
