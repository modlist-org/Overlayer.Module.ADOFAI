using Overlayer.Utility.Access;

namespace Overlayer.Module.ADOFAI;

public static class GameAccess {

    // Root
    public static readonly GameSingleton Controller = new("scrController");
    public static readonly GameSingleton Conductor = new("scrConductor");
    public static readonly GameSingleton LevelMaker = new("scrLevelMaker");
    public static readonly SafeMember<object> ScnGame = new(new("scnGame", "instance"));
    public static readonly SafeMember<object> ScnEditor = new(new("scnEditor", "instance"));
    public static readonly SafeMember<bool> EditorPausedInPlayMode = new(new("scnEditor", "pausedInPlayMode"));
    public static readonly GameSingleton Cam = new("scrCamera");
    public static readonly GameSingleton VfxPlus = new("scrVfxPlus");
    public static readonly GameSingleton Vfx = new("scrVfx");

    // The game never clears these two on scene unload, so the raw fields keep pointing at destroyed objects.
    public static object Game => Alive(ScnGame.Get(null));
    public static object Editor => Alive(ScnEditor.Get(null));

    internal static object Alive(object value)
        => value is UnityEngine.Object unityObject && unityObject == null ? null : value;


    // Controller
    public static readonly SafeMember<object> PlayerOne = new(new("scrController", "playerOne"));
    public static readonly SafeMember<object> ControllerState = new(new("scrController", "state"));
    public static readonly SafeMember<object> CurrFloor = new(new("scrController", "currFloor"));
    public static readonly SafeMember<int> CurrentSeqID = new(new("scrController", "currentSeqID"));
    public static readonly SafeMember<float> PercentComplete = new(new("scrController", "percentComplete"));
    public static readonly SafeMember<bool> NoFail = new(new("scrController", "noFail"));
    public static readonly SafeMember<bool> Paused = new(new("scrController", "paused"));
    public static readonly SafeMember<object> TxtLevelName = new(new("scrController", "txtLevelName"));
    public static readonly SafeMember<int> CheckpointsUsedCount = new(new("scrController", "checkpointsUsed"));
    public static readonly SafeMember<int> CurrentWorld = new(new("scrController", "currentWorld"));


    // Player / tracker
    public static readonly SafeMember<object> MarginTracker = new(new("scrPlayer", "marginTracker"));
    public static readonly SafeMember<object> PlanetarySystem = new(new("scrPlayer", "planetarySystem"));
    public static readonly SafeMember<float> PercentAcc = new(new("scrMarginTracker", "percentAcc"));
    public static readonly SafeMember<float> PercentXAcc = new(new("scrMarginTracker", "percentXAcc"));
    public static readonly SafeMember<float> MaxPossibleXAcc = new(new("scrMarginTracker", "maxPossibleXAcc"));
    public static readonly SafeMember<int> XScoreValue = new(new("scrMarginTracker", "xScore"));
    public static readonly SafeMember<int> MaxXScoreValue = new(new("scrMarginTracker", "maxXScore"));
    public static readonly SafeMember<int> LastXScoreValue = new(new("scrMarginTracker", "lastXScore"));
    public static readonly SafeMember<object> HitMargins = new(new("scrMarginTracker", "hitMargins"));
    public static readonly SafeMember<int[]> HitMarginCounts = new(new("scrMarginTracker", "hitMarginsCount"));
    public static readonly SafeMember<double> PlanetSpeed = new(new("PlanetarySystem", "speed"));


    // Conductor / song
    public static readonly SafeMember<double> ConductorBpm = new(new("scrConductor", "bpm"));
    public static readonly SafeMember<double> SongPosition = new(new("scrConductor", "songposition_minusi"));
    public static readonly SafeMember<object> Song = new(new("scrConductor", "song"));
    public static readonly SafeMember<bool> IsGameWorldFlag = new(new("scrConductor", "isGameWorld"));


    // Floor
    public static readonly SafeMember<object> FloorList = new(new("scrLevelMaker", "listFloors"));
    public static readonly SafeMember<double> EntryTime = new(new("scrFloor", "entryTime"));
    public static readonly SafeMember<double> FloorSpeed = new(new("scrFloor", "speed"));
    public static readonly SafeMember<int> SeqID = new(new("scrFloor", "seqID"));
    public static readonly SafeMember<double> FloorMarginScale = new(new("scrFloor", "marginScale"));
    public static readonly SafeMember<bool> FloorAuto = new(new("scrFloor", "auto"));
    public static readonly SafeMember<object> NextFloor = new(new("scrFloor", "nextfloor"));
    public static readonly SafeMember<bool> FloorIsCCW = new(new("scrFloor", "isCCW"));
    public static readonly SafeMember<object> PlanetConductor = new(new("scrPlanet", "conductor"));
    public static readonly SafeMember<double> PlanetAngle = new(new("scrPlanet", "angle"));
    public static readonly SafeMember<double> PlanetTargetExitAngle = new(new("scrPlanet", "targetExitAngle"));


