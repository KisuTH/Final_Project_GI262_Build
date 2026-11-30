using ColorShiftKnight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ColorShiftKnight.EditorTools
{
    // Menu command that copies the frames of the idle animation clips into the GameplayBootstrap,
    // so the knight and the king are animated in the game.
    public static class PieceAnimationSetup
    {
        private const string KnightClip = "Assets/animation/knightLdel_Loop.anim";
        private const string KingClip = "Assets/animation/kingIdel_Loop.anim";
        private const string WalkClip = "Assets/animation/knightWalk.anim";

        [MenuItem("Color-Shift Knight/Assign Piece Animation")]
        public static void Assign()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Color-Shift Knight", "Stop Play mode first.", "OK");
                return;
            }

            GameplayBootstrap bootstrap = Object.FindAnyObjectByType<GameplayBootstrap>();
            if (bootstrap == null)
            {
                EditorUtility.DisplayDialog("Color-Shift Knight", "There is no GameplayBootstrap in the open scene.", "OK");
                return;
            }

            SerializedObject so = new SerializedObject(bootstrap);
            bool knightDone = FillFrames(so, "KnightFrames", KnightClip);
            bool kingDone = FillFrames(so, "KingFrames", KingClip);
            bool walkDone = FillFrames(so, "WalkFrames", WalkClip);
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(bootstrap.gameObject.scene);

            Debug.Log("Piece animation assigned. Knight: " + knightDone + ", King: " + kingDone + ", Walk: " + walkDone + ". Save the scene (Ctrl+S).");
        }

        // Reads the sprites used by the clip (in time order) and puts them in the array field.
        private static bool FillFrames(SerializedObject so, string fieldName, string clipPath)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            SerializedProperty property = so.FindProperty(fieldName);
            if (clip == null || property == null)
            {
                return false;
            }

            EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            if (bindings.Length == 0)
            {
                return false;
            }

            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
            property.arraySize = keys.Length;
            for (int i = 0; i < keys.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = keys[i].value;
            }
            return true;
        }
    }
}
