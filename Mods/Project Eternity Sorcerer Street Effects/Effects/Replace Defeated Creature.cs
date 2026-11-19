using System;
using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReplaceDefeatedCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Replace Defeated Creature";
        private string _CreaturePath = string.Empty;

        public ReplaceDefeatedCreatureEffect()
            : this(null)
        {
        }

        public ReplaceDefeatedCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            CreaturePath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(CreaturePath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            BattleCreatureInfo SelfCreature = LocalContext.SelfCreature;
            if (!Context.CanReplaceDefeatedCreature(SelfCreature, out Card SourceItem))
            {
                return null;
            }

            Player Owner = SelfCreature.Owner;
            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet ActiveTerrain = null;
            ContentManager Content = GameScreen.ContentFallback;
            if (Map != null)
            {
                Content = Map.Content;
                if (SelfCreature == Context.DefenderCreature)
                {
                    ActiveTerrain = Context.ActiveTerrain;
                }
                else if (Map.ActiveSpellInvasion != null)
                {
                    ActiveTerrain = Map.ActiveSpellInvasion.Source;
                }
            }
            CreatureCard Original = SelfCreature.Creature;
            if (ActiveTerrain != null)
            {
                bool OccupantChanged = ActiveTerrain.DefendingCreature != null && ActiveTerrain.DefendingCreature != Original;
                bool OwnerChanged = ActiveTerrain.PlayerOwner != null && ActiveTerrain.PlayerOwner != Owner;
                if (OccupantChanged || OwnerChanged)
                {
                    return null;
                }
            }

            CreatureCard Replacement = new CreatureCard(CreaturePath, Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);

            Replacement.ClearAbilities();
            Replacement.InitBattleBonuses();
            Replacement.GamePiece.SetPosition(Original.GamePiece.Position);
            if (ActiveTerrain != null)
            {
                if (ActiveTerrain.DefendingCreature == Original)
                {
                    ActionPanelBattleDefenderDefeatedPhase.KillCreature(Map, ActiveTerrain);
                }
                Map.PlaceSpellCreature(ActiveTerrain, Owner, Replacement);
            }

            SelfCreature.Creature = Replacement;
            SelfCreature.LandHP = 0;
            SelfCreature.BonusHP = 0;
            SelfCreature.BonusST = 0;
            if (SelfCreature.Animation != null)
            {
                SimpleAnimation Previous = SelfCreature.Animation;
                SelfCreature.Animation = new SimpleAnimation(Previous.Name, Previous.Path, Replacement.sprCard)
                {
                    Position = Previous.Position,
                    Origin = Previous.Origin,
                    Scale = Previous.Scale,
                    Angle = Previous.Angle,
                    Depth = Previous.Depth
                };
                if (Previous.ActiveAnimation != null)
                {
                    Previous.ActiveAnimation.Unload();
                }
            }

            Context.RecordDefeatReplacement(SelfCreature, Original, SourceItem);
            if (SourceItem != null)
            {
                Context.QueueBattleAnimation(SelfCreature, "Sorcerer Street/Corrosive Knife Activation Ability 3D", SourceItem);
            }
            Context.QueueBattleAnimation(SelfCreature, "Sorcerer Street/Creature Return Activation Ability 3D");
            return "Replaced defeated creature";
        }

        protected override BaseEffect DoCopy()
        {
            return new ReplaceDefeatedCreatureEffect(Params) { CreaturePath = CreaturePath };
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            CreaturePath = ((ReplaceDefeatedCreatureEffect)Copy).CreaturePath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The path of the creature used as the replacement.")]
        [DefaultValue("")]
        public string CreaturePath
        {
            get
            {
                return _CreaturePath;
            }
            set
            {
                _CreaturePath = value;
            }
        }

        #endregion
    }
}
