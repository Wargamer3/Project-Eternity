using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The powers of Dark Cloud's weapons and the moments of the dungeon at which those of the weapon in hand run. The powers of the first files come from
    /// the fan patch Dark Cloud Enhanced (CustomEffects.cs).
    /// </summary>
    public class WeaponPowers
    {
        public readonly WeaponPowerContext Context;
        private readonly Dictionary<string, WeaponPower> DicPowerByName;

        /// <summary>
        /// Whether the powers work: the player can turn them off.
        /// </summary>
        public bool IsOn;

        public WeaponPowers(List<string> ListLoadError)
        {
            WeaponPowerParams Params = new WeaponPowerParams();
            Context = Params.GlobalContext;
            DicPowerByName = new Dictionary<string, WeaponPower>();
            IsOn = true;
            if (!Directory.Exists(BrightSkyContent.WeaponEffectsPath))
            {
                ListLoadError.Add("Missing " + BrightSkyContent.WeaponEffectsPath);
                return;
            }

            foreach (string PowerFilePath in Directory.GetFiles(BrightSkyContent.WeaponEffectsPath, "*" + WeaponEffect.FileExtension))
            {
                DicPowerByName.Add(Path.GetFileNameWithoutExtension(PowerFilePath), new WeaponPower(PowerFilePath, Params));
            }
        }

        /// <summary>
        /// What the menus say about a weapon: its powers when they work and have something to say, else its own description.
        /// </summary>
        public string GetDescription(OwnedWeapon ShownWeapon)
        {
            string Description = string.Empty;
            if (IsOn)
            {
                foreach (string PowerName in ShownWeapon.ListEffectName)
                {
                    WeaponPower NamedPower;
                    if (DicPowerByName.TryGetValue(PowerName, out NamedPower) && NamedPower.Description.Length > 0)
                    {
                        Description = (Description + " " + NamedPower.Description).Trim();
                    }
                }
            }

            if (Description.Length == 0)
            {
                return ShownWeapon.Definition.Description;
            }

            return Description;
        }

        /// <summary>
        /// The damage of a blow or a shot that starts.
        /// </summary>
        public int GetAttackDamage(DungeonPlayer User, int Damage)
        {
            Context.Damage = Damage;
            Activate(User, WeaponPowerRequirement.AttackName);
            return (int)Context.Damage;
        }

        /// <summary>
        /// The weapon hurt a monster for this damage; ListMonster are those awake around.
        /// </summary>
        public void HurtMonster(DungeonPlayer User, DungeonMonster Target, List<DungeonMonster> ListMonster, int Damage, int HitId)
        {
            Context.Target = Target;
            Context.ListMonster = ListMonster;
            Context.Damage = Damage;
            Context.HitId = HitId;
            Activate(User, WeaponPowerRequirement.DamageDealtName);
        }

        public void DefeatMonster(DungeonPlayer User, DungeonMonster Target)
        {
            Context.Target = Target;
            Activate(User, WeaponPowerRequirement.MonsterDefeatedName);
        }

        /// <summary>
        /// A tick with the weapon in hand, after the player's own. ChargeDamage is what a full charge does without its powers.
        /// </summary>
        public void Step(DungeonPlayer User, List<DungeonPlayer> ListAlly, int ChargeDamage)
        {
            Context.ListAlly = ListAlly;
            ++User.PowerTicks;
            Activate(User, WeaponPowerRequirement.HeldName);
            if (User.OverchargeTicks > 0)
            {
                Context.Damage = ChargeDamage;
                Activate(User, WeaponPowerRequirement.ChargeHeldName);
            }

            if (User.WasHurt)
            {
                User.WasHurt = false;
                Activate(User, WeaponPowerRequirement.HurtName);
            }
        }

        /// <summary>
        /// How many more of an attachment just found the weapon gives.
        /// </summary>
        public int GetCopyCount(DungeonPlayer User, Attachment FoundAttachment)
        {
            Context.FoundAttachment = FoundAttachment;
            Context.CopyCount = 0;
            Activate(User, WeaponPowerRequirement.AttachmentFoundName);
            return Context.CopyCount;
        }

        /// <summary>
        /// What a magic circle does to the one who holds the weapon.
        /// </summary>
        public DungeonTrapCircle.TrapCircleKinds GetCircleKind(DungeonPlayer User, DungeonTrapCircle.TrapCircleKinds Kind)
        {
            Context.CircleKind = Kind;
            Activate(User, WeaponPowerRequirement.CircleSteppedName);
            return Context.CircleKind;
        }

        /// <summary>
        /// Whether the weapon opens the doors of this key, by the key's path.
        /// </summary>
        public bool OpensDoor(DungeonPlayer User, string KeyName)
        {
            Context.KeyName = KeyName;
            Context.IsDoorOpened = false;
            Activate(User, WeaponPowerRequirement.DoorName);
            return Context.IsDoorOpened;
        }

        private void Activate(DungeonPlayer User, string RequirementName)
        {
            if (!IsOn)
            {
                return;
            }

            Context.User = User;
            foreach (string PowerName in User.Weapon.ListEffectName)
            {
                WeaponPower NamedPower;
                if (DicPowerByName.TryGetValue(PowerName, out NamedPower))
                {
                    NamedPower.Activate(RequirementName);
                }
            }
        }
    }
}
