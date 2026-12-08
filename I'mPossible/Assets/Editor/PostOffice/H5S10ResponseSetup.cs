using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H5;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class H5S10ResponseSetup
    {
        private const string BasketDialogueAnchor = "Camera Looking to Fifth Basket";

        [MenuItem("ImPossible/PostOffice/H5/Configure S10 Later Cinematic")]
        public static void Configure()
        {
            var current = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || current.path != PostOfficeS10Entry.ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(current.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var all = current.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
            var owner = all.OfType<PostOfficeS10Controller>().Single();
            var scene = owner.scenePresentation;
            var coworker = owner.coworkerPresentation;
            var bridge = all.OfType<InGameFlowBridge>().Single();
            var subtitle = bridge.v01.text?.transform.Find("Line")?.GetComponent<TMP_Text>();
            var firstVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PostOffice/Sound/Coworker_1.wav");
            var secondVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PostOffice/Sound/Coworker_2.mp3");
            if (subtitle == null || firstVoice == null || secondVoice == null || coworker == null ||
                scene == null || scene.anchorsRoot == null || scene.coworkerLookTarget == null ||
                scene.coworkerApproach == null || scene.alignedCamera == null || owner.opening.deskCamera == null ||
                scene.approachRoute == null || scene.approachRoute.Length != 4 || scene.approachRoute.Any(point => point == null) ||
                scene.approachRoute[3] != scene.coworkerApproach || scene.pullbackRoute == null ||
                scene.pullbackRoute.Length != 3 || scene.pullbackRoute.Any(point => point == null) ||
                scene.pullbackRoute[0] != scene.alignedCamera)
                throw new InvalidOperationException("Keep the formal V01 subtitle, S10 route/camera references and both imported recordings.");
            var response = owner.GetComponent<PostOfficeS10Response>();
            if (response == null) response = Undo.AddComponent<PostOfficeS10Response>(owner.gameObject);
            Undo.RecordObjects(new UnityEngine.Object[] { owner, response, coworker }, "Bind S10 Later cinematic");
            if (response.basketDialogueCamera == null)
                response.basketDialogueCamera = ConfigureBlocking(scene, owner.opening.deskCamera.transform);
            response.owner = owner;
            response.subtitleTemplate = subtitle;
            owner.responsePresentation = response;
            coworker.firstVoice = firstVoice;
            coworker.secondVoice = secondVoice;
            EditorUtility.SetDirty(owner); EditorUtility.SetDirty(response); EditorUtility.SetDirty(coworker);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(current);
            if (!EditorSceneManager.SaveScene(current)) throw new IOException("Could not save PostOffice.");
            Debug.Log("Configured S10 Later route, V01-style subtitle and both voices. Existing cinematic poses are preserved on rerun.", owner);
        }

        private static Transform ConfigureBlocking(PostOfficeS10Scene scene, Transform deskCamera)
        {
            float floor = scene.coworkerApproach.position.y;
            var points = new[] { new Vector3(-5.65f, floor, 2.25f), new Vector3(-4.44f, floor, 1.77f),
                new Vector3(-3.59f, floor, 1.64f), new Vector3(-2.60f, floor, 1.60f) };
            var towardPlayer = Vector3.ProjectOnPlane(deskCamera.position - points[3], Vector3.up);
            for (int i = 0; i < points.Length; i++)
            {
                var facing = i < points.Length - 1 ? points[i + 1] - points[i] : towardPlayer;
                SetPose(scene.approachRoute[i], points[i], Quaternion.LookRotation(facing, Vector3.up));
            }
            var face = points[3] + Vector3.up * 1.57f;
            SetPose(scene.coworkerLookTarget, face, scene.coworkerApproach.rotation);
            var view = deskCamera.position + new Vector3(.06f, 0f, -.02f);
            SetPose(scene.alignedCamera, view, Quaternion.LookRotation(face - view, Vector3.up));
            SetPose(scene.pullbackRoute[1], new Vector3(-1.25f, 2.85f, 3.93f), Quaternion.Euler(36f, 191f, 0f));
            SetPose(scene.pullbackRoute[2], new Vector3(-1.08f, 4.12f, 4.22f), Quaternion.Euler(45f, 182f, 0f));

            var basketView = scene.anchorsRoot.transform.Find(BasketDialogueAnchor);
            if (basketView == null)
            {
                var anchor = new GameObject(BasketDialogueAnchor);
                Undo.RegisterCreatedObjectUndo(anchor, "Add S10 basket dialogue view");
                basketView = anchor.transform;
                Undo.SetTransformParent(basketView, scene.anchorsRoot.transform, "Parent S10 basket dialogue view");
            }
            // Frame the two letters while keeping the coworker's head and upper body in the same view.
            var basketAim = new Vector3(-2.43f, 1.02f, 2.73f);
            SetPose(basketView, view, Quaternion.LookRotation(basketAim - view, Vector3.up));
            return basketView;
        }

        private static void SetPose(Transform target, Vector3 position, Quaternion rotation)
        {
            Undo.RecordObject(target, "Frame S10 Later cinematic");
            target.SetPositionAndRotation(position, rotation);
            EditorUtility.SetDirty(target);
        }
    }
}
