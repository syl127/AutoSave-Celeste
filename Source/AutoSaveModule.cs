using System;
using System.Collections;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Monocle;

namespace Celeste.Mod.AutoSave;

public class AutoSaveModule : EverestModule {
    public static AutoSaveModule Instance { get; private set; }

    public override Type SettingsType => typeof(SylAutoSaveSettings);
    public static SylAutoSaveSettings Settings => (SylAutoSaveSettings) Instance._Settings;
    
    public static double AutosaveTimer;

    public static double UserIdleTimer;
    
    public static DateTime? LastSaveTime;
    
    public static bool TryToSave;
    
    public static Vector2? LastRespawn;

    public static bool DidTransition;
    
    public static bool DidDie;

    public static Entity SaveEntity;
    
    public static Coroutine SaveCoroutine;
    
    public static bool Saving {
        get/* => field || UserIO.Saving || SaveLoadIcon.OnScreen*/;
        private set;
    }

    public static void Log(LogLevel level, string tag, string msg) {
        Logger.Log(level, nameof(AutoSaveModule) + "/" + tag, msg);
    }
    
    public AutoSaveModule() {
        Instance = this;
        #if DEBUG
                // debug builds use verbose logging
                Logger.SetLogLevel(nameof(AutoSaveModule), LogLevel.Verbose);
        #else
                // release builds use info logging to reduce spam in log files
                Logger.SetLogLevel(nameof(AutoSaveModule), LogLevel.Info);
        #endif
    }

    public override void Load() {
        Log(LogLevel.Info, "Main", "Loaded autosave mod!");

        Everest.Events.Level.OnAfterUpdate += _eventAfterLevelUpdate;
        Everest.Events.Level.OnEnter += _eventOnEnter;
        Everest.Events.Level.OnLoadLevel += _eventLoadLevel;
        Everest.Events.Level.OnTransitionTo += _eventLevelTransition;
        
        Everest.Events.Player.OnSpawn += _eventOnPlayerSpawn;
        Everest.Events.Player.OnDie += _eventOnPlayerDie;

        Everest.Events.Level.OnCreatePauseMenuButtons += _eventOnCreatePauseMenuButtons;
        Everest.Events.Level.OnPause += _eventOnPause;
    }

    public override void Unload() {
        Everest.Events.Level.OnAfterUpdate -= _eventAfterLevelUpdate;
        Everest.Events.Level.OnEnter -= _eventOnEnter;
        Everest.Events.Level.OnLoadLevel -= _eventLoadLevel;
        Everest.Events.Level.OnTransitionTo -= _eventLevelTransition;
        
        Everest.Events.Player.OnSpawn -= _eventOnPlayerSpawn;
        Everest.Events.Player.OnDie -= _eventOnPlayerDie;
        
        Everest.Events.Level.OnCreatePauseMenuButtons -= _eventOnCreatePauseMenuButtons;
        Everest.Events.Level.OnPause -= _eventOnPause;
    }

    public static Strawberry GetGoldenBerry(Level level) {
        var plr = level?.Tracker?.GetEntity<Player>();
        
        if (plr?.Leader?.Followers == null) return null;
        
        foreach (Follower follower in plr.Leader.Followers) {
            if (follower?.Entity is not Strawberry strawb) continue;
            
            if (strawb.Golden && !strawb.Winged) return strawb;
        }

        return null;
    }
    
    private static IEnumerator SaveProgress(Level level, Entity entity, float delay) {
        Log(LogLevel.Debug, "Main", "start saving!");
        
        while (UserIO.Saving || SaveLoadIcon.OnScreen)
            yield return null;
        
        Log(LogLevel.Debug, "Main", "Save yield 1~ ; " + delay);
        
        // just wait a little i guess
        // NOTE: maybe we don't have to do this at all?
        yield return delay;
        
        Log(LogLevel.Debug, "Main", "Save yield 2~");
        
        Stats.Store();
        
        UserIO.SaveHandler(true, Settings.SaveSettings);
        while (UserIO.Saving)
            yield return null;
        
        Saving = false;
        level.Remove(entity);
        
        Log(LogLevel.Debug, "Main", "Done saving~");
    }

