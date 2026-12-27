using System;
using System.Collections.Generic;
using Core.Services.Configurations.Audio;
using Core.DI;
using Core.Services.Audio;
using UnityEditor;
using UnityEngine;

namespace Core.Editor.Audio
{
    public class AudioDebuggerWindow : EditorWindow
    {
        private static readonly Color PlayedColor = new(0.55f, 0.85f, 0.55f);
        private static readonly Color WarnColor = new(0.95f, 0.75f, 0.35f);
        private static readonly Color ErrorColor = new(0.95f, 0.45f, 0.45f);
        private static readonly Color VoiceColor = new(0.3f, 0.8f, 1f);

        private readonly List<SfxVoiceInfo> _voices = new();
        private readonly List<SfxTriggerRecord> _triggers = new();
        private readonly List<SfxId> _missing = new();

        private Vector2 _scroll;
        private string _filter = string.Empty;
        private bool _pauseLog;
        private bool _problemsOnly;
        private bool _drawInScene = true;
        private bool _showMissing;
        private SfxId _testId = SfxId.UI_Click;
        private int _seenVersion = -1;
        private float _nextMissingRefresh;

        [MenuItem("Core Engine/Audio/Audio Debugger")]
        private static void Open() => GetWindow<AudioDebuggerWindow>("Audio Debugger");

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            RefreshMissing();
        }

        private void OnDisable() => SceneView.duringSceneGui -= OnSceneGUI;

        private void OnInspectorUpdate()
        {
            if (Application.isPlaying)
                Repaint();
        }

