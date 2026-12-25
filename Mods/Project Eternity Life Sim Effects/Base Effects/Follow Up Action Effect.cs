using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can go on with an action against its opponent at once, for free, as a Trip behind a Shove. A player is asked first.
    public sealed class FollowUpActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Follow Up Action";

        private string _ActionPath = "";

        public FollowUpActionEffect()
            : base(Name, false)
        {
        }

        public FollowUpActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
        }

        public override bool CanActivate()
        {
            return _ActionPath.Length > 0 && Params.BattleContext.Opponent.CurrentHP > 0;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            CastableSpell FollowUpAction = new CastableSpell(BattleContext.Self, new Spell(_ActionPath));
            BattleContext.Fight.StartSequence(new OfferedFollowUpAction(BattleContext.Fight, FollowUpAction, BattleContext.Opponent, false), BattleContext.Self);
            return "Follow up offered";
        }

        protected override BaseEffect DoCopy()
        {
            FollowUpActionEffect NewEffect = new FollowUpActionEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            FollowUpActionEffect CopyEffect = (FollowUpActionEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Action")]
        [Description("The sheet of the action.")]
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

        #endregion
    }
}
