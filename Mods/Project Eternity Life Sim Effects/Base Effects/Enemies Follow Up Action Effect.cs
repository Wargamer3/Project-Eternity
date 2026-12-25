using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the damage is dealt, the character uses an action at once on each enemy near it, as a champion whose vengeance reaches more than the one that hurt it. For the
    // Would Take Damage moment.
    public sealed class EnemiesFollowUpActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Enemies Follow Up Action";

        private string _ActionPath = "";
        private int _DistanceFeet = 15;
        private bool _IncludesOpponent = false;

        public EnemiesFollowUpActionEffect()
            : base(Name, false)
        {
        }

        public EnemiesFollowUpActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
            _DistanceFeet = BR.ReadInt32();
            _IncludesOpponent = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
            BW.Write(_DistanceFeet);
            BW.Write(_IncludesOpponent);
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
            PlayerCharacter ActionUser = BattleContext.Self;
            foreach (PlayerCharacter Combatant in BattleContext.Fight.Bodies)
            {
                if (!IsReached(ActionUser, Combatant))
                {
                    continue;
                }

                CastableSpell EnemyAction = new CastableSpell(ActionUser, new Spell(_ActionPath));
                Params.DamageContext.Reactions.ListFollowUpSequence.Add(new EncounterFollowUpAction(BattleContext.Fight, EnemyAction, Combatant));
            }

            return "Follow up on the enemies";
        }

        private bool IsReached(PlayerCharacter ActionUser, PlayerCharacter Combatant)
        {
            if (Combatant == Params.BattleContext.Opponent)
            {
                return _IncludesOpponent;
            }

            return Params.BattleContext.Fight.Relations.IsHostile(ActionUser, Combatant) && _DistanceFeet > 0
                && CombatFrame.Distance(ActionUser, Combatant) <= OverworldEncounter.GetReachUnits(ActionUser, Combatant, _DistanceFeet);
        }

        protected override BaseEffect DoCopy()
        {
            EnemiesFollowUpActionEffect NewEffect = new EnemiesFollowUpActionEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._IncludesOpponent = _IncludesOpponent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnemiesFollowUpActionEffect CopyEffect = (EnemiesFollowUpActionEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
            _DistanceFeet = CopyEffect._DistanceFeet;
            _IncludesOpponent = CopyEffect._IncludesOpponent;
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
        [Description("How near the character the other enemies must be. 0 for none of them.")]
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
        [Description("True to use it on the enemy that deals the damage, wherever it is.")]
        [DefaultValue(false)]
        public bool IncludesOpponent
        {
            get
            {
                return _IncludesOpponent;
            }

            set
            {
                _IncludesOpponent = value;
            }
        }

        #endregion
    }
}
