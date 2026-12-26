// AssetDeck — Unity connector status window.
//
// Deliberately small: the desktop app is the browser, this is only a health panel
// plus the two settings that have to live inside Unity (import folder + layout).

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AssetDeck
{
    public class AssetDeckWindow : EditorWindow
    {
        string _port = "8737";
        string _token = "";
        string _root = "Assets/AssetDeck";
        string _prefabName = "";
        string _lastPrefabMsg = "";
        int _layout;
        bool _auto = true;
        Vector2 _scroll;

        static readonly string[] Layouts = { "perAsset", "perAssetType", "flat" };
        static readonly string[] LayoutLabels =
        {
            "One folder per asset  →  AssetDeck/<asset>",
            "Type then asset      →  AssetDeck/<type>/<asset>",
            "Flat by type         →  AssetDeck/<type>",
        };

        [MenuItem("Tools/AssetDeck/Settings", false, 0)]
        public static void Open()
        {
            var win = GetWindow<AssetDeckWindow>(false, "AssetDeck", true);
            win.minSize = new Vector2(430, 460);
            win.Show();
        }

        [MenuItem("GameObject/AssetDeck/Save as Prefab to AssetDeck Disk", false, 10)]
        public static void SaveSelectedGameObjectToDisk()
        {
            SaveSelectedPrefabToDisk();
        }

        [MenuItem("Assets/AssetDeck/Save Prefab to AssetDeck Disk", false, 20)]
        public static void SaveSelectedAssetPrefabToDisk()
        {
            SaveSelectedPrefabToDisk();
        }

        [MenuItem("Tools/AssetDeck/Save Selected as Prefab to Disk", false, 15)]
        public static void SaveSelectedPrefabToDisk()
        {
            var target = Selection.activeGameObject ?? (Selection.activeObject as GameObject);
            if (target == null)
            {
                EditorUtility.DisplayDialog(
                    "AssetDeck — Save Prefab to Disk",
                    "Select a GameObject in the Scene Hierarchy (e.g. a house with doors, walls, windows, or particle effects) or a .prefab asset in the Project window first.",
                    "OK");
                return;
            }
            try
            {
                var msg = PrefabExporter.SaveToAssetDeck(target);
                Debug.Log("[AssetDeck] " + msg);
                EditorUtility.DisplayDialog("AssetDeck — Prefab Saved to Disk", msg, "OK");
            }
            catch (Exception e)
            {
                Debug.LogError("[AssetDeck] Save prefab failed: " + e.Message);
                EditorUtility.DisplayDialog("AssetDeck — Save Prefab Failed", e.Message, "OK");
            }
        }

        void OnEnable()
        {
            var c = Bridge.Config ?? new BridgeConfig();
            _port = c.port.ToString();
            _token = c.token ?? "";
            _root = string.IsNullOrEmpty(c.importRoot) ? "Assets/AssetDeck" : c.importRoot;
            _layout = Math.Max(0, Array.IndexOf(Layouts, (c.folderStructure ?? "perAsset").ToLowerInvariant()));
            _auto = c.autoConnect;
            EditorApplication.update += Repaint;
        }

        void OnDisable()
        {
            EditorApplication.update -= Repaint;
        }

        void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("AssetDeck", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Send Poly Haven & ambientCG assets straight into this project.",
                EditorStyles.miniLabel);
            EditorGUILayout.Space();

            /* ------------------------------------------------------- status */
            var connected = Bridge.Connected;
            var prev = GUI.color;
            GUI.color = connected ? new Color(0.55f, 0.9f, 0.6f) : new Color(0.9f, 0.65f, 0.4f);
            EditorGUILayout.LabelField(connected ? "● Connected to AssetDeck" : "● Not connected",
                EditorStyles.boldLabel);
            GUI.color = prev;

            if (!connected && !string.IsNullOrEmpty(Bridge.LastError))
                EditorGUILayout.HelpBox(Bridge.LastError, MessageType.Warning);

            if (!string.IsNullOrEmpty(Bridge.LastStatus))
                EditorGUILayout.LabelField("Last import", Bridge.LastStatus, EditorStyles.miniLabel);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(connected ? "Restart bridge" : "Connect", GUILayout.Height(24)))
                {
                    Bridge.Start();
                }
                if (GUILayout.Button("Disconnect", GUILayout.Height(24)))
                {
                    Bridge.Stop();
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Connection", EditorStyles.boldLabel);
            _port = EditorGUILayout.TextField("Port", _port);
            _token = EditorGUILayout.TextField("Token", _token);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reveal config folder"))
                {
                    // This project's AssetDeckConfig/, next to Assets/ — not the
                    // roaming AppData folder, which is a different thing.
                    var dir = ProjectConfigDir();
                    Directory.CreateDirectory(dir);
                    EditorUtility.RevealInFinder(dir);
                }
                if (GUILayout.Button("Open import log"))
                {
                    var log = Importer.ImportLogPath;
                    if (!File.Exists(log))
                    {
                        EditorUtility.DisplayDialog(
                            "AssetDeck",
                            "No import has run yet in this project.\n\nThe log is written every time " +
                            "an asset is imported from AssetDeck:\n\n" + log,
                            "OK");
                    }
                    else
                    {
                        EditorUtility.RevealInFinder(log);
                    }
                }
                if (GUILayout.Button("Reload config file"))
                {
                    if (Bridge.LoadConfig()) Bridge.Start();
                }
            }
            EditorGUILayout.HelpBox(
                "Port and token are written to AssetDeckConfig/assetdeck_config.json by the desktop app's " +
                "\"Install Unity connector\" button. Values typed here are saved locally when you press Connect.",
                MessageType.None);
            EditorGUILayout.LabelField("Config folder", ProjectConfigDir(), EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Import log", Importer.ImportLogPath, EditorStyles.miniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Copy log path"))
                {
                    EditorGUIUtility.systemCopyBuffer = Importer.ImportLogPath;
                }
                if (GUILayout.Button("Reveal log file", GUILayout.Height(18)))
                {
                    var log = Importer.ImportLogPath;
                    if (File.Exists(log)) EditorUtility.RevealInFinder(log);
                    else EditorUtility.DisplayDialog("AssetDeck", "No import has run yet.\n\n" + log, "OK");
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Import", EditorStyles.boldLabel);
            _root = EditorGUILayout.TextField("Folder", _root);
            _layout = EditorGUILayout.Popup("Layout", _layout, LayoutLabels);
            _auto = EditorGUILayout.Toggle("Connect on editor load", _auto);

            EditorGUILayout.Space();
            if (GUILayout.Button("Save & Connect", GUILayout.Height(28)))
            {
                Save();
                Bridge.Start();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Saved Prefabs (Save to Disk with All Dependencies)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Select any GameObject in the Scene Hierarchy (e.g. a house with walls, doors, windows, lights, and particle effects) or any .prefab in Project, then click below to save it permanently to your AssetDeck library on disk with all meshes, materials, textures, and particle assets.",
                MessageType.None);
            _prefabName = EditorGUILayout.TextField("Custom Name (optional)", _prefabName);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Save Selected as Prefab to Disk", GUILayout.Height(26)))
                {
                    var target = Selection.activeGameObject ?? (Selection.activeObject as GameObject);
                    if (target == null)
                    {
                        EditorUtility.DisplayDialog(
                            "AssetDeck",
                            "Select a GameObject in the Scene Hierarchy or a .prefab in the Project window first.",
                            "OK");
                    }
                    else
                    {
                        try
                        {
                            _lastPrefabMsg = PrefabExporter.SaveToAssetDeck(target, _prefabName);
                            Debug.Log("[AssetDeck] " + _lastPrefabMsg);
                        }
                        catch (Exception e)
                        {
                            _lastPrefabMsg = "Failed: " + e.Message;
                            Debug.LogError("[AssetDeck] " + _lastPrefabMsg);
                        }
                    }
                }
                if (GUILayout.Button("Reveal Prefabs Folder", GUILayout.Height(26)))
                {
                    var dir = Path.Combine(PrefabExporter.ResolvePrefabsLibraryRoot(), "prefabs");
                    Directory.CreateDirectory(dir);
                    EditorUtility.RevealInFinder(dir);
                }
            }
            if (!string.IsNullOrEmpty(_lastPrefabMsg))
                EditorGUILayout.HelpBox(_lastPrefabMsg, MessageType.Info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(
                "Unity " + Application.unityVersion + "  ·  connector " + Bridge.Version(),
                EditorStyles.miniLabel);

            EditorGUILayout.EndScrollView();
        }

        /// <summary>This project's AssetDeckConfig folder (sibling of Assets/).</summary>
        static string ProjectConfigDir()
        {
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            return Path.Combine(root, "AssetDeckConfig");
        }

        void Save()
        {
            int port;
            if (!int.TryParse(_port, out port) || port <= 0) port = 8737;

            Bridge.Config.port = port;
            Bridge.Config.token = _token;
            Bridge.Config.importRoot = string.IsNullOrEmpty(_root) ? "Assets/AssetDeck" : _root;
            Bridge.Config.folderStructure = Layouts[Mathf.Clamp(_layout, 0, Layouts.Length - 1)];
            Bridge.Config.autoConnect = _auto;

            Catalog.Root = Bridge.Config.importRoot;
            Catalog.FolderStructure = Bridge.Config.folderStructure;
        }
    }
}
