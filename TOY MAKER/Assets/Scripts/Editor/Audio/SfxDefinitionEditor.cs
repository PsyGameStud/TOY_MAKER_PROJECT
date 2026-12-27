using System.Collections.Generic;
using Core.Services.Audio;
using Core.Services.Configurations.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Core.Editor.Audio
{
    [CustomEditor(typeof(SfxDefinition))]
    public class SfxDefinitionEditor : UnityEditor.Editor
    {
        private static AudioSource _previewSource;

        private readonly List<SfxId> _usedBy = new();
        private int _lastClipIndex = -1;

        private void OnEnable() => RefreshUsage();

        private void OnDisable()
        {
            if (_previewSource != null && _previewSource.isPlaying)
                _previewSource.Stop();
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var definition = (SfxDefinition)target;

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Предпрослушка", EditorStyles.boldLabel);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Используется в", _usedBy.Count > 0 ? string.Join(", ", _usedBy) : "нигде в AudioConfig");

                using (new EditorGUI.DisabledScope(!definition.HasClips))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("▶ Случайный"))
                            Play(definition, definition.HasRecordedClips ? PickIndex(definition) : -1);

                        if (GUILayout.Button("■ Стоп", GUILayout.Width(70)) && _previewSource != null)
                            _previewSource.Stop();
                    }

                    if (definition.Clips != null && definition.Clips.Length > 1)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            for (int i = 0; i < definition.Clips.Length; i++)
                            {
                                using (new EditorGUI.DisabledScope(definition.Clips[i] == null))
                                {
                                    if (GUILayout.Button((i + 1).ToString(), EditorStyles.miniButton))
                                        Play(definition, i);
                                }
                            }
                        }
                    }
                }

                if (!definition.HasClips)
                    EditorGUILayout.LabelField("Клипов нет и заглушки нет — в игре этот звук молчит.", EditorStyles.miniLabel);
                else if (_previewSource != null && _previewSource.isPlaying && _previewSource.clip != null)
                {
                    EditorGUILayout.LabelField("Играет",
                        $"{_previewSource.clip.name}  v{_previewSource.volume:0.00} p{_previewSource.pitch:0.00}");
                    Repaint();
                }

                if (definition.Loop)
                    EditorGUILayout.LabelField("Loop: предпрослушка тоже зациклена, останови вручную.", EditorStyles.miniLabel);
            }
        }

        private int PickIndex(SfxDefinition definition)
        {
            int count = definition.Clips.Length;
            int index = Random.Range(0, count);

            if (definition.AvoidRepeat && count > 1 && index == _lastClipIndex)
                index = (index + 1 + Random.Range(0, count - 1)) % count;

            for (int i = 0; i < count && definition.Clips[index] == null; i++)
                index = (index + 1) % count;

            return index;
        }

        private void Play(SfxDefinition definition, int index)
        {
            // -1 — записанных клипов нет: играет заглушка из кода.
            AudioClip clip = index < 0 ? ProceduralSfx.Get(definition.Procedural) : definition.Clips[index];
            if (clip == null)
                return;

            if (index >= 0)
                _lastClipIndex = index;
            AudioSource source = GetPreviewSource();

            source.Stop();
            source.clip = clip;
            source.outputAudioMixerGroup = FindGroup(definition.Channel);
            source.volume = Random.Range(definition.VolumeRange.x, definition.VolumeRange.y);
            source.pitch = Mathf.Max(0.01f, Random.Range(definition.PitchRange.x, definition.PitchRange.y));
            source.loop = definition.Loop;
            source.spatialBlend = 0f;
            source.Play();
        }

        private void RefreshUsage()
        {
            _usedBy.Clear();
            AudioConfig config = AudioDebuggerWindow.LoadConfig();

            if (config == null || config.Sfx == null)
                return;

            foreach (KeyValuePair<SfxId, SfxDefinition> pair in config.Sfx)
            {
                if (pair.Value == target)
                    _usedBy.Add(pair.Key);
            }
        }

        private static AudioMixerGroup FindGroup(SfxChannel channel)
        {
            AudioConfig config = AudioDebuggerWindow.LoadConfig();
            if (config == null || config.AudioMixer == null)
                return null;

            string name = AudioMixerNames.GroupFor(channel);

            AudioMixerGroup fallback = null;
            foreach (AudioMixerGroup group in config.AudioMixer.FindMatchingGroups(string.Empty))
            {
                if (group.name == name)
                    return group;

                if (group.name == AudioMixerNames.SfxGroup)
                    fallback = group;
            }

            return fallback;
        }

        private static AudioSource GetPreviewSource()
        {
            if (_previewSource != null)
                return _previewSource;

            var go = EditorUtility.CreateGameObjectWithHideFlags("SfxPreview", HideFlags.HideAndDontSave, typeof(AudioSource));
            _previewSource = go.GetComponent<AudioSource>();
            _previewSource.playOnAwake = false;
            return _previewSource;
        }
    }
}
