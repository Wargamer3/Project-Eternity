using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One character of a Dark Cloud 2 party on the floor (the game's CBattleCharaInfo kept per character): its file, its model, its action
    /// script, the weapons in its hands, the other weapons of its folder in its bag, and its life while its partner walks the floor. The ridepod
    /// also has the models of the parts hung from its legs, in its file's order.
    /// </summary>
    public class ActionPartyMember
    {
        /// <summary>
        /// The character with the motions of the weapon in its main hand (GetMainCharaModelName).
        /// </summary>
        public PlayerCharacter Character;

        /// <summary>
        /// The character with its first motions, which the scenes play whatever its weapon.
        /// </summary>
        public readonly PlayerCharacter SceneCharacter;

        /// <summary>
        /// The character with the motions of each other kind of main weapon, by the weapon's action code.
        /// </summary>
        public readonly Dictionary<int, PlayerCharacter> DicCharacterByActionCode;

        /// <summary>
        /// The character's model; the ridepod's changes with the legs fitted.
        /// </summary>
        public CharacterModel Model;
        public readonly MonsterScript ActionScript;
        public readonly List<OwnedWeapon> ListBagWeapon;
        public readonly List<CharacterModel> ListPartModel;

        /// <summary>
        /// The start of the second weapons' file names (Max's guns wg, Monica's armlets wr), taken from the one the character starts with.
        /// </summary>
        public readonly string SubWeaponFileStart;

        public OwnedWeapon HeldMainWeapon;
        public OwnedWeapon HeldSubWeapon;

        /// <summary>
        /// The ridepod's legs and body (robo_data.parts LEG and BODY); its arm is in its main hand and its energy pack in its second. Null for
        /// the others.
        /// </summary>
        public OwnedWeapon HeldLegs;
        public OwnedWeapon HeldBody;

        /// <summary>
        /// CHARA_EQUIP_HEAD, _FEET and _CLOTHES: the items Max or Monica wears, by CostumePiece.Kinds; 0 for the others.
        /// </summary>
        public readonly int[] ArrayWornItem;
        public int HP;

        /// <summary>
        /// What the Fruit of Eden added to the highest life and the Potato Pie or the Witch Parfait to the defence.
        /// </summary>
        public int MaximumHPBonus;
        public int DefenseBonus;

        /// <summary>
        /// The character's conditions (status_attr), which go with it from floor to floor and partner to partner.
        /// </summary>
        public readonly ActionCharacterStatus Status;

        public Weapon MainWeapon
        {
            get
            {
                if (HeldMainWeapon == null)
                {
                    return null;
                }

                return HeldMainWeapon.Definition;
            }
        }

        public Weapon SubWeapon
        {
            get
            {
                if (HeldSubWeapon == null)
                {
                    return null;
                }

                return HeldSubWeapon.Definition;
            }
        }

        /// <summary>
        /// The highest life, with the Fruits of Eden eaten.
        /// </summary>
        public int MaximumHP
        {
            get
            {
                return Character.MaximumHP + MaximumHPBonus;
            }
        }

        /// <summary>
        /// The defence, with the defence foods eaten.
        /// </summary>
        public int Defense
        {
            get
            {
                return Character.Defense + DefenseBonus;
            }
        }

        public ActionPartyMember(PlayerCharacter Character, CharacterModel Model, MonsterScript ActionScript)
        {
            this.Character = Character;
            SceneCharacter = Character;
            DicCharacterByActionCode = new Dictionary<int, PlayerCharacter>();
            this.Model = Model;
            this.ActionScript = ActionScript;
            ListBagWeapon = new List<OwnedWeapon>();
            ListPartModel = new List<CharacterModel>();
            HeldMainWeapon = null;
            HeldSubWeapon = null;
            HeldLegs = null;
            HeldBody = null;
            ArrayWornItem = CostumePiece.GetStartingItems(Character.Number);
            HP = Character.MaximumHP;
            MaximumHPBonus = 0;
            DefenseBonus = 0;
            Status = new ActionCharacterStatus();

            SubWeaponFileStart = string.Empty;
            string SubWeaponName = Path.GetFileName(Character.StartingSubWeaponPath);
            int NameStart = 0;
            while (NameStart < SubWeaponName.Length && !char.IsDigit(SubWeaponName[NameStart]))
            {
                ++NameStart;
            }

            if (NameStart > 0)
            {
                SubWeaponFileStart = SubWeaponName.Substring(0, NameStart);
            }
        }

        /// <summary>
        /// The character with the motions of the weapon now in its main hand.
        /// </summary>
        public PlayerCharacter GetWeaponCharacter()
        {
            PlayerCharacter WeaponCharacter;
            if (HeldMainWeapon != null && DicCharacterByActionCode.TryGetValue(HeldMainWeapon.Definition.ActionCode, out WeaponCharacter))
            {
                return WeaponCharacter;
            }

            return SceneCharacter;
        }

        /// <summary>
        /// Whether a weapon file is one of the character's second weapons.
        /// </summary>
        public bool IsSubWeaponFile(string WeaponPath)
        {
            return SubWeaponFileStart != string.Empty && Path.GetFileName(WeaponPath).StartsWith(SubWeaponFileStart, StringComparison.Ordinal);
        }
    }
}
