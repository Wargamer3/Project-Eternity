using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the damage is dealt, each ally near the character can use an action on the creature that dealt it, as the allies of a champion that strike with it. The action
    // costs what its casting time says: a reaction for a reaction. For the Would Take Damage moment.
    public sealed class AlliesFollowUpActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Allies Follow Up Action";

        private string _ActionPath = "";
        private int _DistanceFeet = 15;
        private bool _IncludesCharacter = false;
        private bool _ExcludesThreatenedCreature = false;

        public AlliesFollowUpActionEffect()
            : base(Name, false)
        {
        }

        public AlliesFollowUpActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
            _DistanceFeet = BR.ReadInt32();
            _IncludesCharacter = BR.ReadBoolean();
            _ExcludesThreatenedCreature = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
            BW.Write(_DistanceFeet);
            BW.Write(_IncludesCharacter);
            BW.Write(_ExcludesThreatenedCreature);
        }

        public override bool CanActivate()
        {
            return true;
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter Leader = BattleContext.Self;
            foreach (PlayerCharacter Combatant in BattleContext.Fight.Bodies)
            {
                if (!IsReached(Leader, Combatant) || (Combatant == BattleContext.ThreatenedCreature && _ExcludesThreatenedCreature))
                {
                    continue;
                }

                CastableSpell AllyAction = new CastableSpell(Combatant, new Spell(_ActionPath));
                Params.DamageContext.Reactions.ListFollowUpSequence.Add(new OfferedFollowUpAction(BattleContext.Fight, AllyAction, BattleContext.Opponent, false));
            }

            return "Follow up offered to the allies";
        }

        private bool IsReached(PlayerCharacter Leader, PlayerCharacter Combatant)
        {
            if (Combatant == Leader)
            {
                return _IncludesCharacter;
            }

            return Params.BattleContext.Fight.Relations.IsAllied(Leader, Combatant)
                && CombatFrame.Distance(Leader, Combatant) <= OverworldEncounter.GetReachUnits(Leader, Combatant, _DistanceFeet);
        }

        protected override BaseEffect DoCopy()
        {
            AlliesFollowUpActionEffect NewEffect = new AlliesFollowUpActionEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._IncludesCharacter = _IncludesCharacter;
            NewEffect._ExcludesThreatenedCreature = _ExcludesThreatenedCreature;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            AlliesFollowUpActionEffect CopyEffect = (AlliesFollowUpActionEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
            _DistanceFeet = CopyEffect._DistanceFeet;
            _IncludesCharacter = CopyEffect._IncludesCharacter;
            _ExcludesThreatenedCreature = CopyEffect._ExcludesThreatenedCreature;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the action under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }

            set
            {
                _ActionPath = value;
            }
        }

        [Category("Action")]
        [Description("How near the character its allies must be.")]
        [DefaultValue(15)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        [Category("Action")]
        [Description("True for the character itself to use the action too.")]
        [DefaultValue(false)]
        public bool IncludesCharacter
        {
            get
            {
                return _IncludesCharacter;
            }

            set
            {
                _IncludesCharacter = value;
            }
        }

        [Category("Action")]
        [Description("True to leave out the creature the damage is for.")]
        [DefaultValue(false)]
        public bool ExcludesThreatenedCreature
        {
            get
            {
                return _ExcludesThreatenedCreature;
            }

            set
            {
                _ExcludesThreatenedCreature = value;
            }
        }

        #endregion
    }
}
