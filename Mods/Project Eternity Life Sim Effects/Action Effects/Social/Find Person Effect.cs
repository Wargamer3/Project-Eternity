using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The character asks the locals where one of the people of the town is.
    /// </summary>
    public sealed class FindPersonEffect : ActionEffect
    {
        public const string FindPersonEffectName = "Find Person";

        private string _Skills = "Diplomacy|Society";
        private double _Hours = .25d;
        private int _Difficulty = 15;
        private string _NeededFeat = string.Empty;

        public FindPersonEffect()
            : base(FindPersonEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Skills);
            BW.Write(_Hours);
            BW.Write(_Difficulty);
            BW.Write(_NeededFeat);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            FindPersonEffect LoadedEffect = new FindPersonEffect();
            LoadedEffect._Skills = BR.ReadString();
            LoadedEffect._Hours = BR.ReadDouble();
            LoadedEffect._Difficulty = BR.ReadInt32();
            LoadedEffect._NeededFeat = BR.ReadString();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Seeker = Params.Owner;
            return (_NeededFeat.Length == 0 || Seeker.HasFeat(_NeededFeat)) && Seeker.TimedActivity.CanBegin() && TownLife.GetTownAround(Seeker) >= 0;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Seeker = Params.Owner;
            PlayerOverseer Player = Params.User;
            NavMapGameManager MapManager = Params.RootMapContainer;
            List<ActionPanel> ListChoice = new List<ActionPanel>();
            foreach (TownPerson Resident in TownLife.Book.Group(TownLife.GetTownAround(Seeker)))
            {
                FindPersonActivity Search = new FindPersonActivity(Resident, GetBestSkill(Seeker), _Hours, _Difficulty);
                ListChoice.Add(new ActionPanelActivityChoice(Player, MapManager, Player.ActionHolder, Seeker, Search, Resident.Name));
            }

            Player.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Player, MapManager, Player.ActionHolder, "Who are you looking for?", ListChoice));
        }

        public override void ActivateAutomatedAction()
        {
        }

        private string GetBestSkill(PlayerCharacter Seeker)
        {
            string BestSkill = string.Empty;
            foreach (string SkillPath in _Skills.Split('|'))
            {
                if (BestSkill.Length == 0 || Seeker.Combat.GetSkillCheckModifier(SkillPath) > Seeker.Combat.GetSkillCheckModifier(BestSkill))
                {
                    BestSkill = SkillPath;
                }
            }

            return BestSkill;
        }

        #region Properties

        [Category("Search")]
        [Description("The skills of the check, separated by |. The character uses the one it is best with.")]
        [DefaultValue("Diplomacy|Society")]
        public string Skills
        {
            get
            {
                return _Skills;
            }

            set
            {
                _Skills = value;
            }
        }

        [Category("Search")]
        [Description("How many hours of the world it takes.")]
        [DefaultValue(.25d)]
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

        [Category("Search")]
        [Description("The DC of the check.")]
        [DefaultValue(15)]
        public int Difficulty
        {
            get
            {
                return _Difficulty;
            }

            set
            {
                _Difficulty = value;
            }
        }

        [Category("Search")]
        [Description("The path of the feat the character must have, under Life Sim/Feats. Empty for an action everyone has.")]
        [DefaultValue("")]
        public string NeededFeat
        {
            get
            {
                return _NeededFeat;
            }

            set
            {
                _NeededFeat = value;
            }
        }

        #endregion
    }
}
