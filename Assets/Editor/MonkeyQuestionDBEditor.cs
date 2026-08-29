#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MonkeyWalkGame
{
    [CustomEditor(typeof(MonkeyQuestionDatabase))]
    public class MonkeyQuestionDBEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            GUILayout.Space(15);
            var db = (MonkeyQuestionDatabase)target;

            if (GUILayout.Button("Tambahkan Contoh Soal STT Dasar", GUILayout.Height(30)))
            {
                Undo.RecordObject(db, "Add Example Questions");

                db.questions.Add(new QuestionData
                {
                    questionType = "Mengenal Angka",
                    questionText = "Ini angka berapa?",
                    correctAnswer = 3
                });

                db.questions.Add(new QuestionData
                {
                    questionType = "Hitung Benda",
                    questionText = "Ada berapa apel di gambar?",
                    correctAnswer = 5
                });

                db.questions.Add(new QuestionData
                {
                    questionType = "Pilih Angka",
                    questionText = "Angka manakah yang merupakan angka empat?",
                    correctAnswer = 4
                });

                EditorUtility.SetDirty(db);
                Debug.Log("[MonkeyQuestionDB] Contoh soal STT berhasil ditambahkan!");
            }
            
            GUILayout.Space(10);
            EditorGUILayout.HelpBox($"Total Soal Tersedia: {db.questions.Count}", MessageType.Info);
        }
    }
}
#endif