        private void OnGUI()
        {
            DrawToolbar();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            if (!Application.isPlaying || !Container.TryResolve(out AudioService audio) || audio.Sfx == null)
            {
                EditorGUILayout.HelpBox("Музыка, голоса и лог доступны в Play Mode, когда AudioService зарегистрирован.", MessageType.Info);
                DrawMissing();
                EditorGUILayout.EndScrollView();
                return;
            }

            DrawMusic(audio);
            DrawPool(audio.Sfx);
            DrawVoices(audio.Sfx);
            DrawTest(audio);
            DrawMissing();
            DrawLog(audio.Sfx);

            EditorGUILayout.EndScrollView();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _filter = EditorGUILayout.TextField(_filter, EditorStyles.toolbarSearchField, GUILayout.MinWidth(120));
                _problemsOnly = GUILayout.Toggle(_problemsOnly, "Только проблемы", EditorStyles.toolbarButton);
                _pauseLog = GUILayout.Toggle(_pauseLog, "Пауза лога", EditorStyles.toolbarButton);

                bool drawInScene = GUILayout.Toggle(_drawInScene, "В сцене", EditorStyles.toolbarButton);
                if (drawInScene != _drawInScene)
                {
                    _drawInScene = drawInScene;
                    SceneView.RepaintAll();
                }

                if (GUILayout.Button("Очистить", EditorStyles.toolbarButton)
                    && Application.isPlaying && Container.TryResolve(out AudioService audio) && audio.Sfx != null)
                {
                    audio.Sfx.ClearTriggers();
                    _triggers.Clear();
                }
            }
        }

        private static void DrawMusic(AudioService audio)
        {
            EditorGUILayout.LabelField("Музыка и эмбиент", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Музыка", Describe(audio.MusicSource));
                EditorGUILayout.LabelField("Эмбиент", Describe(audio.AmbientSource));
            }
        }

        private static string Describe(AudioSource source) =>
            source == null || source.clip == null ? "—" : $"{source.clip.name}  v{source.volume:0.00}{(source.isPlaying ? string.Empty : "  (стоит)")}";

        private static void DrawPool(SfxPlayer sfx)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Пул", EditorStyles.boldLabel);

            int active = sfx.ActiveCount;
            Rect rect = EditorGUILayout.GetControlRect();
            EditorGUI.ProgressBar(rect, active / (float)Mathf.Max(1, sfx.MaxPoolSize),
                $"Играет {active}  ·  создано {sfx.PoolSize}  ·  максимум {sfx.MaxPoolSize}");
        }

        private void DrawVoices(SfxPlayer sfx)
        {
            sfx.CopyActiveVoices(_voices);

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField($"Активные голоса ({_voices.Count})", EditorStyles.boldLabel);

            if (_voices.Count == 0)
            {
                EditorGUILayout.LabelField("Ничего не играет.", EditorStyles.miniLabel);
                return;
            }

            Vector3 listener = sfx.Listener != null ? sfx.Listener.position : Vector3.zero;

            foreach (SfxVoiceInfo voice in _voices)
            {
                if (!MatchesFilter(voice.Id))
                    continue;

                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    if (GUILayout.Button(voice.Id.ToString(), EditorStyles.linkLabel, GUILayout.Width(190)))
                        PingDefinition(voice.Definition);

                    string channel = voice.Definition != null ? voice.Definition.Channel.ToString() : "?";
                    GUILayout.Label(channel, GUILayout.Width(55));
                    GUILayout.Label(voice.Clip != null ? voice.Clip.name : "—", GUILayout.MinWidth(80));

                    string time = voice.Scheduled
                        ? "ждёт"
                        : voice.Clip != null ? $"{voice.PlaybackTime:0.00}/{voice.Clip.length:0.00}" : string.Empty;
                    GUILayout.Label(time, GUILayout.Width(80));
                    GUILayout.Label(BuildFlags(voice), GUILayout.Width(110));

                    string distance = voice.Spatial ? $"{Vector3.Distance(listener, voice.Position):0.0} м" : "2D";
                    GUILayout.Label(distance, GUILayout.Width(55));
                    GUILayout.Label($"v{voice.Volume:0.00} p{voice.Pitch:0.00}", GUILayout.Width(80));

                    if (GUILayout.Button("Стоп", EditorStyles.miniButton, GUILayout.Width(40)))
                        sfx.Stop(voice.Handle, true);
                }
            }
        }

        private void DrawTest(AudioService audio)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Тест", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                _testId = (SfxId)EditorGUILayout.EnumPopup(_testId);

                if (GUILayout.Button("2D", GUILayout.Width(40)))
                    audio.PlaySfx(_testId);

                if (GUILayout.Button("Перед камерой", GUILayout.Width(110)))
                {
                    UnityEngine.Camera camera = UnityEngine.Camera.main;
                    Vector3 position = camera != null
                        ? camera.transform.position + camera.transform.forward * 5f
                        : audio.Sfx.Listener.position;
                    audio.PlaySfxAt(_testId, position);
                }

                if (GUILayout.Button("Остановить всё", GUILayout.Width(110)))
                    audio.StopAllSfx();
            }
        }

        private void DrawMissing()
        {
            if (EditorApplication.timeSinceStartup > _nextMissingRefresh)
                RefreshMissing();

            EditorGUILayout.Space(4);
            _showMissing = EditorGUILayout.Foldout(_showMissing, $"Без определения или клипов ({_missing.Count})", true);

            if (!_showMissing)
                return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (_missing.Count == 0)
                    EditorGUILayout.LabelField("Всем ID назначены клипы.", EditorStyles.miniLabel);

                foreach (SfxId id in _missing)
                    EditorGUILayout.LabelField(id.ToString(), EditorStyles.miniLabel);
            }
        }

        private void DrawLog(SfxPlayer sfx)
        {
            if (!_pauseLog && sfx.TriggerVersion != _seenVersion)
            {
                sfx.CopyRecentTriggers(_triggers);
                _seenVersion = sfx.TriggerVersion;
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField($"Лог запусков ({_triggers.Count})", EditorStyles.boldLabel);

            float now = Time.unscaledTime;
            Color previous = GUI.contentColor;

            foreach (SfxTriggerRecord record in _triggers)
            {
                if (_problemsOnly && record.Result == SfxTriggerResult.Played && record.EvictedId == SfxId.None)
                    continue;

                if (!MatchesFilter(record.Id))
                    continue;

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label($"-{now - record.Time:0.00}с", GUILayout.Width(60));
                    GUILayout.Label($"f{record.Frame}", GUILayout.Width(60));
                    GUILayout.Label(record.Id.ToString(), GUILayout.Width(190));
                    GUILayout.Label(OriginLabel(record.Origin), GUILayout.Width(70));

                    GUI.contentColor = ResultColor(record);
                    GUILayout.Label(ResultLabel(record), GUILayout.MinWidth(120));
                    GUI.contentColor = previous;

                    GUILayout.Label(record.Positioned ? FormatPosition(record.Position) : "2D", GUILayout.Width(150));
                }
            }

            GUI.contentColor = previous;
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            if (!_drawInScene || !Application.isPlaying || !Container.TryResolve(out AudioService audio) || audio.Sfx == null)
                return;

            audio.Sfx.CopyActiveVoices(_voices);

            // В 2D-режиме сцены плоскость игры — XY, иначе круги были бы видны с ребра.
            Vector3 normal = sceneView.in2DMode ? Vector3.forward : Vector3.up;

            foreach (SfxVoiceInfo voice in _voices)
            {
                if (!voice.Spatial || voice.Definition == null)
                    continue;

                Handles.color = VoiceColor;
                Handles.DrawWireDisc(voice.Position, normal, voice.Definition.MinDistance);
                Handles.color = new Color(VoiceColor.r, VoiceColor.g, VoiceColor.b, 0.25f);
                Handles.DrawWireDisc(voice.Position, normal, voice.Definition.MaxDistance);
                Handles.Label(voice.Position + Vector3.up * 0.5f, voice.Id.ToString(), EditorStyles.whiteMiniLabel);
            }

            if (audio.Sfx.Listener != null)
            {
                Handles.color = Color.yellow;
                Vector3 listener = audio.Sfx.Listener.position;
                Handles.DrawWireCube(listener, Vector3.one * 0.6f);
                Handles.Label(listener + Vector3.up * 0.6f, "Listener", EditorStyles.whiteMiniLabel);
            }
        }

        private void RefreshMissing()
        {
            _nextMissingRefresh = (float)EditorApplication.timeSinceStartup + 2f;
            _missing.Clear();

            AudioConfig config = LoadConfig();
            foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
            {
                if (id == SfxId.None)
                    continue;

                if (config == null || config.Sfx == null || !config.Sfx.TryGetValue(id, out SfxDefinition definition)
                    || definition == null || !definition.HasClips)
                    _missing.Add(id);
            }
        }

        private bool MatchesFilter(SfxId id)
            => string.IsNullOrEmpty(_filter) || id.ToString().IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0;

        private static void PingDefinition(SfxDefinition definition)
        {
            if (definition == null)
                return;

            EditorGUIUtility.PingObject(definition);
            Selection.activeObject = definition;
        }

        private static string BuildFlags(SfxVoiceInfo voice)
        {
            var flags = new List<string>(4);

            if (voice.Spatial)
                flags.Add("3D");
            if (voice.Definition != null && voice.Definition.Loop)
                flags.Add("loop");
            if (voice.Following)
                flags.Add("follow");
            if (voice.Fading)
                flags.Add("fade");

            return string.Join(" ", flags);
        }

        private static string OriginLabel(SfxOrigin origin) => origin switch
        {
            SfxOrigin.Sent => "→ сеть",
            SfxOrigin.Received => "← сеть",
            _ => "локально"
        };

        private static string ResultLabel(SfxTriggerRecord record)
        {
            string result = record.Result switch
            {
                SfxTriggerResult.Played => "играет",
                SfxTriggerResult.Missing => "нет клипа",
                SfxTriggerResult.Throttled => "MinInterval",
                SfxTriggerResult.OutOfRange => "далеко",
                SfxTriggerResult.NoVoice => "нет голоса",
                _ => record.Result.ToString()
            };

            return record.EvictedId != SfxId.None ? $"{result}, вытеснил {record.EvictedId}" : result;
        }

        private static Color ResultColor(SfxTriggerRecord record)
        {
            switch (record.Result)
            {
                case SfxTriggerResult.Played:
                    return record.EvictedId != SfxId.None ? WarnColor : PlayedColor;
                case SfxTriggerResult.Missing:
                case SfxTriggerResult.NoVoice:
                    return ErrorColor;
                default:
                    return WarnColor;
            }
        }

        private static string FormatPosition(Vector3 position) => $"({position.x:0.0}, {position.y:0.0}, {position.z:0.0})";

        internal static AudioConfig LoadConfig()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioConfig");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<AudioConfig>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }
    }
}
