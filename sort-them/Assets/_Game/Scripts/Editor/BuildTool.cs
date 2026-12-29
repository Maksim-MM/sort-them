using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.AddressableAssets.Initialization;

namespace SortThem.Editor
{
    public static class BuildTool
    {
        const string ProjectSettingsPath = "ProjectSettings/ProjectSettings.asset";

        [MenuItem("SortThem/Build WebGL")]
        public static void BuildWebGL() => Build("Builds/WebGL", BuildOptions.None);

        [MenuItem("SortThem/Build WebGL (Profiler)")]
        public static void BuildWebGLProfiler()
        {
            var prev = PlayerSettings.insecureHttpOption;
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            try { Build("Builds/WebGL_Profile", BuildOptions.Development | BuildOptions.ConnectWithProfiler); }
            finally { PlayerSettings.insecureHttpOption = prev; }
        }

        [MenuItem("SortThem/Build WebGL (Diag)")]
        public static void BuildWebGLDiag()
        {
            var prevHttp = PlayerSettings.insecureHttpOption;
            var prevExc = PlayerSettings.WebGL.exceptionSupport;
            var prevDiag = PlayerSettings.WebGL.showDiagnostics;
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace;
            PlayerSettings.WebGL.showDiagnostics = true;
            try { Build("Builds/WebGL/WebGL_Diag", BuildOptions.None); }
            finally
            {
                PlayerSettings.insecureHttpOption = prevHttp;
                PlayerSettings.WebGL.exceptionSupport = prevExc;
                PlayerSettings.WebGL.showDiagnostics = prevDiag;
            }
        }

        static void EnsureWebGLTarget()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            AddressablesRuntimeProperties.ClearCachedPropertyValues();
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            string target = settings.profileSettings.EvaluateString(settings.activeProfileId, "[BuildTarget]");
            if (target != "WebGL")
                throw new BuildFailedException($"Addressables [BuildTarget] = {target}, ожидается WebGL");
        }

