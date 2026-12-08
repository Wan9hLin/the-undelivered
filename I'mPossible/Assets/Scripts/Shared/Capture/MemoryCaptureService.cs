using System;
using System.Collections.Generic;
using ImPossible.Shared.Session;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ImPossible.Shared.Capture
{
    public enum CaptureResult { Success, Failure, OldSession }

    /// <summary>Owns borrowed in-memory world-view stills; callers never destroy returned textures.</summary>
    public static class MemoryCaptureService
    {
        public const string Q1Mailbox = "CAP_Q1_MAILBOX";
        public const string Q1Door = "CAP_Q1_DOOR";
        public const string Q2Leave = "CAP_Q2_LEAVE";
        public const string Q2Stay = "CAP_Q2_STAY";
        public const string Q3 = "CAP_Q3";

        private static readonly Dictionary<string, Texture2D> images = new Dictionary<string, Texture2D>();
        private static readonly HashSet<string> knownIds = new HashSet<string> { Q1Mailbox, Q1Door, Q2Leave, Q2Stay, Q3 };
        public static event Action<string> ImageChanged;

        public static bool TryGet(string id, out Texture2D image)
        {
            image = null;
            return knownIds.Contains(id) && images.TryGetValue(id, out image) && image != null;
        }

        public static CaptureResult Capture(string id, Camera worldCamera,
            IReadOnlyList<GameObject> hiddenOverlayRoots = null, int expectedGeneration = -1)
        {
            int generation = expectedGeneration < 0 ? GameSessionState.Generation : expectedGeneration;
            if (generation != GameSessionState.Generation) return CaptureResult.OldSession;
            if (!knownIds.Contains(id) || worldCamera == null || !worldCamera.isActiveAndEnabled)
            {
                Debug.LogWarning("MemoryCaptureService: invalid ID or unavailable world camera: " + id);
                return CaptureResult.Failure;
            }
            int width = worldCamera.pixelWidth;
            int height = worldCamera.pixelHeight;
            if (width < 2 || height < 2) return CaptureResult.Failure;
            RenderTexture render = null;
            Texture2D captured = null;
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousCameraTarget = worldCamera.targetTexture;
            var previousVisibility = new List<bool>();
            try
            {
                if (hiddenOverlayRoots != null)
                {
                    foreach (GameObject root in hiddenOverlayRoots)
                    {
                        bool visible = root != null && root.activeSelf;
                        previousVisibility.Add(visible);
                        if (visible) root.SetActive(false);
                    }
                }
                render = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = render };
                if (!RenderPipeline.SupportsRenderRequest(worldCamera, request))
                    return CaptureResult.Failure;
                // URP re-renders this camera synchronously into a separate target; screen-space
                // overlay canvases are not part of the world-camera render.
                RenderPipeline.SubmitRenderRequest(worldCamera, request);
                RenderTexture.active = render;
                captured = new Texture2D(width, height, TextureFormat.RGB24, false);
                captured.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                captured.Apply(false, true);
                if (generation != GameSessionState.Generation) return CaptureResult.OldSession;
                if (images.TryGetValue(id, out Texture2D old) && old != null) ReleaseImage(old);
                images[id] = captured;
                captured = null;
                NotifyImageChanged(id);
                return CaptureResult.Success;
            }
            catch (Exception ex)
            {
                Debug.LogError("MemoryCaptureService: capture failed: " + ex);
                return CaptureResult.Failure;
            }
            finally
            {
                RenderTexture.active = previousActive;
                worldCamera.targetTexture = previousCameraTarget;
                if (render != null) RenderTexture.ReleaseTemporary(render);
                if (captured != null) ReleaseImage(captured);
                if (hiddenOverlayRoots != null)
                {
                    for (int i = 0; i < previousVisibility.Count; i++)
                        if (hiddenOverlayRoots[i] != null) hiddenOverlayRoots[i].SetActive(previousVisibility[i]);
                }
            }
        }

        public static void Remove(string id)
        {
            if (!images.TryGetValue(id, out Texture2D image)) return;
            images.Remove(id);
            if (image != null) ReleaseImage(image);
            NotifyImageChanged(id);
        }

        private static void ReleaseImage(Texture2D image)
        {
            if (image == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(image);
            else UnityEngine.Object.DestroyImmediate(image);
        }

        public static void Clear()
        {
            foreach (string id in new List<string>(images.Keys)) Remove(id);
        }

        public static void ClearForPlaySession()
        {
            ImageChanged = null;
            Clear();
        }

        private static void NotifyImageChanged(string id)
        {
            try { ImageChanged?.Invoke(id); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession()
        {
            ClearForPlaySession();
        }
    }
}