    // Level
    public static readonly SafeMember<object> GameLevelData = new(new("scnGame", "levelData"));
    public static readonly SafeMember<object> EditorLevelData = new(new("scnEditor", "levelData"));
    public static readonly SafeMember<string> LevelPath = new(new("scnGame", "levelPath"));
    public static readonly SafeMember<string> LevelSong = new(new("ADOFAI.LevelData", "song"));
    public static readonly SafeMember<string> LevelArtist = new(new("ADOFAI.LevelData", "artist"));
    public static readonly SafeMember<string> LevelAuthor = new(new("ADOFAI.LevelData", "author"));
    public static readonly SafeMember<double> LevelPitch = new(new("ADOFAI.LevelData", "pitch"));
    public static readonly SafeMember<double> LevelBpm = new(new("ADOFAI.LevelData", "bpm"));
    public static readonly SafeMember<string> LevelHash = new(new("ADOFAI.LevelData", "Hash"));
    public static readonly SafeMember<object> DefaultTextColorValue = new(new("ADOFAI.LevelData", "defaultTextColor"));
    public static readonly SafeMember<object> DefaultTextShadowValue = new(new("ADOFAI.LevelData", "defaultTextShadowColor"));


    // Camera / VFX
    public static readonly SafeMember<object> CamObj = new(new("scrCamera", "camobj"));
    public static readonly SafeMember<object> BgCam = new(new("scrCamera", "BGcam"));
    public static readonly SafeMember<float> WideScreenHorizontalSize = new(new("CameraFilterPack_TV_WideScreenHorizontal", "Size"));
    public static readonly SafeMember<float> WideScreenVerticalSize = new(new("CameraFilterPack_TV_WideScreenVertical", "Size"));
    public static readonly SafeMember<float> CamSizeNormal = new(new("scrCamera", "camsizenormal"));
    public static readonly SafeMember<float> CamAngle = new(new("scrVfxPlus", "camAngle"));
    public static readonly SafeMember<object> ColourScheme = new(new("scrVfx", "currentColourScheme"));
    public static readonly SafeMember<object> ColourText = new(new("ColourScheme", "colourText"));
    public static readonly SafeMember<object> ColourTextShadow = new(new("ColourScheme", "colourTextShadow"));


    // GCS
    public static readonly SafeMember<object> DifficultyValue = new(new("GCS", "difficulty"));
    public static readonly SafeMember<int> DifficultyId = new(new("GCS", "difficulty"));
    public static readonly SafeMember<int> CheckpointNum = new(new("GCS", "checkpointNum"));
    public static readonly SafeMember<float> CurrentSpeedTrial = new(new("GCS", "currentSpeedTrial"));
    public static readonly SafeMember<bool> PracticeMode = new(new("GCS", "practiceMode"));
    public static readonly SafeMember<bool> UseNoFail = new(new("GCS", "useNoFail"));
    public static readonly SafeMember<bool> SpeedTrialMode = new(new("GCS", "speedTrialMode"));
    public static readonly SafeMember<bool> DontShowTitles = new(new("GCS", "d_dontShowTitles"));
    public static readonly SafeMember<bool> NoHud = new(new("RDC", "noHud"));
    public static readonly SafeMember<bool> NoAutoHud = new(new("RDC", "noAutoHud"));
    public static readonly SafeMember<object> EditorControlsTip = new(new("scnEditor", "controlsTip"));
    public static readonly SafeMember<object> EditorDifficultySelector = new(new("scnEditor", "editorDifficultySelector"));
    public static readonly SafeMember<object> EditorButtonAuto = new(new("scnEditor", "buttonAuto"));
    public static readonly SafeMember<object> EditorAutoImage = new(new("scnEditor", "autoImage"));
    public static readonly SafeMember<object> EditorButtonNoFail = new(new("scnEditor", "buttonNoFail"));
    public static readonly SafeMember<object> EditorButtonUnlockKeyLimiter = new(new("scnEditor", "buttonUnlockKeyLimiter"));
    public static readonly SafeMember<object> PauseButton = new(new("scrUIController", "pauseButton"));


    // Misc
    public static readonly SafeMember<string> SceneName = new(new("ADOBase", "sceneName"));
    public static readonly SafeMember<bool> IsOfficialLevelFlag = new(new("ADOBase", "isOfficialLevel"));
    public static readonly SafeMember<bool> IsLevelEditorFlag = new(new("ADOBase", "isLevelEditor"));
    public static readonly SafeMember<object> RDData = new(new("RDConstants", "data"));
    public static readonly SafeMember<bool> RDAuto = new(new("RDConstants", "auto"));
    public static readonly SafeMember<bool> RDPractice = new(new("RDConstants", "practice"));
    public static readonly SafeMember<bool> RDOldAuto = new(new("RDConstants", "useOldAuto"));