    public static void TrySave(Level level, float delay = 0.5f, bool ignoreMin = false) {
        //Log(LogLevel.Verbose, "Gerneal", $" Trying to save data from \n{new StackTrace(true)}");
        
        // check for cooldown
        if (!ignoreMin && LastSaveTime != null && DateTime.UtcNow - LastSaveTime < TimeSpan.FromSeconds(Settings.MinimumTime)) {
            Log(LogLevel.Debug, "Save", "Can't save yet because we are on cooldown");
            TryToSave = true;
            UserIdleTimer -= 1d; // if user is afk, don't spam this check every frame or whatever
            return;
        }
        
        // check for golden (NOTE: check ignoreMin)
        if (!ignoreMin && Settings.DontSaveWithGolden && GetGoldenBerry(level) != null) {
            return;
        }
        
        TryToSave = false;
        
        if (Saving && !(SaveCoroutine?.ended ?? true)) { // true if SaveCoroutine is null, otherwise SaveCoroutine.ended
            Log(LogLevel.Debug, "Save", "Can't save because we're already saving");
            return;
        }
        
        Saving = true;
        LastSaveTime = DateTime.UtcNow;
        
        level.Add(SaveEntity = new Entity());
        SaveEntity.Add(SaveCoroutine = new Coroutine(SaveProgress(level, SaveEntity, delay)));
    }

    public static void DoSave() {
        
    }

    private static void _eventAfterLevelUpdate(Level level) {
        // no idea what i'm doing at all btw this is my first time using C#
        if (!TryToSave) {
            AutosaveTimer += Engine.RawDeltaTime;
        }
        
        // check for any inputs at all
        bool userActive = false;
        {
            // keyboard
            if (MInput.Keyboard.HasAnyInput()) {
                userActive = true;
                goto afterActiveCheck;
            }

            // mouse
            MouseState mouseState = MInput.Mouse.CurrentState;
            bool isMouseInputDown = mouseState.LeftButton == ButtonState.Pressed
                             || mouseState.RightButton == ButtonState.Pressed
                             || mouseState.MiddleButton == ButtonState.Pressed
                             || mouseState.XButton1 == ButtonState.Pressed
                             || mouseState.XButton2 == ButtonState.Pressed;
            
            if (isMouseInputDown) {
                userActive = true;
                goto afterActiveCheck;
            }
            
            // controllers (untested)
            foreach (MInput.GamePadData gamePadData in MInput.GamePads) {
                if (gamePadData.Attached && (userActive = gamePadData.HadInputThisFrame)) {
                    goto afterActiveCheck;
                }
            }
        }
        
        afterActiveCheck:
        if (userActive) {
            UserIdleTimer = 0d;
        }
        else {
            const double idleTime = 30d;
            bool prevIdle = UserIdleTimer > idleTime;
            
            UserIdleTimer += Engine.RawDeltaTime;

            if (UserIdleTimer > idleTime) {
                //UserIdleTimer = 0d; // NOTE: remove ethis!!!
                if (!prevIdle || TryToSave) {
                    Log(LogLevel.Debug, "Update", "User is idle: " + TryToSave);
                }
                
                if (TryToSave) TrySave(level, 0f);
            }
        }

        // input saving
        if (Settings.SaveProgressBind.Pressed) {
            Settings.SaveProgressBind.ConsumePress();
            Log(LogLevel.Debug, "Update", "Save button pressed!!!!!!");
            
            TrySave(level, 0f, true);
            return;
        }
        
        // time based save
        int saveEvery = Settings.SaveEvery * 10;
        if (saveEvery > 0 && AutosaveTimer > saveEvery) {
            AutosaveTimer -= saveEvery;

            if (Settings.AvoidDuringGameplay) {
                Log(LogLevel.Debug, "Update", "Queueing autosave after  " + saveEvery + " seconds");
                TryToSave = true;
            } else {
                Log(LogLevel.Debug, "Update", "Auto saving after " + saveEvery + " seconds");
                TrySave(level);
            }

            return;
        }
        
        // respawn autosave
        Vector2? respawn = level.Session.RespawnPoint;
        if (respawn != LastRespawn) {
            Log(LogLevel.Debug, "Update", $"Respawn point changed! ({LastRespawn?.X}, {LastRespawn?.Y}) -> ({respawn?.X}, {respawn?.Y})");

            if (Settings.SaveOnSpawnUpdate) {
                Log(LogLevel.Debug, "Update", $"Saving after spawn update {Settings.AvoidRespawnSaveDuringGameplay}");
                if (Settings.AvoidRespawnSaveDuringGameplay) TryToSave = true;
                else TrySave(level);

            }
        }

        LastRespawn = respawn;
    }

