using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the damage is dealt, the character can use an action for free on the creature that dealt it, if the action can target it. Runs at the Would Take Damage moment.
    public sealed class DamageFollowUpActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Damage Follow Up Action";

        private string _ActionPath = "";
        private bool _OpponentChooses = false;

        public DamageFollowUpActionEffect()
            : base(Name, false)
        {
        }

        public DamageFollowUpActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
            _OpponentChooses = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
            BW.Write(_OpponentChooses);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            CastableSpell FollowUpAction = new CastableSpell(BattleContext.Self, new Spell(_ActionPath));
            Params.DamageContext.Reactions.ListFollowUpSequence.Add(new OfferedFollowUpAction(BattleContext.Fight, FollowUpAction, BattleContext.Opponent, _OpponentChooses));

            return "Follow up offered";
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            DamageFollowUpActionEffect NewEffect = new DamageFollowUpActionEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            NewEffect._OpponentChooses = _OpponentChooses;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DamageFollowUpActionEffect CopyEffect = (DamageFollowUpActionEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
            _OpponentChooses = CopyEffect._OpponentChooses;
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
        [Description("The creature the action is used on chooses among its options, rather than the character.")]
        [DefaultValue(false)]
        public bool OpponentChooses
        {
            get
            {
                return _OpponentChooses;
            }
            set
            {
                _OpponentChooses = value;
            }
        }

        #endregion
    }
}
