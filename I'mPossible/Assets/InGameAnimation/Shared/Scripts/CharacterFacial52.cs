// The new characters' ARKit 52 face driver (docs/18 decisions 4-5, 2026-11-06): the user's previous FelixOldFacial52
// (Unity_PREVIOUS_REFERENCE/Old_v060_PREVIOUS.unitypackage) with only its class name changed. Old is the superset of the
// two previous copies: it also drives the correctives the Blender file has as drivers (BlinkArc, the Tongue* fits,
// SmileJawFit, TongueClearance) and Face Off (blend shape on every renderer plus the shader's _FaceOff).
// Add once to the character root. Animation clips can key the blend shapes directly; previewSliders drives them from
// the channel sliders instead.
// Eye fit (added 2026-11-06, docs/21 §2, measured in docs/checks/emilia_face_test.json eye_gap): in Emilia's keys the
// upper lid drops further than the lash on eyeSquint, and the lash lifts off the top of the eyeball on eyeWide, so a
// skin band shows between the lash and the eyeball. Apply() therefore also closes the lash meshes a little with eyeSquint
// (squintLashFollow) and stops eyeWide at eyeWideMax. The shape keys themselves are untouched.
// Smile eyes (added 2026-11-07, docs/21 §3): the keys close the eye into a downward curve, so the anime closed smile
// (^ ^) uses extra arc meshes on the head bone (smileEyeArcs). At smileEyes 1 Apply() shows them, stops drawing the
// lash meshes (forceRenderingOff, not saved; the closed lids meet, nothing shows through where the lash was) and paints
// the upper lid and the eyeball meshes in flat skin colour (a property block, no material change): the upper lid's
// crease line goes away, and from 3/4 the sclera pokes through the closed upper lid at the outer corner, where hiding it
// would show a hole. The expression closes the lids itself (eyeBlink 1). CharacterFaceDriver sets smileEyes from it.
using System;
using System.Collections.Generic;
using UnityEngine;
[DisallowMultipleComponent]
public sealed class CharacterFacial52 : MonoBehaviour
{
    public static readonly string[] Names = { "eyeBlinkLeft","eyeLookDownLeft","eyeLookInLeft","eyeLookOutLeft","eyeLookUpLeft","eyeSquintLeft","eyeWideLeft","eyeBlinkRight","eyeLookDownRight","eyeLookInRight","eyeLookOutRight","eyeLookUpRight","eyeSquintRight","eyeWideRight","jawForward","jawLeft","jawRight","jawOpen","mouthClose","mouthFunnel","mouthPucker","mouthLeft","mouthRight","mouthSmileLeft","mouthSmileRight","mouthFrownLeft","mouthFrownRight","mouthDimpleLeft","mouthDimpleRight","mouthStretchLeft","mouthStretchRight","mouthRollLower","mouthRollUpper","mouthShrugLower","mouthShrugUpper","mouthPressLeft","mouthPressRight","mouthLowerDownLeft","mouthLowerDownRight","mouthUpperUpLeft","mouthUpperUpRight","browDownLeft","browDownRight","browInnerUp","browOuterUpLeft","browOuterUpRight","cheekPuff","cheekSquintLeft","cheekSquintRight","noseSneerLeft","noseSneerRight","tongueOut" };
    [Serializable] public sealed class Channel { public string name; [Range(0,1)] public float value; }
    public Channel[] channels = CreateChannels();
    [Tooltip("Enable only when these sliders should drive the face; disable for animation clips.")] public bool previewSliders;
    [Range(0,1)] public float faceOff;
    [Header("Eye fit (docs/21)")]
    [Tooltip("Each unit of eyeSquint adds this much eyeBlink on the lash meshes (on top of the blink, scaled by what is still open), so the lash keeps covering the upper lid's edge. 0 = off.")]
    [Range(0,1)] public float squintLashFollow = 0.3f;
    [Tooltip("eyeWide stops here: above it the lash lifts off the top of the eyeball and the skin behind shows. 1 = off.")]
    [Range(0,1)] public float eyeWideMax = 0.15f;
    [Tooltip("Renderers whose name contains this are the lash meshes.")] public string lashMeshName = "Lash";
    [Header("Smile eyes (docs/21)")]
    [Tooltip("Closed smile eyes (^ ^). At 1 the arc renderers show, the hidden meshes stop drawing and the skin meshes turn flat skin colour; below 1 nothing changes. Set by CharacterFaceDriver from the expression.")]
    [Range(0,1)] public float smileEyes;
    [Tooltip("The ^ ^ arc renderers (children of the head bone, off in the prefab). Empty: smileEyes does nothing.")]
    public Renderer[] smileEyeArcs = new Renderer[0];
    [Tooltip("Renderers whose name contains one of these (comma separated) are not drawn while the arcs show (forceRenderingOff, not saved): the closed lash line.")]
    public string smileHideMeshNames = "Lash";
    [Tooltip("Renderers whose name contains one of these (comma separated) are drawn in smileSkinColor while the arcs show: the upper lid loses its crease line, and the eyeball where it pokes through the closed lid (3/4 view) turns skin.")]
    public string smileSkinMeshNames = "UpperLid, Sclera, Iris, Highlight";
    [Tooltip("Flat colour for those meshes (sRGB). Emilia: the T_Emilia_Skin upper-lid island mean, rendered within 3 of 255 of both lids.")]
    public Color smileSkinColor = new Color(0.9918f, 0.7355f, 0.5619f, 1f);
    [Tooltip("_ShadeStrength for those meshes while painted (the skin material's value).")]
    [Range(0,1)] public float smileSkinShade = 0.06f;
    readonly List<Renderer> smileSkinRenderers = new List<Renderer>();
    readonly List<Renderer> smileHideRenderers = new List<Renderer>();
    MaterialPropertyBlock smileBlock;
    readonly List<Binding> offBindings = new List<Binding>();
    struct Binding { public SkinnedMeshRenderer renderer; public int shape; public int channel; public bool lash; }
    readonly List<Binding> bindings = new List<Binding>();
    bool initialized;
    static Channel[] CreateChannels() { var c=new Channel[Names.Length]; for(int i=0;i<c.Length;i++) c[i]=new Channel{name=Names[i]}; return c; }
    public void Initialize()
    {
        bindings.Clear(); offBindings.Clear(); smileSkinRenderers.Clear(); smileHideRenderers.Clear();
        foreach(var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if(r.sharedMesh) {int index=r.sharedMesh.GetBlendShapeIndex("Face Off");if(index>=0)offBindings.Add(new Binding{renderer=r,shape=index});}
        foreach(var r in GetComponentsInChildren<Renderer>(true))
            foreach(var part in (smileSkinMeshNames??"").Split(',')) if(part.Trim().Length>0&&r.name.Contains(part.Trim())){smileSkinRenderers.Add(r);break;}
        foreach(var r in GetComponentsInChildren<Renderer>(true))
            foreach(var part in (smileHideMeshNames??"").Split(',')) if(part.Trim().Length>0&&r.name.Contains(part.Trim())){smileHideRenderers.Add(r);break;}
        foreach(var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if(r.sharedMesh) for(int i=0;i<Names.Length;i++)
            { int index=r.sharedMesh.GetBlendShapeIndex(Names[i]); if(index>=0) bindings.Add(new Binding{renderer=r,shape=index,channel=i,lash=!string.IsNullOrEmpty(lashMeshName)&&r.name.Contains(lashMeshName)}); }
        initialized=true;
    }
    public bool SetCoefficient(string name, float value)
    {
        if(name=="Face Off"){faceOff=float.IsNaN(value)||float.IsInfinity(value)?0:Mathf.Clamp01(value);return true;}
        int i=Array.IndexOf(Names,name); if(i<0) return false;
        channels[i].value=float.IsNaN(value)||float.IsInfinity(value)?0:Mathf.Clamp01(value);return true;
    }
    public void Clear() { faceOff=0; foreach(var c in channels)c.value=0; Apply(); }
    public void Apply()
    {
        if(!initialized) Initialize();
        float jaw=Mathf.Clamp01(channels[Array.IndexOf(Names,"jawOpen")].value);
        foreach(var b in bindings)
        {
            float value=Mathf.Clamp01(channels[b.channel].value);
            if(Names[b.channel]=="eyeSquintLeft"||Names[b.channel]=="eyeWideLeft") value*=1-Mathf.Clamp01(channels[0].value);
            if(Names[b.channel]=="eyeSquintRight"||Names[b.channel]=="eyeWideRight") value*=1-Mathf.Clamp01(channels[7].value);
            if(Names[b.channel]=="mouthClose") value=Mathf.Min(value,jaw);
            // Eye fit (see the header): eyeWide stops at eyeWideMax; the lash's eyeBlink follows eyeSquint (index blink + 5).
            if(Names[b.channel]=="eyeWideLeft"||Names[b.channel]=="eyeWideRight") value=Mathf.Min(value,eyeWideMax);
            if(b.lash&&(b.channel==0||b.channel==7)) value+=squintLashFollow*Mathf.Clamp01(channels[b.channel+5].value)*(1-value);
            b.renderer.SetBlendShapeWeight(b.shape,value*(1-Mathf.Clamp01(faceOff))*100f);
        }
        ApplyBlinkArcs();
        foreach(var b in offBindings){b.renderer.SetBlendShapeWeight(b.shape,Mathf.Clamp01(faceOff)*100f);{var properties=new MaterialPropertyBlock();b.renderer.GetPropertyBlock(properties);properties.SetFloat("_FaceOff",Mathf.Clamp01(faceOff));b.renderer.SetPropertyBlock(properties);}}
        ApplySmileEyes();
    }
    // Smile eyes (see the header): only at smileEyes 1 (the last held step of a switch), without Face Off, and only when
    // arcs are assigned. The skin meshes' property blocks are rebuilt every Apply (keeping _FaceOff), so leaving the
    // state always removes the paint (the highlight's emission is turned off while painted). Renderer.enabled of the arcs
    // and forceRenderingOff of the hidden meshes change only when the state changes.
    void ApplySmileEyes()
    {
        bool arcs=smileEyes>=0.999f&&faceOff<0.001f&&smileEyeArcs!=null&&smileEyeArcs.Length>0;
        if(smileEyeArcs!=null) foreach(var a in smileEyeArcs) if(a&&a.enabled!=arcs) a.enabled=arcs;
        foreach(var r in smileHideRenderers) if(r&&r.forceRenderingOff!=arcs) r.forceRenderingOff=arcs;
        if(smileBlock==null) smileBlock=new MaterialPropertyBlock();
        foreach(var r in smileSkinRenderers)
        {
            if(!r) continue;
            r.GetPropertyBlock(smileBlock);
            float off=smileBlock.GetFloat("_FaceOff");
            smileBlock.Clear();
            smileBlock.SetFloat("_FaceOff",off);
            if(arcs){smileBlock.SetTexture("_MainTex",Texture2D.whiteTexture);smileBlock.SetColor("_Color",smileSkinColor);smileBlock.SetFloat("_ShadeStrength",smileSkinShade);smileBlock.SetColor("_EmissionColor",Color.black);}
            r.SetPropertyBlock(smileBlock);
        }
    }
    void ApplyBlinkArcs()
    {
        foreach(var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!r.sharedMesh) continue;
            int tongue = r.sharedMesh.GetBlendShapeIndex("tongueOut");
            if (tongue >= 0) {
                float t = Mathf.Clamp01(r.GetBlendShapeWeight(tongue) / 100f);
                int jawIndex = r.sharedMesh.GetBlendShapeIndex("jawOpen");
                float jaw = jawIndex >= 0 ? Mathf.Clamp01(r.GetBlendShapeWeight(jawIndex)/100f) : 0f;
                float clearance = Mathf.Min(1f,8f*t)*Mathf.Max(0f,0.6f-jaw);
                SetCorrection(r, "TongueClearance", clearance);
                SetCorrection(r, "TongueJawFollow", (jaw+clearance)*t);
                SetCorrection(r, "TongueOutArc", 4f*t*(1f-t));
                SetCorrection(r, "TongueEntryFit", Mathf.Max(0f, Mathf.Min(12f*t, 2f-4f*t)));
                SetCorrection(r, "TongueExitFit", Mathf.Max(0f, Mathf.Min(1f, Mathf.Min(4f*t-2f, 12f*(1f-t)))));
                SetCorrection(r, "TongueStartFit", Mathf.Max(0f, 1f-Mathf.Abs(8f*t-1f)));
            }
            int tooth=r.sharedMesh.GetBlendShapeIndex("SmileJawFit");
            if(tooth>=0) {
                int j=r.sharedMesh.GetBlendShapeIndex("jawOpen"), l=r.sharedMesh.GetBlendShapeIndex("mouthSmileLeft"), rr=r.sharedMesh.GetBlendShapeIndex("mouthSmileRight");
                if(j>=0&&l>=0&&rr>=0) r.SetBlendShapeWeight(tooth,Mathf.Clamp01(r.GetBlendShapeWeight(j)/50f)*Mathf.Min(r.GetBlendShapeWeight(l),r.GetBlendShapeWeight(rr)));
            }
            foreach(string side in new[]{"Left","Right"})
            {
                int blink=r.sharedMesh.GetBlendShapeIndex("eyeBlink"+side);
                int arc=r.sharedMesh.GetBlendShapeIndex("BlinkArc"+side);
                if(blink<0||arc<0) continue;
                float b=Mathf.Clamp01(r.GetBlendShapeWeight(blink)/100f);
                r.SetBlendShapeWeight(arc,400f*b*(1-b));
            }
        }
    }
    static void SetCorrection(SkinnedMeshRenderer r, string name, float coefficient)
    {
        int index = r.sharedMesh.GetBlendShapeIndex(name);
        if (index >= 0) r.SetBlendShapeWeight(index, coefficient * 100f);
    }
    void Awake() { Initialize(); }
    void LateUpdate() { if(previewSliders)Apply(); else ApplyBlinkArcs(); }
}
