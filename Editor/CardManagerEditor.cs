using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CardManager))]
[CanEditMultipleObjects]
public class CardManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Add All Resource Cards"))
            {
                Card[] cards = Resources.LoadAll<Card>("Cards");
                Array.Sort(cards, (left, right) => StringComparer.OrdinalIgnoreCase.Compare(
                    AssetDatabase.GetAssetPath(left), AssetDatabase.GetAssetPath(right)));

                foreach (UnityEngine.Object manager in targets)
                {
                    var serializedManager = new SerializedObject(manager);
                    serializedManager.Update();
                    AddMissingCards(serializedManager.FindProperty("unlockedCards"), cards);
                    AddMissingCards(serializedManager.FindProperty("AllCards"), cards);
                    serializedManager.ApplyModifiedProperties();
                }
            }
        }
    }

    private static void AddMissingCards(SerializedProperty list, Card[] cards)
    {
        var existing = new HashSet<UnityEngine.Object>();
        for (int i = 0; i < list.arraySize; i++)
            existing.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);

        foreach (Card card in cards)
        {
            if (card == null || !existing.Add(card)) continue;
            int index = list.arraySize;
            list.InsertArrayElementAtIndex(index);
            list.GetArrayElementAtIndex(index).objectReferenceValue = card;
        }
    }
}
