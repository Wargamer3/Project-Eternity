using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The allies of the character beside the opponent are offered an action on it, as a step while it watches another. The action can cost their reaction.
    public sealed class OffersActionToAlliesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Offers Action To Allies";

        private string _ActionPath = "";
        private int _DistanceFeet = 5;
        private bool _PlayersOnly = false;

        public OffersActionToAlliesEffect()
            : base(Name, false)
        {
        }

        public OffersActionToAlliesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
            _DistanceFeet = BR.ReadInt32();
            _PlayersOnly = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
            BW.Write(_DistanceFeet);
            BW.Write(_PlayersOnly);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter Leader = BattleContext.Self;
            PlayerCharacter WatchedCreature = BattleContext.Opponent;
            Skirmish Fight = BattleContext.Fight;
            foreach (PlayerCharacter Combatant in new List<PlayerCharacter>(Fight.Bodies))
            {
                bool IsReached = Combatant != Leader && Combatant.CurrentHP > 0 && Fight.Relations.IsAllied(Leader, Combatant)
                    && CombatFrame.Distance(Combatant, WatchedCreature) <= OverworldEncounter.GetReachUnits(Combatant, WatchedCreature, _DistanceFeet);
                bool IsAsked = !_PlayersOnly || OverworldEncounter.GetManualUser(Combatant) != null;
                if (IsReached && IsAsked)
                {
                    CastableSpell AllyAction = new CastableSpell(Combatant, new Spell(_ActionPath));
                    Fight.StartSequence(new OfferedFollowUpAction(Fight, AllyAction, WatchedCreature, false), Combatant);
                }
            }

            return "Offered to the allies";
        }

        protected override BaseEffect DoCopy()
        {
            OffersActionToAlliesEffect NewEffect = new OffersActionToAlliesEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._PlayersOnly = _PlayersOnly;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            OffersActionToAlliesEffect CopyEffect = (OffersActionToAlliesEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
            _DistanceFeet = CopyEffect._DistanceFeet;
            _PlayersOnly = CopyEffect._PlayersOnly;
        }

        #region Properties

        [Category("Allies")]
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

        [Category("Allies")]
        [Description("How far from the opponent they can be.")]
        [DefaultValue(5)]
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

        [Category("Allies")]
        [Description("Only the allies a player plays are offered it, for an action the computer has no use for.")]
        [DefaultValue(false)]
        public bool PlayersOnly
        {
            get
            {
                return _PlayersOnly;
            }

            set
            {
                _PlayersOnly = value;
            }
        }

        #endregion
    }
}
