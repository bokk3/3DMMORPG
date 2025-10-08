using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Unity Editor build script for automated building of the MMORPG
/// Supports building for multiple platforms with proper configuration
/// </summary>
public class BuildScript
{
    private static readonly string BuildPath = Path.Combine(Application.dataPath, "..", "Builds");
    
    [MenuItem("Build/Build All Platforms")]
    public static void BuildAllPlatforms()
    {
        Debug.Log("🚀 Starting automated build for all platforms...");
        
        CreateBuildDirectories();
        
        // Build for all platforms
        BuildWindows();
        BuildWindowsServer();
        BuildLinux();
        BuildLinuxServer();
        BuildMac();
        BuildWebGL();
        
        Debug.Log("✅ All platform builds completed!");
    }
    
    [MenuItem("Build/Build Windows Client")]
    public static void BuildWindows()
    {
        BuildForPlatform(
            BuildTarget.StandaloneWindows64,
            Path.Combine(BuildPath, "Windows", "MMORPGClient.exe"),
            "Windows Client"
        );
    }
    
    [MenuItem("Build/Build Windows Server")]
    public static void BuildWindowsServer()
    {
        BuildForPlatform(
            BuildTarget.StandaloneWindows64,
            Path.Combine(BuildPath, "Windows", "MMORPGServer.exe"),
            "Windows Server",
            true
        );
    }
    
    [MenuItem("Build/Build Linux Client")]
    public static void BuildLinux()
    {
        BuildForPlatform(
            BuildTarget.StandaloneLinux64,
            Path.Combine(BuildPath, "Linux", "MMORPGClient.x86_64"),
            "Linux Client"
        );
    }
    
    [MenuItem("Build/Build Linux Server")]
    public static void BuildLinuxServer()
    {
        BuildForPlatform(
            BuildTarget.StandaloneLinux64,
            Path.Combine(BuildPath, "Linux", "MMORPGServer.x86_64"),
            "Linux Server",
            true
        );
    }
    
    [MenuItem("Build/Build Mac Client")]
    public static void BuildMac()
    {
        BuildForPlatform(
            BuildTarget.StandaloneOSX,
            Path.Combine(BuildPath, "Mac", "MMORPG.app"),
            "Mac Client"
        );
    }
    
    [MenuItem("Build/Build WebGL")]
    public static void BuildWebGL()
    {
        // WebGL-specific settings
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.memorySize = 256;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace;
        
        BuildForPlatform(
            BuildTarget.WebGL,
            Path.Combine(BuildPath, "WebGL"),
            "WebGL Client"
        );
    }
    
    /// <summary>
    /// Command line build entry point
    /// </summary>
    public static void BuildGame()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool isServer = Array.Exists(args, arg => arg == "-server");
        
        BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
        string buildPath = GetBuildPath(target, isServer);
        
