using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using MagicaCloth;

namespace SVSCollisionPlus;

[BepInPlugin(Id, "SVS Collision Plus", Version)]
[BepInDependency("SVS.SVSPregnancy", BepInDependency.DependencyFlags.SoftDependency)]
[BepInProcess("SamabakeScramble.exe")]
public sealed class Plugin : BasePlugin
{
    public const string Id = "local.svs.collisionplus", Version = "0.1.4";
    internal static Plugin Instance = null!;
    private Harmony harmony;
    private CollisionDriver driver;
    private sealed class HiddenSetting { public bool Browsable = false; }
    internal ConfigEntry<bool> Enabled,BreastAbdomen,BreastBody,BreastGround,Diagnostics,ShowStatusOverlay,CaptureEvidence;
    internal DiagnosticRecorder Recorder;
    internal ConfigEntry<int> MaxCharacters,GroundMask;
    internal ContactConfig AbdomenConfig,BodyConfig,GroundConfig;
    internal CollisionRuntime Runtime=null!;
    internal bool TrackStatistics => Diagnostics.Value || ShowStatusOverlay.Value;
    internal Switches Switches => new(BreastAbdomen.Value,BreastBody.Value,BreastGround.Value);
    internal ContactSettings Settings(ContactKind kind,float height) =>
        (kind==ContactKind.BreastAbdomen?AbdomenConfig:kind==ContactKind.BreastBody?BodyConfig:GroundConfig).Settings(height);
    public override void Load()
    {
        Instance = this;
        const string section="01 Switches / \u78b0\u649e\u5f00\u5173";
        Enabled=Config.Bind(section,"Enabled",true,"Enable the plugin. Disabling it immediately clears added offsets and restores the original physics.");
        BreastAbdomen=Config.Bind(section,"BreastAbdomen",true,"Breast–abdomen contact. Uses the established soft-contact model and settings, adjusting the breasts while leaving the abdomen in place.");
        BreastBody=Config.Bind(section,"BreastBody",false,"Breast contact with other body parts. Uses the same soft-contact model and adjusts only the breasts. Excludes each breast's own skin and hair. The abdomen has a separate switch.");
        BreastGround=Config.Bind(section,"BreastGround",false,"Breast contact with the ground and support surfaces. Applies a soft upward correction after penetration begins. Ignores platforms above a breast that is already entirely below the surface.");
        AbdomenConfig=new(Config,"BreastAbdomen","02 Tuning / \u78b0\u649e\u53c2\u6570");
        BodyConfig=new(Config,"BreastBody","02B Breast Body / \u80f8\u4e0e\u5176\u4ed6\u8eab\u4f53");
        GroundConfig=new(Config,"BreastGround","02C Breast Ground / \u80f8\u4e0e\u5730\u9762",true);
        MaxCharacters = Config.Bind("03 Performance / \u6027\u80fd", "MaxCharacters", 4, new ConfigDescription("Maximum number of loaded high-detail characters processed for collisions.", new AcceptableValueRange<int>(1,12)));
        GroundMask = Config.Bind("04 Advanced / \u9ad8\u7ea7", "GroundLayerMask", -5, "Unity scene layer mask. Defaults to all layers except IgnoreRaycast. Character colliders and triggers are excluded automatically.");
        Diagnostics = Config.Bind("04 Advanced / \u9ad8\u7ea7", "Diagnostics", false, new ConfigDescription("Developer diagnostics. Disabled in normal use.",null,new HiddenSetting()));
        ShowStatusOverlay=Config.Bind("04 Advanced / \u9ad8\u7ea7","ShowStatusOverlay",false,new ConfigDescription("Developer status overlay. Disabled in normal use.",null,new HiddenSetting()));
        CaptureEvidence=Config.Bind("05 Capture / \u73b0\u573a\u8bca\u65ad","CaptureEvidence",false,"Saves a replayable capture every 15 seconds and keeps the latest eight per session under diagnostics in the plugin folder. Full mesh and bone reads add overhead, so leave this off during normal play. Captures do not apply experimental offsets.");
        Recorder=new DiagnosticRecorder(this);
        Runtime = new CollisionRuntime(this);
        Config.SettingChanged += OnSettingChanged;
        driver = AddComponent<CollisionDriver>();
        harmony = new Harmony(Id);
        // Verified against this SVS GameAssembly: normal mode writes bones in
        // AfterLateUpdate; delay mode writes them in PostLateUpdate instead.
        // Restore before animation/physics can read our temporary render pose.
        harmony.Patch(typeof(MagicaPhysicsManager).GetMethod(nameof(MagicaPhysicsManager.AfterEarlyUpdate)), prefix: new HarmonyMethod(typeof(Plugin), nameof(BeforePhysics)));
        harmony.Patch(typeof(MagicaPhysicsManager).GetMethod(nameof(MagicaPhysicsManager.AfterLateUpdate)), prefix: new HarmonyMethod(typeof(Plugin), nameof(BeforeSolve)), postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterNormalPhysics)));
        harmony.Patch(typeof(MagicaPhysicsManager).GetMethod(nameof(MagicaPhysicsManager.PostLateUpdate)), postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterDelayedPhysics)));
        // Read-only timing marker for comparison with pregnancy's native
        // Human.LateUpdate postfix. It never changes mesh or bone state.
        harmony.Patch(typeof(Character.Human).GetMethod("LateUpdate"), postfix: new HarmonyMethod(typeof(Plugin), nameof(ObserveHumanLateUpdate)){priority=0});
        Log.LogInfo($"SVS Collision Plus {Version} loaded.");
    }

    private static void BeforePhysics(){Instance?.Recorder?.Mark("AfterEarlyUpdate.prefix");Instance?.Runtime?.Restore();}
    private static void BeforeSolve(){Instance?.Recorder?.Mark("AfterLateUpdate.prefix");Instance?.Runtime?.Restore();}
    private static void AfterNormalPhysics(MagicaPhysicsManager __instance)
    { Instance?.Recorder?.Mark("AfterLateUpdate.postfix delay="+__instance.IsDelay);if(!__instance.IsDelay) Instance?.Runtime?.Step(); }
    private static void AfterDelayedPhysics(MagicaPhysicsManager __instance)
    { Instance?.Recorder?.Mark("PostLateUpdate.postfix delay="+__instance.IsDelay);if(__instance.IsDelay) Instance?.Runtime?.Step(); }
    private static void ObserveHumanLateUpdate()=>Instance?.Recorder?.Mark("Human.LateUpdate.postfix");
    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        // Config may reload on a file watcher thread: never access Unity objects here.
        if(Diagnostics.Value && e.ChangedSetting.Definition.Section.StartsWith("01",StringComparison.Ordinal))
            Log.LogInfo($"[Control input] {e.ChangedSetting.Definition.Key}={e.ChangedSetting.BoxedValue}; queued for main-thread confirmation.");
    }
    public override bool Unload()
    {
        Config.SettingChanged -= OnSettingChanged;
        if(driver!=null)UnityEngine.Object.Destroy(driver);
        Runtime?.Dispose();Recorder?.Dispose();harmony?.UnpatchSelf(); Instance=null; return true;
    }
}


