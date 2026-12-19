using System;
using System.Collections.Generic;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that moves away within the reach of the stance attack of the character must win a check against it, as in Tangled Forest Stance.
    // The creature chooses a Reflex save, an Acrobatics check or an Athletics check.
    public sealed class StanceMovementContestEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Stance Movement Contest";

        private string _ClassDcProficiency = "";

        public StanceMovementContestEffect()
            : base(Name, false)
        {
        }

        public StanceMovementContestEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ClassDcProficiency = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ClassDcProficiency);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter Protector = BattleContext.Self;
            PlayerCharacter Mover = BattleContext.Opponent;
            LifeSimMovementContestContext ContestContext = Params.MovementContestContext;
            CombatStance Stance = Protector.Combat.GetActiveStance();
            if (Stance == null)
            {
                return "No stance";
            }

            Weapon Attack = Stance.GetStrikeWeapon(Protector);
            if (Attack == null)
            {
                return "No stance attack";
            }

            if (!Protector.DicProficiencyLevelByName.TryGetValue(_ClassDcProficiency, out ProficiencyLink ClassDc))
            {
                return "No difficulty";
            }

            ContestContext.Reach = PracticeMath.WeaponReach(Attack) + PracticeMath.ToUnits(Protector.Combat.ReachBonusFeet);
            ContestContext.Difficulty = ClassDc.GetValue(Protector);
            AddMoverChecks(Mover, ContestContext.ListCheck);

            return "Movement contested";
        }

        protected override BaseEffect DoCopy()
        {
            StanceMovementContestEffect NewEffect = new StanceMovementContestEffect(Params);

            NewEffect._ClassDcProficiency = _ClassDcProficiency;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StanceMovementContestEffect CopyEffect = (StanceMovementContestEffect)Copy;

            _ClassDcProficiency = CopyEffect._ClassDcProficiency;
        }

        private static void AddMoverChecks(PlayerCharacter Mover, List<MovementContestCheck> ListCheck)
        {
            int ReflexPenalty = Math.Max(Mover.Combat.StatusPenalty("Reflex"), Mover.Combat.StatusPenalty("Save"));
            ReflexPenalty += Math.Max(Mover.Combat.CircumstancePenalty("Reflex"), Mover.Combat.CircumstancePenalty("Save"));
            int Acrobatics = Mover.DEX;
            if (Mover.DicProficiencyLevelByName.TryGetValue("Acrobatics", out ProficiencyLink Training) && Training.ProficiencyRank > Proficiency.ProficiencyRanks.None)
            {
                Acrobatics = Training.GetValue() + Mover.GetProficiencyItemBonus(Training.LinkedProficiencyRelativePath);
            }

            int AcrobaticsPenalty = Math.Max(Mover.Combat.StatusPenalty("Acrobatics"), Mover.Combat.StatusPenalty("DEX")) + Mover.Combat.CircumstancePenalty("Acrobatics");
            int Athletics = Mover.Combat.GetAthleticsModifier();
            int AthleticsPenalty = Mover.Combat.CircumstancePenalty("Athletics") + Math.Max(0, Mover.Combat.StatusPenalty("Athletics") - Mover.Combat.StatusPenalty("STR"));
            ListCheck.Add(new MovementContestCheck("Reflex", Mover.Combat.Reflex, ReflexPenalty, true));
            ListCheck.Add(new MovementContestCheck("Acrobatics", Acrobatics, AcrobaticsPenalty, false));
            ListCheck.Add(new MovementContestCheck("Athletics", Athletics, AthleticsPenalty, false));
        }

        #region Properties

        [Category("Contest")]
        [Description("Proficiency that provides the difficulty for the movement check.")]
        [DefaultValue("")]
        public string ClassDcProficiency
        {
            get
            {
                return _ClassDcProficiency;
            }
            set
            {
                _ClassDcProficiency = value;
            }
        }

        #endregion
    }
}