        BuildForPlatform(target, buildPath, $"{target} {(isServer ? "Server" : "Client")}", isServer);
    }
    
    private static void BuildForPlatform(BuildTarget target, string buildPath, string buildName, bool isServer = false)
    {
        Debug.Log($"🔨 Building {buildName}...");
        
        try
        {
            // Configure build settings
            ConfigureBuildSettings(target, isServer);
            
            // Get scenes to build
            string[] scenes = GetScenesToBuild();
            
            // Build options
            BuildOptions options = GetBuildOptions(isServer);
            
            // Build
            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = buildPath,
                target = target,
                options = options
            };
            
            var result = BuildPipeline.BuildPlayer(buildPlayerOptions);
            
            if (result.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log($"✅ {buildName} build completed successfully!");
                Debug.Log($"📁 Build location: {buildPath}");
                Debug.Log($"📊 Build size: {FormatBytes(result.summary.totalSize)}");
                Debug.Log($"⏱️ Build time: {result.summary.totalTime}");
            }
            else
            {
                Debug.LogError($"❌ {buildName} build failed!");
                foreach (var step in result.steps)
                {
                    if (step.messages.Length > 0)
                    {
                        foreach (var message in step.messages)
                        {
                            if (message.type == LogType.Error)
                            {
                                Debug.LogError($"Build Error: {message.content}");
                            }
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Exception during {buildName} build: {e.Message}");
            throw;
        }
    }
    
    private static void ConfigureBuildSettings(BuildTarget target, bool isServer)
    {
        // General settings
        PlayerSettings.productName = "Unity 3D MMORPG";
        PlayerSettings.companyName = "YourCompany";
        PlayerSettings.bundleVersion = "1.0.0";
        
        // Platform-specific settings
        switch (target)
        {
            case BuildTarget.StandaloneWindows64:
                ConfigureWindowsSettings(isServer);
                break;
            case BuildTarget.StandaloneLinux64:
                ConfigureLinuxSettings(isServer);
                break;
            case BuildTarget.StandaloneOSX:
                ConfigureMacSettings();
                break;
            case BuildTarget.WebGL:
                ConfigureWebGLSettings();
                break;
        }
        
        // Server-specific settings
        if (isServer)
        {
            PlayerSettings.runInBackground = true;
            PlayerSettings.displayResolutionDialog = ResolutionDialogSetting.Disabled;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultIsFullScreen = false;
        }
        
        // Networking defines
        string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
        if (!defines.Contains("MIRROR"))
        {
            defines += ";MIRROR";
            PlayerSettings.SetScriptingDefineSymbolsForGroup(EditorUserBuildSettings.selectedBuildTargetGroup, defines);
        }
    }
    
    private static void ConfigureWindowsSettings(bool isServer)
    {
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, PlayerSettings.GetIconsForTargetGroup(BuildTargetGroup.Unknown));
        
        if (isServer)
        {
            // Server-specific Windows settings
            PlayerSettings.resizableWindow = false;
            PlayerSettings.visibleInBackground = true;
        }
    }
    
    private static void ConfigureLinuxSettings(bool isServer)
    {
        if (isServer)
        {
            // Headless server settings for Linux
            PlayerSettings.usePlayerLog = true;
            EditorUserBuildSettings.standaloneBuildSubtarget = StandaloneBuildSubtarget.Server;
        }
    }
    
    private static void ConfigureMacSettings()
    {
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, PlayerSettings.GetIconsForTargetGroup(BuildTargetGroup.Unknown));
        PlayerSettings.macRetinaSupport = true;
    }
    
    private static void ConfigureWebGLSettings()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.memorySize = 256;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace;
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        PlayerSettings.WebGL.dataCaching = true;
        
        // WebGL template
        PlayerSettings.WebGL.template = "PROJECT:Default";
    }
    
    private static BuildOptions GetBuildOptions(bool isServer)
    {
        BuildOptions options = BuildOptions.None;
        
        if (isServer)
        {
            // Server build options
#if UNITY_2021_2_OR_NEWER
            options |= BuildOptions.EnableHeadlessMode;
#endif
            options |= BuildOptions.EnableServerBuild;
        }
        
        // Add development build option if needed
        if (EditorUserBuildSettings.development)
        {
            options |= BuildOptions.Development;
        }
        
        return options;
    }
    
    private static string[] GetScenesToBuild()
    {
        // Get all scenes from build settings
        string[] scenes = new string[EditorBuildSettings.scenes.Length];
        for (int i = 0; i < EditorBuildSettings.scenes.Length; i++)
        {
            scenes[i] = EditorBuildSettings.scenes[i].path;
        }
        
        // If no scenes in build settings, use the main scene
        if (scenes.Length == 0)
        {
            scenes = new string[] { "Assets/Scenes/MainScene.unity" };
        }
        
        return scenes;
    }
    
    private static string GetBuildPath(BuildTarget target, bool isServer)
    {
        string platformPath = target.ToString();
        string executable = isServer ? "MMORPGServer" : "MMORPGClient";
        
        switch (target)
        {
            case BuildTarget.StandaloneWindows64:
                return Path.Combine(BuildPath, "Windows", $"{executable}.exe");
            case BuildTarget.StandaloneLinux64:
                return Path.Combine(BuildPath, "Linux", $"{executable}.x86_64");
            case BuildTarget.StandaloneOSX:
                return Path.Combine(BuildPath, "Mac", "MMORPG.app");
            case BuildTarget.WebGL:
                return Path.Combine(BuildPath, "WebGL");
            default:
                return Path.Combine(BuildPath, platformPath, executable);
        }
    }
    
    private static void CreateBuildDirectories()
    {
        string[] directories = {
            Path.Combine(BuildPath, "Windows"),
            Path.Combine(BuildPath, "Linux"),
            Path.Combine(BuildPath, "Mac"),
            Path.Combine(BuildPath, "WebGL")
        };
        
        foreach (string dir in directories)
        {
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
                Debug.Log($"📁 Created directory: {dir}");
            }
        }
    }
    
    private static string FormatBytes(ulong bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
    
    /// <summary>
    /// Post-build processing
    /// </summary>
    [UnityEditor.Callbacks.PostProcessBuild(1)]
    public static void OnPostprocessBuild(BuildTarget target, string pathToBuiltProject)
    {
        Debug.Log($"🎯 Post-processing build for {target}");
        
        // Make Linux executables executable
        if (target == BuildTarget.StandaloneLinux64 && pathToBuiltProject.EndsWith(".x86_64"))
        {
            try
            {
                string command = $"chmod +x \"{pathToBuiltProject}\"";
                System.Diagnostics.Process.Start("bash", $"-c \"{command}\"");
                Debug.Log($"✅ Made Linux executable: {pathToBuiltProject}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"⚠️ Could not make Linux executable: {e.Message}");
            }
        }
        
        // Copy additional files for server builds
        if (pathToBuiltProject.Contains("Server"))
        {
            CopyServerFiles(target, pathToBuiltProject);
        }
        
        Debug.Log($"✅ Post-processing completed for {target}");
    }
    
    private static void CopyServerFiles(BuildTarget target, string buildPath)
    {
        try
        {
            string buildDir = Path.GetDirectoryName(buildPath);
            
            // Create server configuration template
            string configPath = Path.Combine(buildDir, "server_config.json");
            if (!File.Exists(configPath))
            {
                string configTemplate = @"{
  ""ServerName"": ""Unity MMORPG Server"",
  ""MaxPlayers"": 100,
  ""Port"": 7777,
  ""Password"": """",
  ""MOTD"": ""Welcome to the Unity MMORPG Server!"",
  ""EnablePvP"": true,
  ""EnableGuilds"": true,
  ""SaveInterval"": 300,
  ""BackupInterval"": 3600,
  ""LogLevel"": 1
}";
                File.WriteAllText(configPath, configTemplate);
                Debug.Log($"📄 Created server config: {configPath}");
            }
            
            // Create startup script for Linux servers
            if (target == BuildTarget.StandaloneLinux64)
            {
                string scriptPath = Path.Combine(buildDir, "start_server.sh");
                string startupScript = @"#!/bin/bash
echo ""🚀 Starting Unity MMORPG Server...""
./MMORPGServer.x86_64 -batchmode -nographics -logFile server.log
";
                File.WriteAllText(scriptPath, startupScript);
                
                // Make startup script executable
                string command = $"chmod +x \"{scriptPath}\"";
                System.Diagnostics.Process.Start("bash", $"-c \"{command}\"");
                Debug.Log($"📜 Created startup script: {scriptPath}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Error copying server files: {e.Message}");
        }
    }
}