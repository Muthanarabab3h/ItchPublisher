using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MuthanaRebabah.ItchPublisher
{
    public class ItchPublisherWindow : EditorWindow
    {
        private const int MaxLogLines = 1000;
        private const string PendingPushKey = "MuthanaRebabah.ItchPublisher.PendingPush";

        private readonly ConcurrentQueue<string> butlerOutput = new ConcurrentQueue<string>();

        [SerializeField] private List<string> log = new List<string>();
        [SerializeField] private bool dryRun = true;
        [SerializeField] private string status = "";
        [SerializeField] private MessageType statusType = MessageType.None;
        [SerializeField] private string publishedUrl = "";

        private PublisherSettings settings;
        private Process process;
        private Vector2 logScroll;

        // Set by the buttons and handled in Poll, because both actions would break the layout inside OnGUI.
        private bool buildQueued;
        private bool cancelQueued;

        private string butlerPath;
        private bool loggedIn;
        private bool webGLInstalled;

        private bool IsBusy => buildQueued || process != null || SessionState.GetBool(PendingPushKey, false);

        [MenuItem("Tools/Itch Publisher")]
        public static void Open()
        {
            var window = GetWindow<ItchPublisherWindow>("Itch Publisher");
            window.minSize = new Vector2(460, 480);
        }

        private void OnEnable()
        {
            settings = PublisherSettings.Load();
            RefreshChecks();
            EditorApplication.update += Poll;
        }

        private void OnDisable()
        {
            EditorApplication.update -= Poll;
            Cancel();
        }

        private void OnFocus()
        {
            if (settings != null)
                RefreshChecks();
        }

        private void RefreshChecks()
        {
            butlerPath = Butler.Find(settings.butlerPath);
            loggedIn = Butler.HasLogin();
            webGLInstalled = WebGLBuilder.IsModuleInstalled;
        }

        private void OnGUI()
        {
            using (new EditorGUI.DisabledScope(IsBusy))
            {
                DrawSettings();
                DrawChecks();
            }

            DrawActions();
            DrawLog();
        }

        private void DrawSettings()
        {
            EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();

            settings.user = EditorGUILayout.TextField(new GUIContent("Itch User", "The name before .itch.io"), settings.user).Trim();
            settings.game = EditorGUILayout.TextField(new GUIContent("Game", "The last part of the game page address"), settings.game).Trim();
            settings.channel = EditorGUILayout.TextField("Channel", settings.channel).Trim();

            using (new EditorGUILayout.HorizontalScope())
            {
                settings.butlerPath = EditorGUILayout.TextField(
                    new GUIContent("Butler Path", "Leave empty to find butler on PATH"), settings.butlerPath).Trim();

                if (GUILayout.Button("Browse", GUILayout.Width(64)))
                {
                    var picked = EditorUtility.OpenFilePanel("Select butler", "", Application.platform == RuntimePlatform.WindowsEditor ? "exe" : "");
                    if (picked.Length > 0)
                    {
                        settings.butlerPath = picked;
                        GUI.changed = true;
                        GUI.FocusControl(null);
                    }
                }
            }

            if (EditorGUI.EndChangeCheck())
            {
                settings.Save();
                RefreshChecks();
            }

            EditorGUILayout.LabelField("Version", Application.version);
        }

        private void DrawChecks()
        {
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Status", EditorStyles.boldLabel);
                if (GUILayout.Button("Refresh", GUILayout.Width(64)))
                    RefreshChecks();
            }

            DrawCheck(butlerPath != null, "butler found", "butler not found. Install it or set its path.", Butler.InstallUrl);
            DrawCheck(loggedIn, "butler login found", "Not logged in. Run \"butler login\" in a terminal.", Butler.LoginUrl);
            DrawCheck(webGLInstalled, "WebGL module installed", "WebGL module missing. Add it to this Unity version in Unity Hub.", null);
        }

        private static void DrawCheck(bool ok, string okText, string problem, string helpUrl)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var icon = EditorGUIUtility.IconContent(ok ? "TestPassed" : "console.warnicon.sml").image;
                GUILayout.Label(new GUIContent(" " + (ok ? okText : problem), icon), GUILayout.Height(20));
                GUILayout.FlexibleSpace();
                if (!ok && helpUrl != null && EditorGUILayout.LinkButton("butler docs"))
                    Application.OpenURL(helpUrl);
            }
        }

        private void DrawActions()
        {
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(IsBusy))
                dryRun = EditorGUILayout.ToggleLeft("Dry run (build, then list the files without uploading)", dryRun);

            var problem = GetProblem();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(IsBusy || problem != null))
                {
                    if (GUILayout.Button("Build & Publish", GUILayout.Height(30)))
                        buildQueued = true;
                }

                using (new EditorGUI.DisabledScope(process == null))
                {
                    if (GUILayout.Button("Cancel", GUILayout.Height(30), GUILayout.Width(80)))
                        cancelQueued = true;
                }
            }

            if (problem != null && !IsBusy)
                EditorGUILayout.HelpBox(problem, MessageType.Info);
            if (status.Length > 0)
                EditorGUILayout.HelpBox(status, statusType);
            if (publishedUrl.Length > 0 && EditorGUILayout.LinkButton(publishedUrl))
                Application.OpenURL(publishedUrl);
        }

        private void DrawLog()
        {
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Log", EditorStyles.boldLabel);
                if (GUILayout.Button("Copy", GUILayout.Width(64)))
                    EditorGUIUtility.systemCopyBuffer = string.Join("\n", log);
            }

            using (var scroll = new EditorGUILayout.ScrollViewScope(logScroll, EditorStyles.helpBox, GUILayout.ExpandHeight(true)))
            {
                logScroll = scroll.scrollPosition;
                foreach (var line in log)
                    GUILayout.Label(line, EditorStyles.miniLabel);
            }
        }

        /// <summary>Returns the first reason publishing cannot start, or null.</summary>
        private string GetProblem()
        {
            if (settings.GetError() is string error)
                return error;
            if (!webGLInstalled)
                return "Install the WebGL module first.";
            if (butlerPath == null)
                return "Install butler first.";
            if (!dryRun && !loggedIn)
                return "Log in to butler first, or turn on Dry run.";
            if (!Butler.IsValidVersion(Application.version))
                return "Set a version in Player Settings, using letters, digits, spaces and . _ + -";
            if (WebGLBuilder.EnabledScenes.Length == 0)
                return "Add at least one scene to the build profile's scene list.";
            return null;
        }

        private void BuildAndPublish()
        {
            buildQueued = false;
            log.Clear();
            publishedUrl = "";

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                SetStatus("Cancelled.", MessageType.Warning);
                return;
            }

            AddLog("Building WebGL...");
            BuildSummary summary;
            try
            {
                summary = WebGLBuilder.Build(WebGLBuilder.EnabledScenes);
            }
            catch (Exception e)
            {
                AddLog(e.Message);
                SetStatus("The build could not start.", MessageType.Error);
                return;
            }

            if (summary.result != BuildResult.Succeeded)
            {
                AddLog($"Build {summary.result.ToString().ToLowerInvariant()} with {summary.totalErrors} error(s).");
                SetStatus("Nothing was uploaded. See the Console for build errors.", MessageType.Error);
                return;
            }

            AddLog($"Build finished in {summary.totalTime:mm\\:ss}.");

            // A build can trigger a script reload. The flag survives it, and Poll starts the push afterwards.
            SessionState.SetBool(PendingPushKey, true);
        }

        private void Poll()
        {
            if (buildQueued)
            {
                BuildAndPublish();
                return;
            }

            if (cancelQueued)
            {
                cancelQueued = false;
                Cancel();
                return;
            }

            if (process == null)
            {
                if (SessionState.GetBool(PendingPushKey, false) && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
                {
                    SessionState.EraseBool(PendingPushKey);
                    StartPush();
                }

                return;
            }

            // Read the exit state first, so no output can arrive between draining and finishing.
            var exited = process.HasExited;
            if (exited)
                process.WaitForExit();

            DrainOutput();
            if (exited)
                FinishPush();
        }

        private void StartPush()
        {
            try
            {
                var arguments = Butler.PushArguments(WebGLBuilder.OutputFolder, settings, Application.version, dryRun);
                AddLog("butler " + arguments);
                process = Butler.Start(butlerPath, arguments, butlerOutput.Enqueue);
                EditorApplication.LockReloadAssemblies();
                SetStatus(dryRun ? "Running butler (dry run)..." : "Uploading...", MessageType.Info);
            }
            catch (Exception e)
            {
                AddLog(e.Message);
                SetStatus("butler could not start.", MessageType.Error);
            }
        }

        private void FinishPush()
        {
            var exitCode = process.ExitCode;
            ReleaseProcess();

            if (exitCode != 0)
            {
                SetStatus($"butler failed with exit code {exitCode}. See the log.", MessageType.Error);
                return;
            }

            publishedUrl = settings.GameUrl;
            SetStatus(dryRun ? "Dry run finished. Nothing was uploaded." : "Published!", MessageType.Info);
        }

        private void Cancel()
        {
            if (process == null)
                return;

            try
            {
                process.Kill();
            }
            catch (InvalidOperationException)
            {
                // It finished just before the click.
            }

            ReleaseProcess();
            DrainOutput();
            AddLog("Cancelled.");
            SetStatus("Cancelled.", MessageType.Warning);
        }

        private void ReleaseProcess()
        {
            process.Dispose();
            process = null;
            EditorApplication.UnlockReloadAssemblies();
        }

        private void DrainOutput()
        {
            while (butlerOutput.TryDequeue(out var line))
                AddLog(line);
        }

        private void AddLog(string line)
        {
            log.Add(line);
            if (log.Count > MaxLogLines)
                log.RemoveAt(0);
            logScroll.y = float.MaxValue;
            Repaint();
        }

        private void SetStatus(string message, MessageType type)
        {
            status = message;
            statusType = type;
            Repaint();
        }
    }
}