    // reset autosave timer on level ENTER
    private static void _eventOnEnter(Session session, bool fromSaveData) {
        Log(LogLevel.Debug, "Level_Load", "Reset autosave timer");
        AutosaveTimer = 0;
        DidTransition = false;
    }
    
    //autosave on room transition
    private static void _eventLevelTransition(Level level, LevelData next, Vector2 direction) {
        if (!Settings.SaveOnRoomLoad) return;

        DidTransition = true;
    }
    private static void _eventLoadLevel(Level level, Player.IntroTypes playerIntro, bool isFromLoader) {
        // SaveEntity = null;
        // SaveCoroutine = null;

        if (SaveEntity != null && SaveCoroutine is { ended: false }) {
            level.Add(SaveEntity);
        }

        if (!((TryToSave || Settings.SaveOnRoomLoad) && DidTransition && !isFromLoader)) return;

        DidTransition = false;
        Log(LogLevel.Debug, "Level_Load", "Saving on room transition");
        TrySave(level, .25f);
    }
    
    // autosave on respawn
    private static void _eventOnPlayerDie(Player self) {
        //if (!Settings.SaveOnRespawn) return;

        DidDie = true;
    }
    private static void _eventOnPlayerSpawn(Player self) {
        //if (!DidDie || !(TryToSave || Settings.SaveOnRespawn)) return;
        Log(LogLevel.Debug, "Player_SPAWN", $"checking thing {DidDie} && ({TryToSave} || {Settings.SaveOnRespawn})");
        bool lastDidDie = DidDie;
        DidDie = false;
        
        if (!(lastDidDie && (TryToSave || Settings.SaveOnRespawn))) return;
        
        Log(LogLevel.Debug, "Player_Spawn", "Autosaving on respawn");
        TrySave(self.level);
    }
    
    // save on pause
    private static void _eventOnPause(Level level, int startIndex, bool minimal, bool quickReset) {
        if (!Settings.SaveOnPause) return;
        
        TrySave(level, 0.05f);
    }
    
    // add menu save or whatever button
    private static void _eventOnCreatePauseMenuButtons(Level level, TextMenu menu, bool minimal) {
        if (!Settings.ShowQuicksaveButton) return;
            
        int pos = -1;
        string check = Dialog.Clean("menu_pause_savequit");

        Log(LogLevel.Debug, "Create_Paws", "Checking for: " + check);
        
        for (int i = 0; i < menu.Items.Count; i++) {
            TextMenu.Item menuItem = menu.Items[i];
            
            if (menuItem is not TextMenu.Button button || button.Label != check) continue;
                
            pos = i;
            break;
        }
        
        Log(LogLevel.Debug, "Create_Paws", "Found position: " + pos);

        string dialog = Random.Shared.Next(512) == 0
            ? "syl_autosave_save_or_whatever_egg"
            : "syl_autosave_save_or_whatever";
        
        menu.Insert(pos, new TextMenu.Button(Dialog.Clean(dialog)).Pressed((Action)(
            () => {
                TrySave(level, 0f, true);
                menu.OnCancel();
            })));
    }
}