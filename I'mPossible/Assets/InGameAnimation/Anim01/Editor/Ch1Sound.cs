// Chapter 1 cutscene sounds (V01, Anim01, V02): the audio tracks of the three Timelines (user 11-16).
//
// Environment sounds only: no dialogue (Emilia's and Bodhi's lines are recorded separately) and no music.
// The sounds and their times are a list, Assets/InGameAnimation/Anim01/Audio/CH1_SoundCues.json, written by
// ImPossible-Characters/tools/shots/ch1_sound_cues.py from measured picture events (foot contacts, props, the door, the
// carts) and measured sound files (Claude cannot hear: docs/checks/ingame/ch1_sound_final.json, ch1_sound_events.json).
// This tool turns that list into audio tracks:
//   * one group track "Sound (...)" per Timeline, its tracks by kind (room tone, ambience, footsteps, stamp and paper,
//     props and doors); cues that overlap go on a second track of the same kind
//   * two AudioSources under the sequence's root, Audio_Amb and Audio_Sfx, on the team mixer's AMBIENT and SFX groups
//     (Assets/Shared/H1/H1SharedAudio.mixer, read only), so the game's volume settings reach them; the tracks are bound
//     to them
//   * the room tone, the stamp, the letter and the tray sounds are the team's own files, played in place at the team's
//     own levels; ours are in Assets/InGameAnimation/Anim01/Audio/
// In the game flow (PostOffice_animate4) InGameFlowBridge keeps the team's own room tone, footsteps, desk sounds and
// clock-hands sound silent while one of ours plays, so nothing is heard twice.
//
//   Ch1Sound.ApplyAll()     PostOffice_animate3 open: the three Timelines' sound tracks again (nothing else is touched)
//   Ch1Sound.Apply(...)     the same for one Timeline; Anim01GameBuild / V01GameBuild / V02GameBuild.Timeline() call it
//   Ch1Sound.Report()       docs/checks/ingame/ch1_sound_timeline.json: every audio clip as built, and the checks
// After ApplyAll: InGameFlowSetup.FromAnimate3() for the flow scene.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public static class Ch1Sound
{
    public const string DIR = "Assets/InGameAnimation/Anim01/Audio/";
    public const string CUES = DIR + "CH1_SoundCues.json";
    public const string MIXER = "Assets/Shared/H1/H1SharedAudio.mixer";
    public const string GROUP = "Sound (environment sounds only: no dialogue, no music)";
    public const string AMB = "Audio_Amb", SFX = "Audio_Sfx";
    public const double HOLD = 0.5;      // beds run this far past the end: they keep on while the last frame is held
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    [Serializable] class CueFile { public string[] order; public Seq[] sequences; }
    [Serializable] class Seq { public string name; public Cue[] cues; }
    [Serializable] class Cue { public string track, bus, clip, label; public double start, duration, clipIn, easeIn, easeOut; public float volume; public bool loop, hold; }

    static readonly string[][] SEQS =
    {
        new[] { "V01", V01GameBuild.TL, V01GameBuild.DIRECTOR, V01GameBuild.ROOT },
        new[] { "Anim01", Anim01GameBuild.TL, Anim01GameBuild.DIRECTOR, Anim01GameBuild.ROOT },
        new[] { "V02", V02GameBuild.TL, V02GameBuild.DIRECTOR, V02GameBuild.ROOT },
    };

    static GameObject InScene(string name)
    {
        var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        foreach (var go in roots) if (go.name == name) return go;
        foreach (var go in roots) foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t.gameObject;
        return null;
    }

    static AudioMixerGroup MixerGroup(string name)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(MIXER)) { var g = o as AudioMixerGroup; if (g != null && g.name == name) return g; }
        return null;
    }

    static AudioSource Source(GameObject root, string name, string groupName, StringBuilder sb)
    {
        var t = root.transform.Find(name);
        if (t == null) { var go = new GameObject(name); go.transform.SetParent(root.transform, false); t = go.transform; }
        var src = t.GetComponent<AudioSource>();
        if (src == null) src = t.gameObject.AddComponent<AudioSource>();
        src.clip = null; src.playOnAwake = false; src.loop = false; src.mute = false; src.volume = 1f; src.spatialBlend = 0f;
        src.outputAudioMixerGroup = MixerGroup(groupName);
        if (src.outputAudioMixerGroup == null) sb.AppendLine("sound: mixer group " + groupName + " not found in " + MIXER + " (the source plays on the master)");
        EditorUtility.SetDirty(src);
        return src;
    }

    /// <summary>The sound tracks of one Timeline again, from the cue list (the old "Sound (...)" group is deleted first).</summary>
    public static string Apply(string seq, TimelineAsset tl, PlayableDirector pd, GameObject root)
    {
        var sb = new StringBuilder();
        if (tl == null || pd == null || root == null) return "sound " + seq + ": no timeline, director or root";
        if (!File.Exists(CUES)) return "sound " + seq + ": no " + CUES + " (run ImPossible-Characters/tools/shots/ch1_sound_cues.py)";
        var file = JsonUtility.FromJson<CueFile>(File.ReadAllText(CUES));
        Seq s = null;
        foreach (var q in file.sequences) if (q.name == seq) s = q;
        if (s == null) return "sound " + seq + ": no cues in " + CUES;
        foreach (var t in new List<TrackAsset>(tl.GetRootTracks())) if (t is GroupTrack && t.name.StartsWith("Sound (")) tl.DeleteTrack(t);
        var amb = Source(root, AMB, "AMBIENT", sb); var sfx = Source(root, SFX, "SFX", sb);
        var group = tl.CreateTrack<GroupTrack>(null, GROUP);
        double end = tl.durationMode == TimelineAsset.DurationMode.FixedLength ? tl.fixedDuration : tl.duration;
        int made = 0, missing = 0, tracks = 0;
        foreach (string kind in file.order)
        {
            var mine = new List<Cue>();
            foreach (var c in s.cues) if (c.track == kind) mine.Add(c);
            mine.Sort((x, y) => x.start.CompareTo(y.start));
            var lanes = new List<AudioTrack>(); var free = new List<double>();
            foreach (var c in mine)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(c.clip);
                if (clip == null) { missing++; sb.AppendLine("sound " + seq + ": MISSING " + c.clip); continue; }
                double a = c.start, d = c.duration;
                if (a >= end) continue;
                if (d < 0) d = end - a + (c.hold ? HOLD : 0.0);
                else if (a + d > end) d = end - a;                       // nothing of ours makes the Timeline longer
                if (d < 0.02) continue;
                int lane = -1;
                for (int i = 0; i < free.Count; i++) if (a >= free[i] - 1e-6) { lane = i; break; }
                if (lane < 0)
                {
                    lane = lanes.Count;
                    var tr = tl.CreateTrack<AudioTrack>(group, kind + (lane > 0 ? " " + (lane + 1) : ""));
                    pd.SetGenericBinding(tr, c.bus == "amb" ? amb : sfx);
                    lanes.Add(tr); free.Add(0.0); tracks++;
                }
                var tc = lanes[lane].CreateClip(clip);
                var so = new SerializedObject(tc.asset);
                so.FindProperty("m_Loop").boolValue = c.loop;
                so.FindProperty("m_ClipProperties.volume").floatValue = Mathf.Clamp01(c.volume);
                so.ApplyModifiedPropertiesWithoutUndo();
                tc.start = a; tc.clipIn = c.clipIn; tc.duration = d;
                tc.easeInDuration = Math.Min(c.easeIn, d * 0.5); tc.easeOutDuration = Math.Min(c.easeOut, d * 0.5);
                tc.displayName = c.label;
                EditorUtility.SetDirty(tc.asset);
                free[lane] = a + d; made++;
            }
        }
        EditorUtility.SetDirty(tl); EditorUtility.SetDirty(pd);
        sb.Append("sound " + seq + ": " + made + " clips on " + tracks + " tracks, missing " + missing + " (" + CUES + ")");
        return sb.ToString();
    }

    /// <summary>PostOffice_animate3 open: the three Timelines' sound tracks again, the scene saved.</summary>
    public static string ApplyAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return "busy: playing or compiling";
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != Anim01GameBuild.SCENE) return "open " + Anim01GameBuild.SCENE + " first";
        var sb = new StringBuilder();
        foreach (var q in SEQS)
        {
            var tl = AssetDatabase.LoadAssetAtPath<TimelineAsset>(q[1]);
            var dir = InScene(q[2]); var root = InScene(q[3]);
            sb.AppendLine(Apply(q[0], tl, dir != null ? dir.GetComponent<PlayableDirector>() : null, root));
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        sb.AppendLine("scene " + scene.path + " saved " + saved + ", dirty " + scene.isDirty);
        return sb.ToString();
    }

    static string J(string s) { return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }
    static string F(double v, string f = "0.###") { return v.ToString(f, Inv); }

    /// <summary>Every audio clip of the three Timelines as built, the sources they play through (in the open scene) and
    /// the checks, to docs/checks/ingame/ch1_sound_timeline.json.</summary>
    public static string Report()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine(" \"what\": \"Chapter 1 cutscene sounds as built on the Timelines (Ch1Sound.Report, Edit mode). Environment sounds only: no dialogue, no music. Nobody has listened to them: Claude cannot hear, the levels and cuts are by measurement.\",");
        sb.AppendLine(" \"scene\": " + J(scene.path) + ",");
        sb.AppendLine(" \"cue_list\": " + J(CUES) + ",");
        int total = 0, unbound = 0, noClip = 0, overlap = 0, pastEnd = 0, noGroup = 0, teamClips = 0, ourClips = 0;
        var seqJson = new List<string>();
        foreach (var q in SEQS)
        {
            var tl = AssetDatabase.LoadAssetAtPath<TimelineAsset>(q[1]);
            var dir = InScene(q[2]); var pd = dir != null ? dir.GetComponent<PlayableDirector>() : null;
            var one = new StringBuilder();
            double end = tl != null ? tl.fixedDuration : 0;
            one.AppendLine("  {\"name\": " + J(q[0]) + ", \"timeline\": " + J(q[1]) + ", \"length_s\": " + F(end, "0.####") + ",");
            var tr = new List<string>();
            if (tl != null)
                foreach (var t in tl.GetOutputTracks())
                {
                    var at = t as AudioTrack; if (at == null) continue;
                    var src = pd != null ? pd.GetGenericBinding(at) as AudioSource : null;
                    if (src == null) unbound++;
                    else if (src.outputAudioMixerGroup == null) noGroup++;
                    var cl = new List<string>(); double last = -1;
                    var clips = new List<TimelineClip>(at.GetClips()); clips.Sort((x, y) => x.start.CompareTo(y.start));
                    foreach (var c in clips)
                    {
                        var a = c.asset as AudioPlayableAsset; total++;
                        var so = new SerializedObject(a);
                        float vol = so.FindProperty("m_ClipProperties.volume").floatValue; bool loop = so.FindProperty("m_Loop").boolValue;
                        string path = a != null && a.clip != null ? AssetDatabase.GetAssetPath(a.clip) : "";
                        if (path == "") noClip++; else if (path.StartsWith(DIR)) ourClips++; else teamClips++;
                        if (c.start < last - 1e-6) overlap++;
                        last = c.end;
                        if (c.end > end + HOLD + 1e-6) pastEnd++;
                        cl.Add("     {\"start\": " + F(c.start, "0.####") + ", \"end\": " + F(c.end, "0.####") + ", \"clip_in\": " + F(c.clipIn) + ", \"volume\": " + F(vol) + ", \"loop\": " + (loop ? "true" : "false")
                            + ", \"ease_in\": " + F(c.easeInDuration) + ", \"ease_out\": " + F(c.easeOutDuration) + ", \"clip\": " + J(Path.GetFileName(path)) + ", \"team_file\": " + (path.StartsWith(DIR) ? "false" : "true") + ", \"label\": " + J(c.displayName) + "}");
                    }
                    tr.Add("   {\"track\": " + J(at.name) + ", \"source\": " + J(src != null ? src.name : "") + ", \"mixer_group\": " + J(src != null && src.outputAudioMixerGroup != null ? src.outputAudioMixerGroup.name : "") + ", \"clips\": [\n" + string.Join(",\n", cl.ToArray()) + "\n   ]}");
                }
            one.AppendLine("   \"tracks\": [");
            one.AppendLine(string.Join(",\n", tr.ToArray()));
            one.Append("   ]}");
            seqJson.Add(one.ToString());
        }
        sb.AppendLine(" \"checks\": {\"audio_clips\": " + total + ", \"team_files_played_in_place\": " + teamClips + ", \"our_files\": " + ourClips + ", \"tracks_without_a_source\": " + unbound
            + ", \"sources_without_a_mixer_group\": " + noGroup + ", \"clips_without_a_file\": " + noClip + ", \"clips_overlapping_on_a_track\": " + overlap + ", \"clips_over_" + F(HOLD) + "_s_past_the_end\": " + pastEnd + "},");
        sb.AppendLine(" \"sequences\": [");
        sb.AppendLine(string.Join(",\n", seqJson.ToArray()));
        sb.AppendLine(" ]");
        sb.AppendLine("}");
        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../ImPossible-Characters/docs/checks/ingame/ch1_sound_timeline.json"));
        File.WriteAllText(outPath, sb.ToString().Replace("\r\n", "\n"));
        return "wrote docs/checks/ingame/ch1_sound_timeline.json: clips " + total + " (team " + teamClips + ", ours " + ourClips + "), unbound " + unbound + ", no group " + noGroup + ", no file " + noClip + ", overlaps " + overlap + ", past the end " + pastEnd;
    }
}