    public static readonly SafeMember<object> ClearKeysFn = new(new("AsyncInputManager", "ClearKeys"));
    public static readonly SafeMember<object> FrameKeyMask = new(new("AsyncInputManager", "frameDependentKeyMask"));
    public static readonly SafeMember<object> FrameKeyDownMask = new(new("AsyncInputManager", "frameDependentKeyDownMask"));
    public static readonly SafeMember<object> FrameKeyUpMask = new(new("AsyncInputManager", "frameDependentKeyUpMask"));


    // The language picked in the game's options (the system language until one is picked).
    public static readonly SafeMember<UnityEngine.SystemLanguage> GameLanguage = new(new("Persistence", "language"));
    public static readonly SafeMember<object> RDStringGet = new(new("RDString", "Get"));
    public static readonly SafeMember<int> RDStringLanguage = new(new("RDString", "language"));
    public static readonly SafeMember<object> FontDataForLanguage = new(new("RDString", "GetFontDataForLanguage"));
    public static readonly SafeMember<object> RemoveRichTagsFn = new(new("RDUtils", "RemoveRichTags"));
    public static readonly SafeMember<object> WorldAttemptsFn = new(new("Persistence", "GetWorldAttempts") { MethodArgs = [typeof(int)] });
    public static readonly SafeMember<object> CustomAttemptsFn = new(new("Persistence", "GetCustomWorldAttempts"));


    public static readonly SafeMember<object> MinTimes = new(new("scrMisc", "GetMinimumTimes"));
    public static readonly SafeMember<object> AngleToTimeFn = new(new("scrMisc", "AngleToTime"));
    public static readonly SafeMember<object> TimeToAngleFn = new(new("scrMisc", "TimeToAngleInRad"));
    public static readonly SafeMember<object> AngleBoundsFn = new(new("scrMisc", "GetAdjustedAngleBoundaryInDeg"));

    private static System.Type _hitMarginType;
    public static System.Type HitMarginType
        => _hitMarginType ??= SafeAccess.FindType("HitMargin");

    public static object ParseHitMargin(string name) {
        var type = HitMarginType;
        if(type == null || string.IsNullOrEmpty(name)) {
            return null;
        }
        try {
            return System.Enum.Parse(type, name, true);
        } catch {
            return null;
        }
    }

    /// <summary>Index into the game's judgment counters, -1 if this game version has no such judgment.</summary>
    public static int HitMarginIndex(string name)
        => ParseHitMargin(name) is { } value ? System.Convert.ToInt32(value) : -1;

    private static int difficultyId;
    private static string difficultyName;

    /// <summary>Name of the selected difficulty. Enum.ToString is slow, so it only runs when the difficulty changes.</summary>
    public static string DifficultyName {
        get {
            int id = DifficultyId.Get(null);
            if(difficultyName == null || id != difficultyId) {
                difficultyName = DifficultyValue.Get(null)?.ToString() ?? string.Empty;
                difficultyId = id;
            }
            return difficultyName;
        }
    }

    public static void Init(System.Reflection.Assembly gameAssembly) {
        SafeAccess.Init(gameAssembly);
    }

    /// <summary>
    /// Looks up every member above now, instead of each on its first use (20 to 40 ms). Main thread only:
    /// Mono runs the game classes' static initializers here, and one that fails stays broken for the whole game.
    /// </summary>
    public static void ResolveAll() {
        foreach(var field in typeof(GameAccess).GetFields()) {
            switch(field.GetValue(null)) {
                case SafeMemberBase member: member.Resolve(); break;
                case GameSingleton singleton: singleton.Resolve(); break;
            }
        }
    }
}

/// <summary>
/// A scene object the game exposes as a static <c>instance</c>. The game's getter searches the whole scene
/// again on every call while nothing is found, so this reads the backing field and searches once per frame at most.
/// </summary>
public sealed class GameSingleton(string typeName) {
    private readonly SafeMember<object> field = new(new(typeName, "_instance"));
    private readonly SafeMember<object> getter = new(new(typeName, "instance"));
    private int missFrame = -1;

    public object Get(object _ = null) => GameAccess.Alive(field.Get(null)) ?? Find();

    internal void Resolve() {
        field.Resolve();
        getter.Resolve();
    }

    private object Find() {
        try {
            int frame = UnityEngine.Time.frameCount;
            if(frame == missFrame) return null;
            object found = GameAccess.Alive(getter.Get(null));
            if(found == null) missFrame = frame;
            return found;
        } catch {
            // Unity refuses both calls off the main thread.
            return null;
        }
    }
}
