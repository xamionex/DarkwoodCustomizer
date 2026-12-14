using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace DarkwoodCustomizer;

[BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
[BepInProcess("Darkwood.exe")]
internal class Plugin : BaseUnityPlugin
{
    public static float LastItemsSaveTime;
    public static bool SaveItems;
    public static float SavedItemsCooldown;
    public static float LastCharactersSaveTime;
    public static bool SaveCharacters;
    public static float SavedCharactersCooldown;
    public static float LastRandomInventoriesSaveTime;
    public static bool SaveRandomInventories;
    public static float SavedRandomInventoriesCooldown;
    public static float LastCharacterEffectsSaveTime;
    public static bool SaveCharacterEffects;
    public static float SavedCharacterEffectsCooldown;
    public static float LastLootSaveTime;
    public static bool SaveLoot;
    public static float SavedLootCooldown;
    public static float LastCraftingRecipesSaveTime;
    public static bool SaveCraftingRecipes;
    public static float SavedCraftingRecipesCooldown;
    public static ManualLogSource Log;
    public static Plugin Instance;
    private static FileSystemWatcher _fileWatcher;
    private static FileSystemWatcher _fileWatcherJson;
    private static FileSystemWatcher _fileWatcherDefaults;

    // Base Plugin Values
    private static readonly string JsonConfigPath = Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Customs");

    private static readonly string DefaultsConfigPath =
        Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "ModDefaults");

    private static ConfigEntry<string> _modVersion;
    public static ConfigEntry<string> ModLanguage;
    public static ConfigEntry<bool> LogDebug;
    public static ConfigEntry<bool> LogWorkbench;
    public static ConfigEntry<bool> AlwaysShowKeyPickers;

    // Items Values
    public static ConfigEntry<bool> UseGlobalStackSize;
    public static ConfigEntry<int> StackResize;
    public static ConfigEntry<bool> UseGlobalMaxDurability;
    public static ConfigEntry<int> MaxDurability;
    public static ConfigEntry<bool> ItemsModification;
    public static ConfigEntry<bool> BearTrapRecovery;
    public static ConfigEntry<bool> BearTrapRecoverySwitch;
    public static ConfigEntry<bool> ChainTrapRecovery;
    public static ConfigEntry<bool> ChainTrapRecoverySwitch;
    public static ConfigEntry<bool> CustomItemsUseDefaults;
    public static ConfigEntry<bool> CustomItemsModification;
    private static readonly string DefaultsCustomItemsPath = Path.Combine(DefaultsConfigPath, "CustomItems.json");
    public static JObject CustomItems;

    public static readonly JObject DefaultCustomItems = JObject.FromObject(new
    {
        exampleItem = new
        {
            note = "This data entry shows all available data of an item you can change",
            note2 = "I recommend reading the wiki on github for more variables you can change",
            hasAmmo = false,
            canBeReloaded = false,
            ammoReloadType = "magazine",
            ammoType = "semi/burst/fullauto/auto/single",
            hasDurability = false,
            maxDurability = 10.0f,
            ignoreDurabilityInValue = true,
            repairable = true,
            requirements = new
            {
                someitemid = 1
            },
            flamethrowerdrag = 0.4f,
            flamethrowercontactDamage = 20,
            damage = 10,
            clipSize = 100,
            value = 100,
            maxAmount = 100,
            stackable = true,
            ExpValue = 100,
            IsExpItem = false,
            rottenItemNote = "This is for mushrooms, as they have different types for their rotten counterpart",
            rottenItem = "mushroom_rotten",
            rottenItemMaxAmount = 100,
            rottenItemStackable = true,
            rottenItemValue = 100,
            rottenItemExpValue = 100,
            rottenItemIsExpItem = true
        },
        weapon_flamethrower_homeMade = new
        {
            ReadMePlease =
                "Welcome to the default CustomItems.json I recommend editing these kind of files with something that has linting, which will tell you if you've made a mistake somewhere, I personally use VSCode.. because that's what I use to code this plugin but you can also use Notepad++",
            note = "This is an example for you, you don't need to add this many data types but you can, if you want",
            note2 =
                "Copy this whole file to Customs/CustomItems.json and change the values, they will take priority over the defaults, note that if defaults are enabled, these will still take effect and yours will just override them",
            note3 =
                "Continuing off of last note, if you want to change just the name, make a copy of this in Customs/CustomItems.json and remove everything except the name and description, and then change them, you'll see that the item still works despite your json having basically nothing in it, that is if defaults are enabled",
            note4 = "If you want to fully disable defaults, do that in Items.cfg",
            note5 =
                "anyway, flamethrower is a bit finnicky and I've made it use ammo instead of durability but it still likes to be funky and will always say 'This item is broken'",
            name = "Flamethrower",
            description =
                "Makeshift flamethrower made with some kind of gun scraps and two tanks strapped to it, I better be careful with this.",
            descriptionandnameNote =
                "The above values override the default game name and description of the item this is assigned to, so you can literally change it to whatever you want",
            descriptionandnameNote2 =
                "You can try this by adding these values to the lantern item and seeing that it will change its name and description",
            iconType = "weapon_flamethrower_military_01",
            iconTypeNote =
                "You can look at ItemLog.log and get icons from items and put them here, if something breaks while making the item, know that it might be this, if nothing works just set this to the items' name",
            fireMode = "fullAuto",
            fireModeNote = "Fire modes: burst, single, semi, auto/fullauto. Single is for singleuse items",
            hasAmmo = true,
            canBeReloaded = true,
            ammoReloadType = "magazine",
            ammoReloadTypeNote =
                "This dictates which type of reload this item does, single or magazine, magazine restores the items max ammo, single restores only 1 ammo in the item",
            ammoType = "gasoline",
            hasDurability = false,
            maxDurability = 100f,
            ignoreDurabilityInValue = true,
            ignoreDurabilityInValueNote =
                "Traders reduce the value of the item if it has a lower durability, this will disable that if it's set to true",
            repairable = true,
            repairableNote = "Whether or not the item can be repaired, in this case, the flamethrower",
            requirements = new
            {
                gasoline = 1
            },
            requirementsNote =
                "This says which items should be used for repairing this one, and how many of those items, and yes, it can have multiple repair requirements, just add a comma and another item below",
            damage = 5,
            flamethrowerdrag = 0.4f,
            flamethrowercontactDamage = 20,
            flamethrowerNote =
                "The above two values are only for flamethrowers, dont expect them to work for other items",
            clipSize = 100,
            clipSizeNote = "The above value sets how much max ammo this item can have",
            value = 100,
            drainDurabilityOnShot = false,
            drainAmmoOnShot = true,
            drainNotes =
                "The two above values dictate whether or not my mod will drain the ammo/durability of this item when its fired, only enable this when the item doesnt do that by default",
            InfiniteAmmo = false,
            InfiniteDurability = false
        },
        weapon_rifle_02_boltAction = new
        {
            iconType = "weapon_rifle_01_boltAction",
            InfiniteAmmo = false
        },
        lantern = new
        {
            hasDurability = true,
            maxDurability = 1200f,
            repairable = true,
            requirements = new
            {
                gasoline = 0.2
            }
        },
        nail = new
        {
            isStackable = true,
            maxAmount = 50
        },
        wood = new
        {
            isStackable = true,
            maxAmount = 50
        }
    });

    // Inventory Resize Values
    public static ConfigEntry<bool> RemoveExcess;

    // Workbench values
    public static ConfigEntry<bool> WorkbenchInventoryModification;
    public static ConfigEntry<float> StorageXOffset;
    public static ConfigEntry<float> StorageZOffset;
    public static ConfigEntry<int> RightSlots;
    public static ConfigEntry<int> DownSlots;

    // Inventory values
    public static ConfigEntry<int> InventoryRightSlots;
    public static ConfigEntry<int> InventoryDownSlots;
    public static ConfigEntry<bool> InventorySlots;

    // Hotbar values
    public static ConfigEntry<int> HotbarRightSlots;
    public static ConfigEntry<int> HotbarDownSlots;
    public static ConfigEntry<bool> HotbarSlots;

    // Trader values
    public static ConfigEntry<bool> TraderSlots;
    public static ConfigEntry<int> TraderRightSlots;
    public static ConfigEntry<int> TraderDownSlots;
    public static ConfigEntry<float> TraderInventoryXOffset;
    public static ConfigEntry<float> TraderInventoryZOffset;
    public static ConfigEntry<float> TraderSellXOffset;
    public static ConfigEntry<float> TraderSellZOffset;
    public static ConfigEntry<float> TraderBuyXOffset;
    public static ConfigEntry<float> TraderBuyZOffset;
    public static ConfigEntry<float> TraderCloseXOffset;
    public static ConfigEntry<float> TraderCloseZOffset;

    // Crafting values
    public static ConfigEntry<bool> CraftingModification;
    public static ConfigEntry<float> CraftingXOffset;
    public static ConfigEntry<float> CraftingZOffset;
    public static ConfigEntry<int> CraftingRightSlots;
    public static ConfigEntry<int> CraftingDownSlots;
    public static ConfigEntry<bool> FreeCrafting;
    public static ConfigEntry<bool> CraftingRecipesModification;
    public static ConfigEntry<bool> CustomCraftingRecipesUseDefaults;
    public static ConfigEntry<bool> CraftingUnusedContinue;

    public static string DefaultsCustomCraftingRecipesPath =
        Path.Combine(DefaultsConfigPath, "CustomCraftingRecipes.json");

    public static JObject CustomCraftingRecipes;

    public static JObject DefaultCustomCraftingRecipes = JObject.FromObject(new
    {
        spring = new
        {
            enabled = true,
            replace = true,
            requiredlevel = 2,
            resource = "spring",
            givesamount = 1,
            requirements = new
            {
                junk = 1,
                wire = 2
            }
        },
        ammo_clip_mediumCal = new
        {
            enabled = true,
            replace = true,
            requiredlevel = 3,
            resource = "ammo_clip_mediumCal",
            givesamount = 1,
            requirements = new
            {
                ammo_single_mediumCal = 10,
                spring = 1,
                junk = 2
            }
        },
        ammo_clip_smallCal = new
        {
            enabled = true,
            replace = true,
            requiredlevel = 3,
            resource = "ammo_clip_smallCal",
            givesamount = 1,
            requirements = new
            {
                ammo_single_mediumCal = 2,
                spring = 1,
                junk = 5
            }
        },
        ammo_single_mediumCal = new
        {
            enabled = true,
            replace = true,
            requiredlevel = 4,
            resource = "ammo_single_mediumCal",
            givesamount = 2,
            requirements = new
            {
                pipe_metal = 1,
                junk = 2
            }
        },
        knife = new
        {
            enabled = true,
            replace = true,
            requiredlevel = 2,
            resource = "knife",
            givesamount = 1,
            requirements = new
            {
                junk = 1,
                wood = 1,
                stone = 1,
                nail = 1
            }
        },
        weapon_flamethrower_homeMade = new
        {
            enabled = true,
            replace = true,
            requiredlevel = 4,
            resource = "weapon_flamethrower_homeMade",
            givesamount = 1,
            requirements = new
            {
                firecraft_weaponParts = 2,
                gasoline = 2
            }
        },
        weapon_submachine_01_full = new
        {
            enabled = true,
            replace = true,
            requiredlevel = 4,
            resource = "weapon_submachine_01_full",
            givesamount = 1,
            requirements = new
            {
                pipe_metal = 1,
                firecraft_weaponParts = 2,
                ammo_clip_smallCal = 1
            }
        },
        weapon_pistol_01_pellet = new
        {
            enabled = true,
            replace = true,
            requiredlevel = 3,
            resource = "weapon_pistol_01_pellet",
            givesamount = 1,
            requirements = new
            {
                pipe_metal = 1,
                firecraft_weaponParts = 1,
                ammo_single_pellet = 1
            }
        },
        weapon_assault_01_burst = new
        {
            enabled = true,
            replace = true,
            requiredlevel = 4,
            resource = "weapon_assault_01_burst",
            givesamount = 1,
            requirements = new
            {
                pipe_metal = 2,
                firecraft_weaponParts = 2,
                ammo_clip_mediumCal = 1
            }
        },
        ammo_single_pellet = new
        {
            enabled = true,
            replace = true,
            requiredlevel = 4,
            resource = "ammo_single_pellet",
            givesamount = 8,
            requirements = new
            {
                ammo_clip_smallCal = 1
            }
        }
    });

    // Character Values
    public static ConfigEntry<bool> CharacterModification;
    public static JObject CustomCharacters;

    // Character Effects
    public static ConfigEntry<bool> CharacterEffectsModification;
    public static JObject CharacterEffects;
    public static ConfigEntry<string> EffectManagerEffectType;
    public static ConfigEntry<float> EffectManagerEffectDuration;
    public static ConfigEntry<float> EffectManagerEffectModifier;
    public static ConfigEntry<float> EffectManagerEffectInterval;
    public static ConfigEntry<bool> EffectManagerApplyEffect;
    public static ConfigEntry<bool> EffectManagerRemoveEffect;
    public static ConfigEntry<bool> EffectManagerRemoveAllEffects;

    // Player Values
    public static ConfigEntry<bool> PlayerModification;
    public static ConfigEntry<float> PlayerFOV;
    public static ConfigEntry<bool> PlayerFOVNightOnly;
    public static ConfigEntry<float> PlayerSight;
    public static ConfigEntry<float> PlayerFarSight;
    public static ConfigEntry<bool> PlayerCantGetInterrupted;

    // Player Stamina Values
    public static ConfigEntry<float> PlayerMaxStamina;
    public static ConfigEntry<float> PlayerStaminaRunDrain;
    public static ConfigEntry<float> PlayerStaminaRegen;
    public static ConfigEntry<bool> PlayerInfiniteStamina;
    public static ConfigEntry<bool> PlayerInfiniteStaminaEffect;

    // Player Health Values
    public static ConfigEntry<float> PlayerMaxHealth;
    public static ConfigEntry<float> PlayerHealthRegenInterval;
    public static ConfigEntry<float> PlayerHealthRegenModifier;
    public static ConfigEntry<float> PlayerHealthRegenValue;
    public static ConfigEntry<bool> PlayerGodmode;
    public static ConfigEntry<bool> PlayerNoclip;
    public static ConfigEntry<bool> PlayerInvisible;
    public static ConfigEntry<bool> PlayerSeeBehindWalls;

    // Player Speed Values
    public static ConfigEntry<float> PlayerWalkSpeed;
    public static ConfigEntry<float> PlayerRunSpeed;
    public static ConfigEntry<float> PlayerRunSpeedModifier;

    // Player Skills Values
    public static ConfigEntry<bool> PlayerSkillsModification;
    public static ConfigEntry<bool> PlayerSkillEagleEye;
    public static ConfigEntry<bool> PlayerSkillMoth;
    public static ConfigEntry<bool> PlayerSkillNavigator;
    public static ConfigEntry<bool> PlayerSkillMushroomHealing;
    public static ConfigEntry<bool> PlayerSkillAcidBlood;
    public static ConfigEntry<bool> PlayerSkillThirdEye;
    public static ConfigEntry<bool> PlayerSkillRunner;
    public static ConfigEntry<bool> PlayerSkillCarefulStep;
    public static ConfigEntry<bool> PlayerSkillAppetite;
    public static ConfigEntry<bool> PlayerSkillScream;
    public static ConfigEntry<bool> PlayerSkillAdrenaline;
    public static ConfigEntry<bool> PlayerSkillVitality;
    public static ConfigEntry<bool> PlayerSkillChameleon;
    public static ConfigEntry<bool> PlayerSkillShadows;
    public static ConfigEntry<bool> PlayerSkillPoisonVulnerability;
    public static ConfigEntry<bool> PlayerSkillFearful;
    public static ConfigEntry<bool> PlayerSkillWeakLungs;
    public static ConfigEntry<bool> PlayerSkillWeakness;
    public static ConfigEntry<bool> PlayerSkillWeakRegeneration;
    public static ConfigEntry<bool> PlayerSkillShakyHands;

    // Time values
    public static ConfigEntry<bool> TimeModification;
    public static ConfigEntry<float> DaytimeFlow;
    public static ConfigEntry<float> NighttimeFlow;
    public static ConfigEntry<bool> UseCurrentTime;
    public static ConfigEntry<int> CurrentTime;
    public static ConfigEntry<bool> TimeStop;
    public static ConfigEntry<bool> ResetWell;

    // Generator values
    public static ConfigEntry<bool> GeneratorModification;
    public static ConfigEntry<float> GeneratorModifier;
    public static ConfigEntry<bool> GeneratorInfiniteFuel;

    // Camera values
    public static ConfigEntry<bool> CameraModification;
    public static ConfigEntry<float> CameraFoV;
    public static ConfigEntry<bool> CameraDisablePostFX;
    public static ConfigEntry<bool> CameraDisableVignette;

    // Cheats
    public static ConfigEntry<bool> Cheats;
    public static ConfigEntry<string> CheatsGiveItemName;
    public static ConfigEntry<int> CheatsGiveItemAmount;
    public static bool CheatsGiveItem;
    public static ConfigEntry<string> CheatsSpawnCharacterName;
    public static ConfigEntry<bool> CheatsSpawnCharacter;

    // Custom UI
    public static bool UiOpen;
    public static bool ItemSpawnerOpen;
    public static bool EnemySpawnerOpen;
    public static bool EffectManagerOpen;
    public static bool CustomDataOpen;
    public static bool UiManagerOpen;
    public static bool InventoryEditorOpen;

    // Keybinds
    public static ConfigEntry<KeyboardShortcut> KeybindGodmode;
    public static ConfigEntry<KeyboardShortcut> KeybindNoclip;
    public static ConfigEntry<KeyboardShortcut> KeybindStamina;
    public static ConfigEntry<KeyboardShortcut> KeybindTime;
    public static ConfigEntry<KeyboardShortcut> KeybindHud;
    public static ConfigEntry<KeyboardShortcut> CheatsGiveItemKeybind;
    public static ConfigEntry<KeyboardShortcut> KeybindFreeCrafting;
    public static ConfigEntry<KeyboardShortcut> KeybindCustomUi;
    public static ConfigEntry<KeyboardShortcut> KeybindItemSpawner;
    public static ConfigEntry<KeyboardShortcut> KeybindEnemySpawner;
    public static ConfigEntry<KeyboardShortcut> KeybindEffectManager;
    public static ConfigEntry<KeyboardShortcut> KeybindCustomData;
    public static ConfigEntry<KeyboardShortcut> KeybindUiManager;
    public static ConfigEntry<KeyboardShortcut> KeybindSaveCursorPos;
    public static ConfigEntry<KeyboardShortcut> KeybindInventoryEditor;
    public static ConfigEntry<KeyboardShortcut> KeybindInvisible;

    // UI values
    public static ConfigEntry<bool> UIModification;
    public static ConfigEntry<bool> UIDisabled;
    public static ConfigEntry<bool> UIDisabledHealthBar;
    public static ConfigEntry<bool> UIDisabledLives;
    public static ConfigEntry<bool> UIDisabledStaminaBar;
    public static ConfigEntry<bool> UIDisabledSkillbar;

    // Enemies
    public static ConfigEntry<bool> DisableWormSpawn;
    public static ConfigEntry<float> CreatureSpawnChanceNight;
    public static ConfigEntry<float> CreatureSpawnChanceDay;
    public static ConfigEntry<float> CreatureEnemyMultiplierNight;
    public static ConfigEntry<float> CreatureEnemyMultiplierDay;
    public static ConfigEntry<bool> CreaturesKnowPlayerPosition;

    // Random Inventories Values
    public static ConfigEntry<bool> RandomInventoriesModification;
    public static JObject CustomRandomInventories;

    // Loot Values
    public static ConfigEntry<bool> LootModification;
    public static JObject CustomLoot;
    public static ConfigEntry<bool> MushroomRespawn;
    public static ConfigEntry<float> MushroomRespawnTime;
    public static ConfigEntry<bool> MushroomRespawnPerDay;
    public static ConfigEntry<bool> LootRespawn;
    public static ConfigEntry<float> LootRespawnTime;
    public static ConfigEntry<bool> LootRespawnPerDay;

    // Defenses Values
    public static ConfigEntry<bool> DefensesModification;
    public static ConfigEntry<bool> DefensesLogging;
    public static ConfigEntry<bool> BarricadeHealthModification;
    public static ConfigEntry<float> BarricadeHealthMultiplier;
    public static ConfigEntry<bool> BarricadeHealing;
    public static ConfigEntry<float> BarricadeHealInterval;
    public static ConfigEntry<float> BarricadeHealPercent;
    public static ConfigEntry<bool> OnlyPlayerCanDamageBarricades;
    public static ConfigEntry<bool> BearTrapDamageModification;
    public static ConfigEntry<int> BearTrapDamage;
    public static ConfigEntry<bool> BearTrapAutoRecharge;
    public static ConfigEntry<float> BearTrapRechargeTime;
    public static ConfigEntry<bool> ChainTrapDamageModification;
    public static ConfigEntry<int> ChainTrapDamage;
    public static ConfigEntry<bool> ChainTrapAutoRecharge;
    public static ConfigEntry<float> ChainTrapRechargeTime;

    public static string CustomItemsPath => Path.Combine(JsonConfigPath, "CustomItems.json");
    public static string CustomCraftingRecipesPath => Path.Combine(JsonConfigPath, "CustomCraftingRecipes.json");
    public static string CustomCharactersPath => Path.Combine(JsonConfigPath, "CustomCharacters.json");
    public static string CharacterEffectsPath => Path.Combine(JsonConfigPath, "CustomCharacterEffects.json");
    public static string CustomRandomInventoriesPath => Path.Combine(JsonConfigPath, "CustomRandomInventories.json");
    public static string CustomLootPath => Path.Combine(JsonConfigPath, "CustomLoot.json");

    private void Awake()
    {
        Log = Logger;
        Instance = this;
        Localization.Initialize();

        var logItemsPath = Path.Combine(Paths.ConfigPath, "ItemLog.log");
        if (File.Exists(logItemsPath))
            File.Delete(logItemsPath);

        // 1.2.6 migration check
        Migrate126Configs();
        // 1.2.8 migration check
        Migrate128Configs();
        // MISC to Enemies migration check
        MigrateMiscToEnemies();
        // Traps moved from Items to Defenses migration check
        MigrateTrapsToDefenses();

        BepinexBindings();
        MakeDefaults();

        LogDivider();

        var harmony = new Harmony($"{PluginInfo.PluginGuid}");
        harmony.PatchAll(typeof(CamMainPatch));
        Log.LogInfo("Patching in CamMainPatch! (Camera)");
        harmony.PatchAll(typeof(UIPatch));
        Log.LogInfo("Patching in UIPatch! (UI)");
        harmony.PatchAll(typeof(CharacterSpawnerPatch));
        Log.LogInfo("Patching in CharacterSpawnerPatch! (Floor Gore)");
        harmony.PatchAll(typeof(EnemiesPatch));
        Log.LogInfo("Patching in EnemiesPatch! (Enemies)");
        harmony.PatchAll(typeof(CharacterPatch));
        Log.LogInfo("Patching in CharacterPatch! (Soon™️)");
        harmony.PatchAll(typeof(CharacterEffectsPatch));
        Log.LogInfo("Patching in CharacterEffectsPatch! (Eagle Eye, etc.)");
        harmony.PatchAll(typeof(ControllerPatch));
        Log.LogInfo("Patching in ControllerPatch! (Time)");
        harmony.PatchAll(typeof(GeneratorPatch));
        Log.LogInfo("Patching in GeneratorPatch! (Generator Fuel)");
        harmony.PatchAll(typeof(InventoryPatch));
        Log.LogInfo("Patching in InventoryPatch! (Storage)");
        harmony.PatchAll(typeof(InventoryRandomizePatch));
        Log.LogInfo("Patching in InventoryRandomizePatch! (Traders and Loot)");
        harmony.PatchAll(typeof(InvItemClassPatch));
        Log.LogInfo("Patching in InvItemClassPatch! (Items)");
        harmony.PatchAll(typeof(FlamethrowerPatch));
        Log.LogInfo("Patching in FlamethrowerPatch! (Flamethrower Damage)");
        harmony.PatchAll(typeof(ItemPatch));
        Log.LogInfo("Patching in ItemPatch! (beartrap disarm)");
        harmony.PatchAll(typeof(LanguagePatch));
        Log.LogInfo("Patching in LanguagePatch! (Item Names)");
        harmony.PatchAll(typeof(PlayerPatch));
        Log.LogInfo("Patching in PlayerPatch! (Player Update)");
        harmony.PatchAll(typeof(PlayerSkillsPatch));
        Log.LogInfo("Patching in PlayerPatch! (PlayerSkills)");
        harmony.PatchAll(typeof(UpgradeItemMenuPatch));
        Log.LogInfo("Patching in UpgradeItemMenuPatch! (Upgrade Menu)");
        harmony.PatchAll(typeof(WorkbenchPatch));
        Log.LogInfo("Patching in WorkbenchPatch! (Recipes)");
        harmony.PatchAll(typeof(CraftingPatch));
        Log.LogInfo("Patching in CraftingPatch! (Free Crafting)");
        harmony.PatchAll(typeof(DialogueWindowPatch));
        Log.LogInfo("Patching in DialogueWindowPatch! (Trader windows)");
        harmony.PatchAll(typeof(LevelingMenuPatch));
        Log.LogInfo("Patching in LevelingMenuPatch! (Inventory in cooking menu)");
        harmony.PatchAll(typeof(WorldGeneratorPatch));
        Log.LogInfo("Patching in WorldGeneratorPatch! (Bool when game loads)");
        harmony.PatchAll(typeof(DefensesPatch));
        Log.LogInfo("Patching in DefensesPatch! (Defenses)");
        harmony.PatchAll(typeof(CustomUiPatch));
        Log.LogInfo("Patching in CustomUiPatch! (Custom UI)");

        Log.LogInfo($"[{PluginInfo.PluginGuid} v{PluginInfo.PluginVersion}] has fully loaded!");
        LogDivider();

        _fileWatcher = new FileSystemWatcher(Paths.ConfigPath, "*.cfg");
        _fileWatcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName;
        _fileWatcher.Changed += OnFileChanged;
        _fileWatcher.Deleted += OnFileDeleted;
        _fileWatcher.EnableRaisingEvents = true;

        _fileWatcherDefaults = new FileSystemWatcher(DefaultsConfigPath, "*.json");
        _fileWatcherDefaults.NotifyFilter =
            NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName;
        _fileWatcherDefaults.Changed += OnFileChangedDefaults;
        _fileWatcherDefaults.Deleted += OnFileDeleted;
        _fileWatcherDefaults.EnableRaisingEvents = true;

        _fileWatcherJson = new FileSystemWatcher(JsonConfigPath, "*.json");
        _fileWatcherJson.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName;
        _fileWatcherJson.Changed += OnFileChanged;
        _fileWatcherJson.Deleted += OnFileDeleted;
        _fileWatcherJson.EnableRaisingEvents = true;

        // 1.3.3 migration check
        Migrate133Configs();
    }

    public void Update()
    {
        // Drive the hotkey capture while rebinding, and ignore all other keybinds until the new combo is committed or canceled.
        if (CustomUiPatch.IsCapturingHotkey)
        {
            CustomUiPatch.PollHotkeyCapture();
            return;
        }

        if (KeybindGodmode.Value.IsDown())
        {
            PlayerGodmode.Value = !PlayerGodmode.Value;
            Log.LogInfo("Player Godmode toggled!");
        }

        if (KeybindNoclip.Value.IsDown())
        {
            PlayerNoclip.Value = !PlayerNoclip.Value;
            Log.LogInfo("Player Noclip toggled!");
        }

        if (KeybindStamina.Value.IsDown())
        {
            PlayerInfiniteStamina.Value = !PlayerInfiniteStamina.Value;
            Log.LogInfo("Player Infinite Stamina toggled!");
        }

        if (KeybindTime.Value.IsDown())
        {
            TimeStop.Value = !TimeStop.Value;
            Log.LogInfo("Time Stop toggled!");
        }

        if (KeybindHud.Value.IsDown())
        {
            UIDisabled.Value = !UIDisabled.Value;
            Log.LogInfo("Hud toggled!");
        }

        if (CheatsGiveItemKeybind.Value.IsDown()) CheatsGiveItem = true;
        if (KeybindFreeCrafting.Value.IsDown())
        {
            FreeCrafting.Value = !FreeCrafting.Value;
            Log.LogInfo("Free Crafting toggled to: " + FreeCrafting.Value);
        }

        if (KeybindCustomUi.Value.IsDown()) CustomUiPatch.ToggleCustomizerUi();
        if (KeybindItemSpawner.Value.IsDown()) CustomUiPatch.ToggleItemSpawner();
        if (KeybindEnemySpawner.Value.IsDown()) CustomUiPatch.ToggleEnemySpawner();
        if (KeybindEffectManager.Value.IsDown()) CustomUiPatch.ToggleEffectManager();
        if (KeybindCustomData.Value.IsDown()) CustomUiPatch.ToggleCustomData();
        if (KeybindUiManager.Value.IsDown()) CustomUiPatch.ToggleUiManager();
        if (KeybindSaveCursorPos.Value.IsDown()) CustomUiPatch.SaveCursorPosition();
        if (KeybindInventoryEditor.Value.IsDown()) CustomUiPatch.ToggleInventoryEditor();
        if (KeybindInvisible.Value.IsDown())
        {
            PlayerInvisible.Value = !PlayerInvisible.Value;
            Log.LogInfo("Player Invisible toggled to: " + PlayerInvisible.Value);
        }
    }

    public void FixedUpdate()
    {
        DefensesPatch.FixedUpdateTick();
        DefensesPatch.RespawnTick();
        CustomUiPatch.WarmUpStep();
        if (SavedItemsCooldown < 0f) SavedItemsCooldown = 0f;
        else SavedItemsCooldown -= 0.1f;
        if (SavedCharactersCooldown < 0f) SavedCharactersCooldown = 0f;
        else SavedCharactersCooldown -= 0.1f;
        if (SavedRandomInventoriesCooldown < 0f) SavedRandomInventoriesCooldown = 0f;
        else SavedRandomInventoriesCooldown -= 0.1f;
        if (SavedCharacterEffectsCooldown < 0f) SavedCharacterEffectsCooldown = 0f;
        else SavedCharacterEffectsCooldown -= 0.1f;
        if (SavedLootCooldown < 0f) SavedLootCooldown = 0f;
        else SavedLootCooldown -= 0.1f;
        if (SavedCraftingRecipesCooldown < 0f) SavedCraftingRecipesCooldown = 0f;
        else SavedCraftingRecipesCooldown -= 0.1f;
        if (Time.time - LastItemsSaveTime > 0.8f && SaveItems)
        {
            SaveJsonFile(CustomItemsPath, CustomItems);
            LastItemsSaveTime = Time.time;
            SavedItemsCooldown += 1f;
            SaveItems = false;
        }

        if (Time.time - LastRandomInventoriesSaveTime > 0.8f && SaveRandomInventories)
        {
            SaveJsonFile(CustomRandomInventoriesPath, CustomRandomInventories);
            LastRandomInventoriesSaveTime = Time.time;
            SavedRandomInventoriesCooldown += 1f;
            SaveRandomInventories = false;
        }

        if (Time.time - LastCharactersSaveTime > 0.8f && SaveCharacters)
        {
            SaveJsonFile(CustomCharactersPath, CustomCharacters);
            LastCharactersSaveTime = Time.time;
            SavedCharactersCooldown += 1f;
            SaveCharacters = false;
        }

        if (Time.time - LastCharacterEffectsSaveTime > 0.8f && SaveCharacterEffects)
        {
            SaveJsonFile(CharacterEffectsPath, CharacterEffects);
            LastCharacterEffectsSaveTime = Time.time;
            SavedCharacterEffectsCooldown += 1f;
            SaveCharacterEffects = false;
        }

        if (Time.time - LastLootSaveTime > 0.8f && SaveLoot)
        {
            SaveJsonFile(CustomLootPath, CustomLoot);
            LastLootSaveTime = Time.time;
            SavedLootCooldown += 1f;
            SaveLoot = false;
        }

        if (Time.time - LastCraftingRecipesSaveTime > 0.8f && SaveCraftingRecipes)
        {
            SaveJsonFile(CustomCraftingRecipesPath, CustomCraftingRecipes);
            LastCraftingRecipesSaveTime = Time.time;
            SavedCraftingRecipesCooldown += 1f;
            SaveCraftingRecipes = false;
        }
    }

    public void OnGUI()
    {
        CustomUiPatch.DrawUi();
    }

    private ConfigEntry<T> BindLocalized<T>(string section, string key, T defaultValue,
        ConfigurationManagerAttributes attributes = null, AcceptableValueBase acceptableValues = null)
    {
        attributes ??= new ConfigurationManagerAttributes();
        Localization.ApplyConfigAttributes(attributes, section, key);
        return Config.Bind(section, key, defaultValue,
            new ConfigDescription(Localization.EnglishConfigDescription(section, key), acceptableValues, attributes));
    }

    private void BepinexBindings()
    {
        // ReSharper disable RedundantAssignment
        var i = 255;
        // Base Plugin
        BindLocalized("!Mod", "Thank you", "<3", new ConfigurationManagerAttributes { Order = i -= 1 });
        _modVersion = BindLocalized("!Mod", "Version", PluginInfo.PluginVersion, new ConfigurationManagerAttributes { Order = i -= 1 });
        ModLanguage = BindLocalized("!Mod", "Language", Localization.AutoLanguageValue,
            new ConfigurationManagerAttributes { Order = i -= 1 },
            new AcceptableValueList<string>(Localization.LanguageOptions));
        ModLanguage.SettingChanged += (_, _) => Localization.Reload();
        LogDebug = BindLocalized("!Mod", "Enable Debug Logs", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        BindLocalized("!Mod", "Enable Json Reload Messages", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BindLocalized("!Mod", "Enable Debug Logs for Items", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BindLocalized("!Mod", "Enable Debug Logs for Characters", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        LogWorkbench = BindLocalized("!Mod", "Enable Debug Logs for Workbench", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        AlwaysShowKeyPickers = BindLocalized("!Mod", "Always Show Key Pickers", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        _modVersion.Value = PluginInfo.PluginVersion;
        Config.Save();

        // Items
        ItemsModification = BindLocalized("Items", "Enable Section", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        UseGlobalStackSize = BindLocalized("Items", "Enable Global Stack Size", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        StackResize = BindLocalized("Items", "Global Stack Resize", 50, new ConfigurationManagerAttributes { Order = i -= 1 });
        UseGlobalMaxDurability = BindLocalized("Items", "Enable Global Max Durability", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        MaxDurability = BindLocalized("Items", "Global Max Durability", 100, new ConfigurationManagerAttributes { Order = i -= 1 });
        CustomItems = (JObject)GetJsonConfig(CustomItemsPath, new JObject());
        CustomItemsUseDefaults = BindLocalized("Items", "Load Mod Defaults First", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        // Custom items loading has its own section so it can be toggled separately from the items section
        CustomItemsModification = BindLocalized("CustomItems", "Enable Section", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        BindLocalized("CustomItems", "Note", "ReadMePlease", new ConfigurationManagerAttributes { Order = i -= 1 });

        // Inventories
        RemoveExcess = BindLocalized("Inventories", "Remove Excess Slots", true, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Workbench
        WorkbenchInventoryModification = BindLocalized("Inventories", "Enable Workbench Modification", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        StorageXOffset = BindLocalized("Inventories", "Storage X Offset", 150f, new ConfigurationManagerAttributes { Order = i -= 1 });
        StorageZOffset = BindLocalized("Inventories", "Storage Z Offset", -100f, new ConfigurationManagerAttributes { Order = i -= 1 });
        RightSlots = BindLocalized("Inventories", "Workbench Right Slots", 12, new ConfigurationManagerAttributes { Order = i -= 1 });
        DownSlots = BindLocalized("Inventories", "Workbench Down Slots", 9, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Inventory
        InventorySlots = BindLocalized("Inventories", "Enable Inventory Modification", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        InventoryRightSlots = BindLocalized("Inventories", "Inventory Right Slots", 2, new ConfigurationManagerAttributes { Order = i -= 1 });
        InventoryDownSlots = BindLocalized("Inventories", "Inventory Down Slots", 9, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Hotbar
        HotbarSlots = BindLocalized("Inventories", "Enable Hotbar Modification", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        HotbarRightSlots = BindLocalized("Inventories", "Hotbar Right Slots", 1, new ConfigurationManagerAttributes { Order = i -= 1 });
        HotbarDownSlots = BindLocalized("Inventories", "Hotbar Down Slots", 6, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Trader
        TraderSlots = BindLocalized("Inventories", "Enable Trader Modification", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        TraderRightSlots = BindLocalized("Inventories", "Trader Right Slots", 6, new ConfigurationManagerAttributes { Order = i -= 1 });
        TraderDownSlots = BindLocalized("Inventories", "Trader Down Slots", 7, new ConfigurationManagerAttributes { Order = i -= 1 });
        TraderInventoryXOffset = BindLocalized("Inventories", "TraderInventory Window X Offset", 0f, new ConfigurationManagerAttributes { Order = i -= 1 });
        TraderInventoryZOffset = BindLocalized("Inventories", "TraderInventory Window Z Offset", 0f, new ConfigurationManagerAttributes { Order = i -= 1 });
        TraderSellXOffset = BindLocalized("Inventories", "TraderSell Window X Offset", 0f, new ConfigurationManagerAttributes { Order = i -= 1 });
        TraderSellZOffset = BindLocalized("Inventories", "TraderSell Window Z Offset", 0f, new ConfigurationManagerAttributes { Order = i -= 1 });
        TraderBuyXOffset = BindLocalized("Inventories", "TraderBuy Window X Offset", 0f, new ConfigurationManagerAttributes { Order = i -= 1 });
        TraderBuyZOffset = BindLocalized("Inventories", "TraderBuy Window Z Offset", 0f, new ConfigurationManagerAttributes { Order = i -= 1 });
        TraderCloseXOffset = BindLocalized("Inventories", "TraderClose Button X Offset", 0f, new ConfigurationManagerAttributes { Order = i -= 1 });
        TraderCloseZOffset = BindLocalized("Inventories", "TraderClose Button Z Offset", 0f, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Crafting
        CraftingModification = BindLocalized("Inventories", "Enable Crafting Modification", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        CraftingXOffset = BindLocalized("Inventories", "Crafting Window X Offset", 1000f, new ConfigurationManagerAttributes { Order = i -= 1 });
        CraftingZOffset = BindLocalized("Inventories", "Crafting Window Z Offset", -100f, new ConfigurationManagerAttributes { Order = i -= 1 });
        CraftingRightSlots = BindLocalized("Inventories", "Crafting Window Right Slots", 7, new ConfigurationManagerAttributes { Order = i -= 1 });
        CraftingDownSlots = BindLocalized("Inventories", "Crafting Window Down Slots", 7, new ConfigurationManagerAttributes { Order = i -= 1 });
        FreeCrafting = BindLocalized("Crafting", "Enable Free Crafting", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        CustomCraftingRecipes = (JObject)GetJsonConfig(CustomCraftingRecipesPath, new JObject());
        CraftingRecipesModification = BindLocalized("Crafting", "Enable Crafting Recipes Modification", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        CustomCraftingRecipesUseDefaults = BindLocalized("Crafting", "Load Mod Defaults First", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        CraftingUnusedContinue = BindLocalized("Crafting", "Try to load unused items", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BindLocalized("Crafting", "Note1", "okay", new ConfigurationManagerAttributes { Order = i -= 1 });
        BindLocalized("Crafting", "Note2", "okay", new ConfigurationManagerAttributes { Order = i -= 1 });

        // Character
        CharacterModification = BindLocalized("Characters", "Enable Section", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BindLocalized("Characters", "Note", "ReadMePlease", new ConfigurationManagerAttributes { Order = i -= 1 });
        CustomCharacters = (JObject)GetJsonConfig(CustomCharactersPath, new JObject());

        // Character Effects
        CharacterEffectsModification = BindLocalized("Effects", "Enable Section", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        BindLocalized("Effects", "Note", "ReadMePlease", new ConfigurationManagerAttributes { Order = i -= 1 });
        CharacterEffects = (JObject)GetJsonConfig(CharacterEffectsPath, new JObject());
        EffectManagerEffectType = BindLocalized("Effects", "Effect Type", "speed", new ConfigurationManagerAttributes { Order = i -= 1 });
        EffectManagerEffectDuration = BindLocalized("Effects", "Effect Duration", 60f, new ConfigurationManagerAttributes { Order = i -= 1 });
        EffectManagerEffectModifier = BindLocalized("Effects", "Effect Modifier", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });
        EffectManagerEffectInterval = BindLocalized("Effects", "Effect Interval", 0f, new ConfigurationManagerAttributes { Order = i -= 1 });
        EffectManagerApplyEffect = BindLocalized("Effects", "Apply Effect", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        EffectManagerRemoveEffect = BindLocalized("Effects", "Remove Effect", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        EffectManagerRemoveAllEffects = BindLocalized("Effects", "Remove All Effects", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Player
        PlayerModification = BindLocalized("Player", "Enable Section", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerFOV = BindLocalized("Player", "Player FoV", 90f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerFOVNightOnly = BindLocalized("Player", "Player FoV at Night Only", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerSight = BindLocalized("Player", "Player Sight Distance", 3.4f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerFarSight = BindLocalized("Player", "Player Eagle Eye Distance", 5.2f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerCantGetInterrupted = BindLocalized("Player", "Cant Get Interrupted", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Player Stamina
        PlayerMaxStamina = BindLocalized("Player", "Max Stamina", 100f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerStaminaRunDrain = BindLocalized("Player", "Stamina Drain Value", 8.5f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerStaminaRegen = BindLocalized("Player", "Stamina Regen Value", 30f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerInfiniteStamina = BindLocalized("Player", "Infinite Stamina", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerInfiniteStaminaEffect = BindLocalized("Player", "Infinite Stamina Effect", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Player Health
        PlayerMaxHealth = BindLocalized("Player", "Max Health", 100f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerHealthRegenInterval = BindLocalized("Player", "Health Regen Interval", 5f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerHealthRegenValue = BindLocalized("Player", "Health Regen Value", 0f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerHealthRegenModifier = BindLocalized("Player", "Health Regen Modifier", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerGodmode = BindLocalized("Player", "Enable Godmode", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerNoclip = BindLocalized("Player", "Enable Noclip", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerInvisible = BindLocalized("Player", "Invisible", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerSeeBehindWalls = BindLocalized("Player", "Can see behind walls", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Player Speed
        PlayerWalkSpeed = BindLocalized("Player", "Walk Speed", 7.5f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerRunSpeed = BindLocalized("Player", "Run Speed", 15f, new ConfigurationManagerAttributes { Order = i -= 1 });
        PlayerRunSpeedModifier = BindLocalized("Player", "Run Speed Modifier", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Player Skills
        PlayerSkillsModification = BindLocalized("Skills", "Enable modification of skills", false, new ConfigurationManagerAttributes { Order = i-- });
        BindLocalized("Skills", "README", "VERY IMPORTANT READ HOVER TEXT", new ConfigurationManagerAttributes { Order = i -= 1 });

        PlayerSkillEagleEye = BindLocalized("Skills - Tier 1 - Positive", "Enable Eagle Eye", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillMoth = BindLocalized("Skills - Tier 1 - Positive", "Enable Moth", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillNavigator = BindLocalized("Skills - Tier 1 - Positive", "Enable Navigator", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillMushroomHealing = BindLocalized("Skills - Tier 1 - Positive", "Enable Mushroom Healing", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillAcidBlood = BindLocalized("Skills - Tier 2 - Positive", "Enable Acid Blood", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillThirdEye = BindLocalized("Skills - Tier 2 - Positive", "Enable Third Eye", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillRunner = BindLocalized("Skills - Tier 2 - Positive", "Enable Runner", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillCarefulStep = BindLocalized("Skills - Tier 3 - Positive", "Enable Careful Step", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillAppetite = BindLocalized("Skills - Tier 3 - Positive", "Enable Appetite", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillScream = BindLocalized("Skills - Tier 3 - Positive", "Enable Scream", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillAdrenaline = BindLocalized("Skills - Tier 4 - Positive", "Enable Adrenaline", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillVitality = BindLocalized("Skills - Tier 4 - Positive", "Enable Vitality", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillChameleon = BindLocalized("Skills - Tier 4 - Positive", "Enable Chameleon", false, new ConfigurationManagerAttributes { Order = i-- });

        PlayerSkillShadows = BindLocalized("Skills - Tier 1 - Negative", "Enable Shadows", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillPoisonVulnerability = BindLocalized("Skills - Tier 2 - Negative", "Enable Poison Vulnerability", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillFearful = BindLocalized("Skills - Tier 2 - Negative", "Enable Fearful", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillWeakLungs = BindLocalized("Skills - Tier 2 - Negative", "Enable Weak Lungs", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillWeakness = BindLocalized("Skills - Tier 2 - Negative", "Enable Weakness", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillWeakRegeneration = BindLocalized("Skills - Tier 3 - Negative", "Enable Weak Regeneration", false, new ConfigurationManagerAttributes { Order = i-- });
        PlayerSkillShakyHands = BindLocalized("Skills - Tier 3 - Negative", "Enable Shaky Hands", false, new ConfigurationManagerAttributes { Order = i-- });

        // Time
        TimeModification = BindLocalized("Time", "Enable Section", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        DaytimeFlow = BindLocalized("Time", "Daytime Flow", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });
        NighttimeFlow = BindLocalized("Time", "Nighttime Flow", 0.75f, new ConfigurationManagerAttributes { Order = i -= 1 });
        UseCurrentTime = BindLocalized("Time", "Set Time", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        CurrentTime = BindLocalized("Time", "Set Current Time", 1, new ConfigurationManagerAttributes { Order = i -= 1 });
        TimeStop = BindLocalized("Time", "Stop Time", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        ResetWell = BindLocalized("Time", "Reset Well", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Generator
        GeneratorModification = BindLocalized("Generator", "Enable Section", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        GeneratorModifier = BindLocalized("Generator", "Generator Modifier", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });
        GeneratorInfiniteFuel = BindLocalized("Generator", "Generator Infinite Fuel", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Camera
        CameraModification = BindLocalized("Camera", "Enable Section", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        CameraFoV = BindLocalized("Camera", "Camera Zoom Factor", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });
        CameraDisablePostFX = BindLocalized("Camera", "Disable Post FX", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        CameraDisableVignette = BindLocalized("Camera", "Disable Vignette", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Cheats
        Cheats = BindLocalized("Cheats", "Enable Section", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        CheatsGiveItemName = BindLocalized("Cheats", "Give Item with Name", "", new ConfigurationManagerAttributes { Order = i -= 1 });
        CheatsGiveItemAmount = BindLocalized("Cheats", "Give Item Amount", 1, new ConfigurationManagerAttributes { Order = i -= 1 });
        CheatsGiveItemKeybind =
            BindLocalized("Cheats", "Give Item Button", new KeyboardShortcut(KeyCode.G, KeyCode.LeftControl));
        CheatsSpawnCharacterName = BindLocalized("Cheats", "Spawn Character with Name", "", new ConfigurationManagerAttributes { Order = i -= 1 });
        CheatsSpawnCharacter = BindLocalized("Cheats", "Spawn Character", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // UI
        UIModification = BindLocalized("UI", "Enable Section", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        UIDisabled = BindLocalized("UI", "Disable UI/HUD", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        UIDisabledHealthBar = BindLocalized("UI", "Disable Healthbar", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        UIDisabledLives = BindLocalized("UI", "Disable Lives", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        UIDisabledStaminaBar = BindLocalized("UI", "Disable Staminabar", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        UIDisabledSkillbar = BindLocalized("UI", "Disable Skillbar (current effects)", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Enemies
        DisableWormSpawn = BindLocalized("Enemies", "Disable Night Floor Gore (Requires Save Reload)", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        CreatureSpawnChanceNight = BindLocalized("Enemies", "Creature Spawn Chance During Nighttime", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });
        CreatureSpawnChanceDay = BindLocalized("Enemies", "Creature Spawn Chance During Daytime", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });
        CreatureEnemyMultiplierNight = BindLocalized("Enemies", "Creature Enemy Multiplier During Nighttime", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });
        CreatureEnemyMultiplierDay = BindLocalized("Enemies", "Creature Enemy Multiplier During Daytime", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });
        CreaturesKnowPlayerPosition = BindLocalized("Enemies", "Creatures always know where player is", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Keybinds
        KeybindGodmode = BindLocalized("Hotkeys", "Toggle Godmode", new KeyboardShortcut(KeyCode.G, KeyCode.LeftShift));
        KeybindNoclip = BindLocalized("Hotkeys", "Toggle Noclip", new KeyboardShortcut(KeyCode.N, KeyCode.LeftShift));
        KeybindStamina = BindLocalized("Hotkeys", "Toggle Infinite Stamina", new KeyboardShortcut(KeyCode.H, KeyCode.LeftShift));
        KeybindTime = BindLocalized("Hotkeys", "Toggle Time Stop", new KeyboardShortcut(KeyCode.T, KeyCode.LeftShift));
        KeybindHud = BindLocalized("Hotkeys", "Toggle HUD/UI", new KeyboardShortcut(KeyCode.P));
        KeybindFreeCrafting = BindLocalized("Hotkeys", "Toggle Free Crafting", new KeyboardShortcut(KeyCode.F, KeyCode.LeftControl));
        KeybindCustomUi = BindLocalized("Hotkeys", "Open Customizer UI", new KeyboardShortcut(KeyCode.F2));
        KeybindItemSpawner = BindLocalized("Hotkeys", "Open Item Spawner", new KeyboardShortcut(KeyCode.F3));
        KeybindEnemySpawner = BindLocalized("Hotkeys", "Open Enemy Spawner", new KeyboardShortcut(KeyCode.F4));
        KeybindEffectManager = BindLocalized("Hotkeys", "Open Effect Manager", new KeyboardShortcut(KeyCode.F5));
        KeybindCustomData = BindLocalized("Hotkeys", "Open Custom Data", new KeyboardShortcut(KeyCode.F6));
        KeybindUiManager = BindLocalized("Hotkeys", "Open UI Manager", new KeyboardShortcut(KeyCode.F7));
        KeybindSaveCursorPos = BindLocalized("Hotkeys", "Save Cursor Position", new KeyboardShortcut(KeyCode.F4, KeyCode.LeftShift));
        KeybindInventoryEditor = BindLocalized("Hotkeys", "Open Inventory Editor", new KeyboardShortcut(KeyCode.F8));
        KeybindInvisible =
            BindLocalized("Hotkeys", "Toggle Invisible", new KeyboardShortcut(KeyCode.I, KeyCode.LeftShift));

        // CustomRandomInventories
        RandomInventoriesModification = BindLocalized("RandomInventories", "Enable Section", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BindLocalized("RandomInventories", "Note", "ReadMePlease", new ConfigurationManagerAttributes { Order = i -= 1 });
        CustomRandomInventories = (JObject)GetJsonConfig(CustomRandomInventoriesPath, new JObject());

        // CustomLoot
        LootModification = BindLocalized("Loot", "Enable Section", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BindLocalized("Loot", "Note", "ReadMePlease", new ConfigurationManagerAttributes { Order = i -= 1 });
        CustomLoot = (JObject)GetJsonConfig(CustomLootPath, new JObject());
        MushroomRespawn = BindLocalized("Loot", "Enable Mushroom Respawn", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        MushroomRespawnTime = BindLocalized("Loot", "Mushroom Respawn Time", 1440f, new ConfigurationManagerAttributes { Order = i -= 1 });
        MushroomRespawnPerDay = BindLocalized("Loot", "Mushroom Respawn Per Day", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        LootRespawn = BindLocalized("Loot", "Enable Loot Respawn", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        LootRespawnTime = BindLocalized("Loot", "Loot Respawn Time", 1440f, new ConfigurationManagerAttributes { Order = i -= 1 });
        LootRespawnPerDay = BindLocalized("Loot", "Loot Respawn Per Day", false, new ConfigurationManagerAttributes { Order = i -= 1 });

        // Defenses
        DefensesModification = BindLocalized("Defenses", "Enable Section", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        DefensesLogging = BindLocalized("Defenses", "Enable Debug Logs", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BearTrapRecovery = BindLocalized("Defenses", "BearTrap Recovery", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        BearTrapRecoverySwitch = BindLocalized("Defenses", "BearTrap Recover Items", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        ChainTrapRecovery = BindLocalized("Defenses", "ChainTrap Recovery", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        ChainTrapRecoverySwitch = BindLocalized("Defenses", "ChainTrap Recover Items", true, new ConfigurationManagerAttributes { Order = i -= 1 });
        BarricadeHealthModification = BindLocalized("Defenses", "Barricade Health Modification", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BarricadeHealthMultiplier = BindLocalized("Defenses", "Barricade Health Multiplier", 1f, new ConfigurationManagerAttributes { Order = i -= 1 });
        BarricadeHealing = BindLocalized("Defenses", "Enable Barricade Healing", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BarricadeHealInterval = BindLocalized("Defenses", "Barricade Heal Interval", 5f, new ConfigurationManagerAttributes { Order = i -= 1 });
        BarricadeHealPercent = BindLocalized("Defenses", "Barricade Heal Percent", 5f, new ConfigurationManagerAttributes { Order = i -= 1 });
        OnlyPlayerCanDamageBarricades = BindLocalized("Defenses", "Only Player Can Damage Barricades", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BearTrapDamageModification = BindLocalized("Defenses", "Enable BearTrap Damage Modification", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BearTrapDamage = BindLocalized("Defenses", "BearTrap Damage", 0, new ConfigurationManagerAttributes { Order = i -= 1 });
        BearTrapAutoRecharge = BindLocalized("Defenses", "BearTrap Auto Recharge", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        BearTrapRechargeTime = BindLocalized("Defenses", "BearTrap Recharge Time", 30f, new ConfigurationManagerAttributes { Order = i -= 1 });
        ChainTrapDamageModification = BindLocalized("Defenses", "Enable ChainTrap Damage Modification", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        ChainTrapDamage = BindLocalized("Defenses", "ChainTrap Damage", 0, new ConfigurationManagerAttributes { Order = i -= 1 });
        ChainTrapAutoRecharge = BindLocalized("Defenses", "ChainTrap Auto Recharge", false, new ConfigurationManagerAttributes { Order = i -= 1 });
        ChainTrapRechargeTime = BindLocalized("Defenses", "ChainTrap Recharge Time", 30f, new ConfigurationManagerAttributes { Order = i -= 1 });
        // ReSharper restore RedundantAssignment
        Localization.Reload();
    }

    private static void MakeDefaults()
    {
        if (!Directory.Exists(DefaultsConfigPath))
            Directory.CreateDirectory(DefaultsConfigPath);

        var defaultsReadMePath = Path.Combine(DefaultsConfigPath, "ReadMe.txt");
        const string readMeString =
            "This folder is a readonly folder for you to use as a template when creating your own custom things.\nYou are not meant to edit this, just to read\nThe custom json files you can edit are in the DarkwoodCustomizer/Customs folder, not in the ModDefaults folder\nI recommend copying these files and replacing the default values with your own custom ones";
        if (File.Exists(defaultsReadMePath) && !File.ReadAllText(defaultsReadMePath).Equals(readMeString))
            File.Delete(defaultsReadMePath);
        if (!File.Exists(defaultsReadMePath))
            File.WriteAllText(defaultsReadMePath, readMeString);

        if (File.Exists(DefaultsCustomCraftingRecipesPath) && !File.ReadAllText(DefaultsCustomCraftingRecipesPath)
                .Equals(JsonConvert.SerializeObject(DefaultCustomCraftingRecipes, Formatting.Indented)))
            File.Delete(DefaultsCustomCraftingRecipesPath);
        if (!File.Exists(DefaultsCustomCraftingRecipesPath))
            File.WriteAllText(DefaultsCustomCraftingRecipesPath,
                JsonConvert.SerializeObject(DefaultCustomCraftingRecipes, Formatting.Indented));

        if (File.Exists(DefaultsCustomItemsPath) && !File.ReadAllText(DefaultsCustomItemsPath)
                .Equals(JsonConvert.SerializeObject(DefaultCustomItems, Formatting.Indented)))
            File.Delete(DefaultsCustomItemsPath);
        if (!File.Exists(DefaultsCustomItemsPath))
            File.WriteAllText(DefaultsCustomItemsPath,
                JsonConvert.SerializeObject(DefaultCustomItems, Formatting.Indented));
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        //Log.LogInfo($"Trying to reload {e.Name}.");
        switch (e.Name)
        {
            case $"{PluginInfo.PluginGuid}.cfg":
                Config.Reload();
                Localization.Reload();
                GeneratorPatch.RefreshGenerator = true;
                PlayerPatch.RefreshPlayer = true;
                EnemiesPatch.RefreshNightSpawnChance();
                break;
            case "CustomCharacters.json":
                if (SavedCharactersCooldown <= 0f)
                    CustomCharacters = (JObject)GetJsonConfig(CustomCharactersPath, new JObject());
                break;
            case "CustomCharacterEffects.json":
                if (SavedCharactersCooldown <= 0f)
                    CharacterEffects = (JObject)GetJsonConfig(CharacterEffectsPath, new JObject());
                break;
            case "CustomCraftingRecipes.json":
                CustomCraftingRecipes = (JObject)GetJsonConfig(CustomCraftingRecipesPath, new JObject());
                break;
            case "CustomItems.json":
                if (SavedItemsCooldown <= 0f) CustomItems = (JObject)GetJsonConfig(CustomItemsPath, new JObject());
                break;
            case "CustomRandomInventories.json":
                if (SavedRandomInventoriesCooldown <= 0f)
                    CustomRandomInventories = (JObject)GetJsonConfig(CustomRandomInventoriesPath, new JObject());
                break;
            case "CustomLoot.json":
                if (SavedLootCooldown <= 0f) CustomLoot = (JObject)GetJsonConfig(CustomLootPath, new JObject());
                break;
        }
    }

    private void OnFileDeleted(object sender, FileSystemEventArgs e)
    {
        if (e.FullPath.EndsWith(".json"))
            MakeDefaults();
        else if (e.FullPath.EndsWith(".cfg"))
            BepinexBindings();
    }

    private void OnFileChangedDefaults(object sender, FileSystemEventArgs e)
    {
        MakeDefaults();
    }

    public static void LogDivider()
    {
        Log.LogInfo("");
        Log.LogInfo("--------------------------------------------------------------------------------");
        Log.LogInfo("");
    }

    private static object GetJsonConfig(string filePath, JObject defaultJson)
    {
        return CreateNewJsonFile(filePath, defaultJson);
    }

    private static JObject CreateNewJsonFile(string filePath, JObject defaultJson)
    {
        if (File.Exists(filePath))
            try
            {
                var fileContents = File.ReadAllText(filePath);
                var jsonObject = JObject.Parse(fileContents);

                return jsonObject;
            }
            catch (Exception ex)
            {
                var i = 0;
                var newFilePath = filePath;
                while (File.Exists(newFilePath))
                    newFilePath = Path.Combine(Path.GetDirectoryName(filePath) ?? throw new InvalidOperationException(),
                        $"{Path.GetFileNameWithoutExtension(filePath)}_error_{i++}{Path.GetExtension(filePath)}");
                File.Move(filePath, newFilePath);
                Log.LogInfo(
                    $"Error loading JSON file: {ex.Message}, using default config, your config has been renamed to {Path.GetFileName(newFilePath)}");
                return defaultJson;
            }

        var directory = Path.GetDirectoryName(filePath);
        if (!Directory.Exists(directory))
            if (directory != null)
                Directory.CreateDirectory(directory);
        File.WriteAllText(filePath, JsonConvert.SerializeObject(defaultJson, Formatting.Indented));
        Log.LogInfo($"Created {filePath} with default config because it didnt exist.");
        return defaultJson;
    }

    public static void SaveJsonFile(string jsonPath, JObject jsonData)
    {
        var directory = Path.GetDirectoryName(jsonPath);
        if (!Directory.Exists(directory))
            if (directory != null)
                Directory.CreateDirectory(directory);
        File.WriteAllText(jsonPath, JsonConvert.SerializeObject(jsonData, Formatting.Indented));
    }

    private static void Migrate126Configs()
    {
        // 1.2.6 migration check
        // Move JSON files
        var oldJsonPath = Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid);
        var newJsonPath = Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Customs");
        if (!Directory.Exists(newJsonPath)) Directory.CreateDirectory(newJsonPath);
        foreach (var jsonFile in Directory.GetFiles(oldJsonPath, "*.json"))
        {
            var fileName = Path.GetFileName(jsonFile);
            var newJsonFile = Path.Combine(newJsonPath,
                fileName == "CustomCharacters.json" ? fileName + "_ThisIsYourOldConfigFrom1.2.6.json" : fileName);
            if (File.Exists(newJsonFile)) File.Delete(newJsonFile);
            File.Move(jsonFile, newJsonFile);
            Log.LogInfo($"Moved and renamed old JSON file from {jsonFile} to {newJsonFile}");
        }

        // Remove old defaults folders
        string[] oldDefaultsFolders =
        [
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "defaults"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "VanillaDefaults")
        ];
        foreach (var oldDefaultsFolder in oldDefaultsFolders)
        {
            if (!Directory.Exists(oldDefaultsFolder)) continue;
            Directory.Delete(oldDefaultsFolder, true);
            Log.LogInfo($"Deleted old defaults folder at \"{oldDefaultsFolder}\"");
        }
    }


    private static void Migrate128Configs()
    {
        // 1.2.8 migration check
        var oldLanternConfig = Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Lantern.cfg");
        if (File.Exists(oldLanternConfig))
        {
            File.Delete(oldLanternConfig);
            Log.LogInfo($"Deleted old Lantern config file at {oldLanternConfig}");
        }

        var oldDefaultStacksJson = Path.Combine(DefaultsConfigPath, "CustomStacks.json");
        if (File.Exists(oldDefaultStacksJson))
        {
            File.Delete(oldDefaultStacksJson);
            Log.LogInfo($"Old Default CustomStacks Json was deleted at {oldDefaultStacksJson}");
        }

        string newPathConfig;
        var oldStacksConfig = Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "CustomStacks.cfg");
        if (File.Exists(oldStacksConfig))
        {
            newPathConfig = Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid,
                "CustomStacks_Unused_From_128_DeletePlease.cfg");
            File.Move(oldStacksConfig, newPathConfig);
            Log.LogInfo($"Old CustomStacks config can be found at at {newPathConfig}");
        }

        var oldStacksJson = Path.Combine(JsonConfigPath, "CustomStacks.json");
        if (File.Exists(oldStacksJson))
        {
            newPathConfig = Path.Combine(JsonConfigPath, "CustomStacks_Unused_From_128_DeletePlease.json");
            File.Move(oldStacksJson, newPathConfig);
            Log.LogInfo($"Old CustomStacks Json file can be found at {newPathConfig}");
        }
    }

    private static void MigrateMiscToEnemies()
    {
        // 1.6.6 migration check
        // The MISC section was renamed to Enemies, move the old section header so existing values are preserved instead of being reset to defaults
        var configPath = Path.Combine(Paths.ConfigPath, $"{PluginInfo.PluginGuid}.cfg");
        if (!File.Exists(configPath)) return;
        var lines = File.ReadAllLines(configPath);
        var changed = false;
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "[MISC]")
            {
                lines[i] = "[Enemies]";
                changed = true;
            }

            // 1.6.7 renames: the spawn rate options became spawn chance options and
            // the instant aggro option became always know where player is
            if (lines[i].Contains("Creature Spawn Rate During Nighttime"))
            {
                lines[i] = lines[i].Replace("Creature Spawn Rate During Nighttime",
                    "Creature Spawn Chance During Nighttime");
                changed = true;
            }

            if (lines[i].Contains("Creature Spawn Rate During Daytime"))
            {
                lines[i] = lines[i].Replace("Creature Spawn Rate During Daytime",
                    "Creature Spawn Chance During Daytime");
                changed = true;
            }

            if (lines[i].Contains("Creatures will instantly aggro to player"))
            {
                lines[i] = lines[i].Replace("Creatures will instantly aggro to player",
                    "Creatures always know where player is");
                changed = true;
            }
        }

        if (changed)
        {
            File.WriteAllLines(configPath, lines);
            Log.LogInfo("Moved the MISC config section to Enemies and renamed old Enemies options");
        }
    }

    // 1.7.2 migration check: the trap recovery settings moved from the Items section to Defenses.
    // This runs whenever the old keys are still under Items, so it does not depend on the version number (the dev builds of 1.7.2 share it with the release) and it is a no-op once moved.
    private static void MigrateTrapsToDefenses()
    {
        var configPath = Path.Combine(Paths.ConfigPath, $"{PluginInfo.PluginGuid}.cfg");
        if (!File.Exists(configPath)) return;
        var lines = File.ReadAllLines(configPath);

        HashSet<string> trapKeys =
            ["BearTrap Recovery", "BearTrap Recover Items", "ChainTrap Recovery", "ChainTrap Recover Items"];

        // Take the old lines out of the Items section first
        var oldLines = new Dictionary<string, string>();
        var result = new List<string>(lines.Length);
        var inItems = false;
        foreach (var line in lines)
        {
            var trimmed = line.TrimStart();
            if (trimmed.StartsWith("[", StringComparison.Ordinal))
                inItems = trimmed.StartsWith("[Items]", StringComparison.Ordinal);
            var key = inItems ? GetConfigKey(line) : null;
            if (key != null && trapKeys.Contains(key))
            {
                oldLines[key] = line.Trim();
                continue;
            }

            result.Add(line);
        }

        if (oldLines.Count == 0) return;

        // Then put them into the Defenses section, the old value wins over a key that is already there
        var inDefenses = false;
        var replaced = new HashSet<string>();
        var defensesHeader = -1;
        for (var i = 0; i < result.Count; i++)
        {
            var trimmed = result[i].TrimStart();
            if (trimmed.StartsWith("[", StringComparison.Ordinal))
            {
                inDefenses = trimmed.StartsWith("[Defenses]", StringComparison.Ordinal);
                if (inDefenses) defensesHeader = i;
            }

            var key = inDefenses ? GetConfigKey(result[i]) : null;
            if (key == null || !oldLines.TryGetValue(key, out var movedLine)) continue;
            result[i] = movedLine;
            replaced.Add(key);
        }

        if (defensesHeader < 0)
        {
            result.Add("[Defenses]");
            defensesHeader = result.Count - 1;
        }

        var toAppend = (from pair in oldLines where !replaced.Contains(pair.Key) select pair.Value).ToList();
        if (toAppend.Count > 0) result.InsertRange(defensesHeader + 1, toAppend);

        File.WriteAllLines(configPath, result);
        Log.LogInfo($"Moved {oldLines.Count} trap settings from the Items section to the Defenses section");
    }

    private static string GetConfigKey(string line)
    {
        var trimmed = line.TrimStart();
        if (trimmed.StartsWith("#", StringComparison.Ordinal)) return null;
        var separator = trimmed.IndexOf('=');
        return separator > 0 ? trimmed.Substring(0, separator).Trim() : null;
    }

    private static void Migrate133Configs()
    {
        List<string> configFiles =
        [
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Logging.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Items.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Inventories.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Characters.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Player.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Time.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Generator.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Camera.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Workbench.cfg")
        ];
        List<string> configFilesPreviousVersions =
        [
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Logging.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Items.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Inventories.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Characters.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Player.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Time.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Generator.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Camera.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Workbench.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Repairs.cfg"),
            Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "Stacks.cfg")
        ];
        var newConfig = "";
        var changed = false;
        if (configFiles.Count == 9)
            foreach (var configFile in configFiles)
            {
                if (!File.Exists(configFile)) continue;
                var category = Path.GetFileNameWithoutExtension(configFile);
                var lines = File.ReadAllLines(configFile);
                if (category == "Logging") category = "!Mod";
                if (category == "Workbench") category = "Crafting";
                newConfig += $"[{category}]\n";
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
                    var newLine = line.Trim();
                    if (!newLine.Contains("=")) continue;
                    var key = newLine.Split('=')[0].Trim();
                    var value = newLine.Split('=')[1].Trim();
                    newConfig += $"\n{key} = {value}\n";
                    changed = true;
                }

                Log.LogInfo($"Merged old config file at {configFile} into {PluginInfo.PluginGuid}.cfg");
            }

        foreach (var configPreviousVersion in configFilesPreviousVersions)
        {
            if (!File.Exists(configPreviousVersion)) continue;
            var oldConfigsFolder = Path.Combine(Paths.ConfigPath, PluginInfo.PluginGuid, "YourOldConfigs");
            if (!Directory.Exists(oldConfigsFolder)) Directory.CreateDirectory(oldConfigsFolder);
            var newConfigFile = Path.Combine(oldConfigsFolder,
                $"{Path.GetFileNameWithoutExtension(configPreviousVersion)}.cfg");
            File.Move(configPreviousVersion, newConfigFile);
            Log.LogInfo(
                $"Old config file at {configPreviousVersion} was moved to {newConfigFile} as its not used anymore");
        }

        if (changed) File.WriteAllText(Path.Combine(Paths.ConfigPath, $"{PluginInfo.PluginGuid}.cfg"), newConfig);
    }
}