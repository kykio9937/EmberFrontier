using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class InterviewBuild
{
    static readonly string[] FieldKit = {
        "Alien", "ArrowLeft", "ArrowRight", "Base", "Box", "Button", "Cell", "Chapters",
        "Currency", "Heart", "Hospital", "Information", "MapArrow", "Neon", "RustBar",
        "Shield", "Subway", "Track", "Wasteland"
    };

    static string NextOutput()
    {
        var root = Environment.GetEnvironmentVariable("EMBER_BUILD_ROOT") ?? "D:/";
        Directory.CreateDirectory(root);
        const string prefix = "EmberFrontier_Interview";
        int version = 30;
        foreach (var folder in Directory.EnumerateDirectories(root, prefix + "*"))
        {
            if (int.TryParse(Path.GetFileName(folder).Substring(prefix.Length), out int number))
                version = Math.Max(version, number);
        }
        return Path.Combine(root, prefix + (version + 1), "Build", "EmberFrontier.exe");
    }

    // 仅限制本机环境素材的 Windows 导入尺寸，保留更低的既有上限。
    static void LimitEnvironmentTextures()
    {
        var folders = new[] {
            "Assets/ApocalypticWasteland/UrbanAssets/Textures",
            "Assets/beffio/The Hunt/Content/Textures/Model Textures/Raindrops",
            "Assets/beffio/The Hunt/Content/Textures/Model Textures/Dumpster",
            "Assets/ApocalypticWasteland/Rocks"
        }.Where(AssetDatabase.IsValidFolder).ToArray();
        if (folders.Length == 0) return;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", folders))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            // 仅收紧岩石及垃圾箱的辅助贴图，保留颜色贴图和近景细节。
            if (path.StartsWith("Assets/ApocalypticWasteland/Rocks/") || path.Contains("/Model Textures/Dumpster/"))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                if (!name.EndsWith("_Normal", StringComparison.OrdinalIgnoreCase)
                    && !name.EndsWith("_Metallic", StringComparison.OrdinalIgnoreCase)
                    && !name.EndsWith("_MetallicSmoothness", StringComparison.OrdinalIgnoreCase)) continue;
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture || Mathf.Max(texture.width, texture.height) <= 2048) continue;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
            var settings = importer.GetPlatformTextureSettings("Standalone");
            if (settings.maxTextureSize <= 2048) continue;
            settings.overridden = true;
            settings.maxTextureSize = 2048;
            importer.SetPlatformTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }

    static void ValidateLoadout()
    {
        var importer = AssetImporter.GetAtPath("Assets/Resources/Assault16/Assault16.FBX") as ModelImporter;
        if (!importer) throw new InvalidOperationException("Missing Assault16 arms");
        // RifleView extracts the arms submesh in the player.
        if (!importer.isReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
        }
        var nova = Resources.Load<GameObject>("Nova/Nova");
        if (!nova || new[] { "Muzzle", "RightGrip", "LeftGrip", "SciFiRifle/magazine" }.Any(path => !nova.transform.Find(path))
            || !Resources.Load<Texture2D>("Assault16/hands_D") || !Resources.Load<Texture2D>("Assault16/hands_N")
            || !Resources.LoadAll<AnimationClip>("Assault16/Assault16").Any(c => c.name == "Take 001"))
            throw new InvalidOperationException("Incomplete NOVA view or arms");
        var required = "Air Battle BossHit BossRoar City Concrete1 Concrete2 Concrete3 Concrete4 DoorClose DoorLocked DoorOpen EmptyClick Engine Fortress Gravel1 Gravel2 Gravel3 Gravel4 Gunshot Hospital Menu Metal1 Metal2 Metal3 Metal4 Orbit PetrifyBreak Pickup Reload RifleShot Siege Signal SlashHit SlashSwing Station Ticket Training UiClick Void WeaponSwitch Wind";
        foreach (var key in required.Split(' '))
            if (!Resources.Load<AudioClip>("Audio/FieldAudio/" + key))
                throw new InvalidOperationException("Missing FieldAudio/" + key);
    }

    public static void Run()
    {
        var missing = FieldKit.Where(name => Resources.Load<Sprite>("UI/FieldKit/" + name) == null).ToArray();
        if (missing.Length > 0)
            throw new InvalidOperationException("缺少 FieldKit Sprite 或导入设置错误：" + string.Join(", ", missing));
        foreach (var folder in new[] { "Assets/Loft7B", "Assets/Resources/Melee2Sword", "Assets/Resources/UI/HeatMenu", "Assets/Space" })
            if (!AssetDatabase.IsValidFolder(folder) || Directory.GetFiles(folder, "*", SearchOption.AllDirectories).All(f => f.EndsWith(".meta")))
                throw new DirectoryNotFoundException("缺少演示资源：" + folder);

        ValidateLoadout();
        LimitEnvironmentTextures();
        var output = NextOutput();
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            target = BuildTarget.StandaloneWindows64,
            locationPathName = output,
            options = BuildOptions.CompressWithLz4HC
        }).summary;
        Debug.Log($"[INTERVIEW] {result.result} errors={result.totalErrors} warnings={result.totalWarnings} path={output}");
        if (result.result != BuildResult.Succeeded) throw new InvalidOperationException("Build failed");
    }
}
