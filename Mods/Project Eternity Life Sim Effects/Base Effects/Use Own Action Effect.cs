using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character uses one of its actions at once and for free, as the rage a wound awakens. The action has no target. Its options are the first ones it can use.
    public sealed class UseOwnActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Use Own Action";

        private string _SpellPath = "";
        private Spell LoadedAction;

        public UseOwnActionEffect()
            : base(Name, false)
        {
        }

        public UseOwnActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            LoadedAction = new Spell(_SpellPath);
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivate()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            bool CanUse = CreateAction().CanCast();
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return CanUse;
        }

        // The AI uses a reaction that gives this whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            CastableSpell OwnAction = CreateAction();
            OwnAction.Cast(BattleContext.Fight, (PlayerCharacter)null, 0, RandomHelper.Next(20) + 1);
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return "Uses " + OwnAction.CastSpell.Name;
        }

        private CastableSpell CreateAction()
        {
            CastableSpell OwnAction = new CastableSpell(Params.BattleContext.Self, LoadedAction);
            List<string> ListOption = OwnAction.GetCastChoices();
            if (ListOption.Count > 0)
            {
                return OwnAction.CreateWithChoice(ListOption[0]);
            }

            return OwnAction;
        }

        protected override BaseEffect DoCopy()
        {
            UseOwnActionEffect NewEffect = new UseOwnActionEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            NewEffect.LoadedAction = LoadedAction;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            UseOwnActionEffect CopyEffect = (UseOwnActionEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
            LoadedAction = CopyEffect.LoadedAction;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the action under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }
            set
            {
                _SpellPath = value;
            }
        }

        #endregion
    }
}
