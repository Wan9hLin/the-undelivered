using System;
using System.Collections;
using UnityEngine;

namespace ImPossible.Shared.Interaction
{
    public readonly struct ObjectPose
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public ObjectPose(Transform target)
        {
            Position = target.position;
            Rotation = target.rotation;
        }
        public void Restore(Transform target)
        {
            if (target == null) return;
            target.SetPositionAndRotation(Position, Rotation);
            Physics.SyncTransforms();
        }
    }

    /// <summary>Owns one readable inspection at a time. A fixed object uses a separate proxy.</summary>
    public sealed class ObjectInspectionPresenter : MonoBehaviour
    {
        private Transform original;
        private ObjectPose originalPose;
        private GameObject proxy;
        private bool ownsProxy;
        private Coroutine routine;
        private Action stableCallback;
        private Action closeCallback;
        private float stableAt;
        private float minimumHold;
        private bool closingRequested;
        private int generation;
        private int openedFrame;

        public bool IsOpen { get; private set; }
        public bool IsStable { get; private set; }
        public GameObject ActiveProxy => proxy;

        public static IEnumerator MovePose(Transform target, Vector3 from, Vector3 to,
            Quaternion fromRotation, Quaternion toRotation, float duration)
        {
            if (target == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                target.SetPositionAndRotation(Vector3.LerpUnclamped(from, to, t),
                    Quaternion.SlerpUnclamped(fromRotation, toRotation, t));
                yield return null;
            }
            target.SetPositionAndRotation(to, toRotation);
            Physics.SyncTransforms();
        }

        public void OpenMovable(Transform target, Vector3 position, Quaternion rotation,
            float duration, float holdSeconds, Action onStable, Action onClosed)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            Cancel();
            original = target;
            originalPose = new ObjectPose(target);
            Begin(target, position, rotation, duration, holdSeconds, onStable, onClosed);
        }

        public void OpenFixed(GameObject contentProxy, Camera camera, float distance,
            float holdSeconds, Action onStable, Action onClosed)
        {
            if (contentProxy == null || camera == null) throw new ArgumentNullException(
                contentProxy == null ? nameof(contentProxy) : nameof(camera));
            Cancel();
            proxy = Instantiate(contentProxy);
            ownsProxy = true;
            proxy.SetActive(true);
            // Only the proxy moves. The world's collider and camera never move.
            Transform view = camera.transform;
            proxy.transform.SetPositionAndRotation(view.position + view.forward * distance,
                Quaternion.LookRotation(-view.forward, view.up));
            Begin(proxy.transform, proxy.transform.position, proxy.transform.rotation,
                0f, holdSeconds, onStable, onClosed);
        }

        private void Begin(Transform display, Vector3 position, Quaternion rotation,
            float duration, float holdSeconds, Action onStable, Action onClosed)
        {
            IsOpen = true;
            IsStable = false;
            openedFrame = Time.frameCount;
            minimumHold = Mathf.Max(0f, holdSeconds);
            stableCallback = onStable;
            closeCallback = onClosed;
            int operation = ++generation;
            routine = StartCoroutine(Show(display, position, rotation, duration, operation));
        }

        private IEnumerator Show(Transform display, Vector3 position, Quaternion rotation,
            float duration, int operation)
        {
            ObjectPose start = new ObjectPose(display);
            yield return MovePose(display, start.Position, position, start.Rotation, rotation, duration);
            if (operation != generation || !IsOpen) yield break;
            routine = null;
            IsStable = true;
            stableAt = Time.time;
            stableCallback?.Invoke();
            if (closingRequested) RequestClose();
        }

        public void RequestClose()
        {
            if (!IsOpen || Time.frameCount == openedFrame) return;
            if (!IsStable || Time.time - stableAt < minimumHold)
            {
                closingRequested = true;
                if (routine == null) routine = StartCoroutine(WaitToClose(generation));
                return;
            }
            Action completed = closeCallback;
            Cancel();
            completed?.Invoke();
        }

        private IEnumerator WaitToClose(int operation)
        {
            while (operation == generation && IsOpen &&
                   (!IsStable || Time.time - stableAt < minimumHold)) yield return null;
            routine = null;
            if (operation == generation && IsOpen) RequestClose();
        }

        public void Cancel()
        {
            generation++;
            if (routine != null) StopCoroutine(routine);
            routine = null;
            originalPose.Restore(original);
            original = null;
            if (ownsProxy && proxy != null) Destroy(proxy);
            proxy = null;
            ownsProxy = false;
            stableCallback = null;
            closeCallback = null;
            closingRequested = false;
            IsOpen = IsStable = false;
        }

        private void OnDisable() { Cancel(); }
    }
}
