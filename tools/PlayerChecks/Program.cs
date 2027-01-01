// From the repo root: dotnet run --project tools/PlayerChecks
// Check the code selected by C# preprocessing. Unity compilation and device tests are separate.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

const string project = "Assets/XrMusicViz";
const string xr = "VIBEVIZ_ANDROID_XR";
const string pico = "VIBEVIZ_PICO";

static SyntaxNode Parse(string path, params string[] symbols)
{
    var options = new CSharpParseOptions(LanguageVersion.CSharp9, preprocessorSymbols: symbols);
    var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(path), options, path);
    foreach (var error in tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
        throw new InvalidOperationException(error.ToString());
    return tree.GetRoot();
}

// Each XR marker belongs in its own shared build options, outside any format conditional.
foreach (string path in Directory.GetFiles(project + "/Editor", "*Build.cs"))
foreach (var (marker, file) in new[] { (xr, "AndroidXrBuild.cs"), (pico, "PicoBuild.cs") })
{
    var markers = Parse(path, "UNITY_EDITOR").DescendantNodes().OfType<AssignmentExpressionSyntax>()
        .Where(a => a.Left.ToString() == "extraScriptingDefines" && a.Right.DescendantTokens().Any(t => t.ValueText == marker))
        .ToArray();
    if (markers.Length != (Path.GetFileName(path) == file ? 1 : 0) || markers.Any(m => m.Ancestors().OfType<IfStatementSyntax>().Any()))
        throw new InvalidOperationException($"Unexpected {marker} profile marker in {path}");
}

Check("Android XR", "canOpen", "UNITY_ANDROID", xr);
Check("Pico", "canOpen", "UNITY_ANDROID", pico);
Check("Phone and Quest", "canOpen", "UNITY_ANDROID");
Check("macOS", "PickMacTrack", "UNITY_STANDALONE_OSX");
Check("Windows", "PickWindowsTrack", "UNITY_STANDALONE_WIN");
Check("Linux", "PickLinuxTrack", "UNITY_STANDALONE_LINUX");
Check("Phone iOS", "PickAppleTrack", "UNITY_IOS");
Check("visionOS", "PickAppleTrack", "UNITY_VISIONOS");
Check("Editor", "OpenFilePanel", "UNITY_EDITOR", "UNITY_ANDROID");
Check("Development Android XR", "canOpen", "UNITY_ANDROID", "DEVELOPMENT_BUILD", xr);
Check("Development desktop", "PickLinuxTrack", "UNITY_STANDALONE_LINUX", "DEVELOPMENT_BUILD");

static void Check(string profile, string picker, params string[] symbols)
{
    var roots = Directory.GetFiles(project + "/Runtime/App", "*.cs", SearchOption.AllDirectories)
        .Select(path => Parse(path, symbols)).ToList();
    var tokens = roots.SelectMany(r => r.DescendantTokens()).Select(t => t.ValueText).ToHashSet();
    bool editor = symbols.Contains("UNITY_EDITOR");
    bool diagnostics = editor || symbols.Contains("DEVELOPMENT_BUILD");
    void Require(bool condition, string feature)
    {
        if (!condition) throw new InvalidOperationException($"{profile} failed check for {feature}");
    }

    foreach (string feature in new[] {
        "UiCaptureLaunch", "-uiCapture", "ui-capture.request", "-captureDir", "ScreenCapture",
        "CaptureDynamicPromoReel", "SessionCapture", "TrackingReport", "_handsLogTimer",
        "OnCameraFrame", "-captureLookUp", "-uiHandheld", "-uiSelfTest",
        "NearestDepth", "SetVirtualOverride"
    }) Require(tokens.Contains(feature) == diagnostics, feature);
    Require(tokens.Contains("getStringExtra") == (!editor && diagnostics && symbols.Contains("UNITY_ANDROID")), "Android capture intent");
    Require(tokens.Contains("android.permission.HAND_TRACKING") == symbols.Contains(xr), "hand tracking prompt");
    Require(tokens.Contains("android.permission.SCENE_UNDERSTANDING_COARSE") == symbols.Contains(xr), "scene tracking prompt");
    Require(tokens.Contains("com.picovr.permission.HAND_TRACKING") == symbols.Contains(pico), "PICO hand tracking prompt");
    Require(tokens.Contains("StartPicoXr") == symbols.Contains(pico), "PICO loader startup");
    Require(!tokens.Contains("AndroidXrApplicationId"), "application ID independent XR detection");
    foreach (string implementation in new[] { "canOpen", "PickMacTrack", "OpenFilePanel",
        "PickLinuxTrack", "PickWindowsTrack", "PickAppleTrack" })
        Require(tokens.Contains(implementation) == (implementation == picker), implementation);
    var methods = roots.SelectMany(r => r.DescendantNodes().OfType<MethodDeclarationSyntax>()).ToList();
    // Release builds have one CLI entry point, restricted to opening beats on Linux.
    bool linuxPlayer = !editor && symbols.Contains("UNITY_STANDALONE_LINUX");
    Require(tokens.Contains("--beat-link") == linuxPlayer, "Linux beat launch option");
    var argumentReaders = roots.SelectMany(root => root.DescendantTokens())
        .Where(t => t.ValueText == "GetCommandLineArgs")
        .Select(t => t.Parent?.AncestorsAndSelf().OfType<MethodDeclarationSyntax>().FirstOrDefault()?.Identifier.ValueText)
        .ToList();
    Require(argumentReaders.Remove("LaunchBeat") == linuxPlayer, "Linux beat argument reader");
    Require((argumentReaders.Count > 0) == diagnostics, "diagnostic command line arguments");
    foreach (string name in new[] { "UiSetFeel", "UiSetBackground", "PaletteName", "HasTrackPicker" })
        Require(methods.Any(m => m.Identifier.ValueText == name), name);
    foreach (string name in new[] { "FillSources", "Execute" })
    {
        var method = methods.Single(m => m.Identifier.ValueText == name);
        Require(method.DescendantNodes().OfType<IfStatementSyntax>().Any(branch =>
            branch.Condition.DescendantTokens().Any(t => t.ValueText == "CanOpenTrack")
            && branch.Statement.DescendantTokens().Any(t => t.ValueText == (name == "FillSources" ? "OpenTrack" : "OpenUserTrack"))),
            name + " guards file picking");
    }
    if (symbols.Contains(xr))
    {
        var request = methods.Single(m => m.Identifier.ValueText == "Boot")
            .DescendantNodes().OfType<IfStatementSyntax>()
            .Single(branch => branch.Statement.DescendantTokens().Any(t => t.ValueText == "RequestUserPermission"));
        Require(request.Condition.DescendantTokens().Any(t => t.ValueText == "Immersive"), "active immersive session");
    }
    Console.WriteLine($"{profile} player source checks passed");
}