        static bool Build(string folder, BuildOptions buildOptions)
        {
            EnsureWebGLTarget();
            CarAddressables.EnsureSet();
            string output = Path.Combine(Directory.GetCurrentDirectory(), folder);
            var scenes = new System.Collections.Generic.List<string>();
            foreach (var scene in EditorBuildSettings.scenes) if (scene.enabled && scene.path != TitleSceneBuilder.BootstrapScene) scenes.Add(scene.path);
            if (scenes.Count == 0) scenes.Add(Paths.MainScene);
            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = buildOptions
            };
            byte[] projectSettings = File.ReadAllBytes(ProjectSettingsPath);
            bool fontsIncluded = FontAddressables.SetIncludeInBuild(false);
            bool consoleTexIncluded = ConsoleTexturesAddressables.SetIncludeInBuild(false);
            BuildReport report;
            try { report = BuildPipeline.BuildPlayer(options); }
            finally
            {
                FontAddressables.SetIncludeInBuild(fontsIncluded);
                ConsoleTexturesAddressables.SetIncludeInBuild(consoleTexIncluded);
                File.WriteAllBytes(ProjectSettingsPath, projectSettings);
            }
            var s = report.summary;
            Debug.Log($"SortThem: WebGL build {s.result}, size {s.totalSize / (1024f * 1024f):0.0} MB, time {s.totalTime.TotalSeconds:0} s, errors {s.totalErrors}, warnings {s.totalWarnings}, output {s.outputPath}");
            bool ok = s.result == BuildResult.Succeeded && PackCars(output);
            if (Application.isBatchMode && !ok) EditorApplication.Exit(1);
            return ok;
        }

        static bool PackCars(string output)
        {
            const string folder = "StreamingAssets/aa/WebGL";
            string dir = Path.Combine(output, folder);
            foreach (string old in Directory.GetFiles(dir, "*.bundle.bin")) File.Delete(old);
            var entries = new System.Collections.Generic.List<string>();
            foreach (string file in Directory.GetFiles(dir, "cars_assets_*.bundle"))
            {
                byte[] data = File.ReadAllBytes(file);
                using (var target = File.Create(file + ".bin"))
                using (var gzip = new GZipStream(target, System.IO.Compression.CompressionLevel.Optimal))
                    gzip.Write(data, 0, data.Length);
                entries.Add($"'{folder}/{Path.GetFileName(file)}': {data.Length}");
                Debug.Log($"SortThem: packed {Path.GetFileName(file)}, {data.Length / 1e6f:0.0} -> {new FileInfo(file + ".bin").Length / 1e6f:0.0} MB");
            }
            return entries.Count > 0 && Patch(Path.Combine(output, "index.html"), "var packedFiles = {};", "var packedFiles = { " + string.Join(", ", entries) + " };", false);
        }

        [MenuItem("SortThem/Build WebGL (CrazyGames)")]
        public static void BuildWebGLCrazyGames()
        {
            const string folder = "Builds/WebGL_CrazyGames";
            if (!Build(folder, BuildOptions.None)) return;
            string dir = Path.Combine(Directory.GetCurrentDirectory(), folder);
            string index = Path.Combine(dir, "index.html");
            string loader = Path.Combine(dir, "playgama-bridge-unity.js");
            string config = Path.Combine(dir, "playgama-bridge-config.json");
            bool ok = Patch(index, "        <link rel=\"preconnect\" href=\"https://bridge.playgama.com\">\n", "", false)
                && Patch(index, "        <script src=\"./playgama-bridge-unity.js\"></script>", CrazyGamesLoadingBar + "        <script src=\"./playgama-bridge-unity.js\"></script>", false)
                && Patch(loader, CdnBridgeBlock, "addLocalBridge()\n", false)
                && Patch(loader, "bridge.setGameLoadingProgress(", "setLoadingBar(", true)
                && Patch(config, "{\n", "{\n    \"disableLoadingLogo\": true,\n", false);
            Debug.Log($"SortThem: CrazyGames patch {(ok ? "done" : "FAILED")}, output {dir}");
            if (Application.isBatchMode && !ok) EditorApplication.Exit(1);
        }

        const string CdnBridgeBlock =
            "bridgeScript = document.createElement('script')\n" +
            "bridgeScript.src = 'https://bridge.playgama.com/v2/stable/playgama-bridge.js'\n" +
            "bridgeScript.onload = initializeBridge\n" +
            "bridgeScript.onerror = addLocalBridge\n" +
            "\n" +
            "bridgeTimeout = setTimeout(() => {\n" +
            "    console.warn('CDN bridge failed to load within 2 seconds, loading local bridge')\n" +
            "    addLocalBridge()\n" +
            "}, 2000)\n" +
            "\n" +
            "document.head.appendChild(bridgeScript)\n";

        const string CrazyGamesLoadingBar =
            "        <div id=\"loading-bar\" style=\"position:fixed;left:30%;width:40%;top:50%;height:8px;margin-top:-4px;background:#3a3a3a;border-radius:4px;overflow:hidden;z-index:10;\"><div id=\"loading-fill\" style=\"width:0%;height:100%;background:#FFD138;transition:width 0.3s;\"></div></div>\n" +
            "        <script>\n" +
            "            function setLoadingBar(p) {\n" +
            "                window.bridge.setGameLoadingProgress(p);\n" +
            "                document.getElementById('loading-fill').style.width = Math.min(p, 100) + '%';\n" +
            "                if (p >= 100) document.getElementById('loading-bar').style.display = 'none';\n" +
            "            }\n" +
            "        </script>\n";

        static bool Patch(string path, string from, string to, bool all)
        {
            string text = File.ReadAllText(path);
            int at = text.IndexOf(from, System.StringComparison.Ordinal);
            if (at < 0)
            {
                Debug.LogError($"SortThem: WebGL patch: text not found in {Path.GetFileName(path)}: {from.Split('\n')[0]}");
                return false;
            }
            text = all ? text.Replace(from, to) : text.Substring(0, at) + to + text.Substring(at + from.Length);
            File.WriteAllText(path, text);
            return true;
        }
    }
}
