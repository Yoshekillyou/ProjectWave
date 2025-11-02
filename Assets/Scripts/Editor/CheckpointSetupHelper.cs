using UnityEngine;
using UnityEditor;
using CheckpointSystem;

namespace EditorTools
{
    /// <summary>
    /// Helper tool to automatically convert empty GameObjects into checkpoints.
    /// Useful for bulk setup from imported Blender empties.
    /// </summary>
    public class CheckpointSetupHelper : EditorWindow
    {
        private bool _onlySelected = false;
        
        [MenuItem("Tools/Checkpoint Setup Helper")]
        public static void ShowWindow()
        {
            GetWindow<CheckpointSetupHelper>("Checkpoint Setup");
        }

        private void OnGUI()
        {
            GUILayout.Label("Bulk Checkpoint Setup", EditorStyles.boldLabel);
            GUILayout.Space(10);
            
            GUILayout.Label("This tool will:");
            GUILayout.Label("• Find empty GameObjects (or those with \"Checkpoint\" in name)");
            GUILayout.Label("• Add Checkpoint component");
            GUILayout.Label("• Add Sphere Collider trigger");
            GUILayout.Label("• Add Mesh Filter + Mesh Renderer with sphere mesh");
            GUILayout.Space(10);
            
            // Option toggle
            GUILayout.Label("Setup Options:", EditorStyles.boldLabel);
            _onlySelected = EditorGUILayout.Toggle("Only Selected Objects", _onlySelected);
            GUILayout.Space(5);
            
            if (_onlySelected && Selection.gameObjects.Length == 0)
            {
                EditorGUILayout.HelpBox("No objects selected! Select objects in the scene to use this option.", MessageType.Warning);
            }
            
            GUILayout.Space(10);
            
            // Setup button
            string buttonText = _onlySelected ? "Setup Selected Checkpoints" : "Setup All Checkpoints in Scene";
            GUI.enabled = !_onlySelected || Selection.gameObjects.Length > 0;
            
            if (GUILayout.Button(buttonText, GUILayout.Height(30)))
            {
                if (_onlySelected)
                {
                    SetupSelectedCheckpoints();
                }
                else
                {
                    SetupAllCheckpoints();
                }
            }
            
            GUI.enabled = true;
        }
        
        private static void SetupAllCheckpoints()
        {
            int count = 0;
            GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            
            foreach (GameObject obj in allObjects)
            {
                // Skip if already has Checkpoint component
                if (obj.GetComponent<Checkpoint>() != null) continue;
                
                // Only process empties or objects with "Checkpoint" in name
                if (obj.transform.childCount == 0 && obj.GetComponents<Component>().Length <= 2 ||
                    obj.name.ToLower().Contains("checkpoint"))
                {
                    SetupCheckpointGameObject(obj);
                    count++;
                }
            }
            
            EditorUtility.DisplayDialog("Complete", 
                $"Setup {count} checkpoints in the scene!", "OK");
        }
        
        private static void SetupSelectedCheckpoints()
        {
            int count = 0;
            GameObject[] selected = Selection.gameObjects;
            
            foreach (GameObject obj in selected)
            {
                if (obj.GetComponent<Checkpoint>() != null) continue;
                
                SetupCheckpointGameObject(obj);
                count++;
            }
            
            EditorUtility.DisplayDialog("Complete", 
                $"Setup {count} checkpoints from selection!", "OK");
        }
        
        private static void SetupCheckpointGameObject(GameObject obj)
        {
            // Add Checkpoint component
            Checkpoint checkpoint = obj.GetComponent<Checkpoint>();
            if (checkpoint == null)
            {
                checkpoint = obj.AddComponent<Checkpoint>();
            }
            
            // Add Mesh Filter
            MeshFilter meshFilter = obj.GetComponent<MeshFilter>();
            if (meshFilter == null)
            {
                meshFilter = obj.AddComponent<MeshFilter>();
                meshFilter.sharedMesh = GetSphereMesh();
            }
            
            // Add Mesh Renderer
            MeshRenderer meshRenderer = obj.GetComponent<MeshRenderer>();
            if (meshRenderer == null)
            {
                meshRenderer = obj.AddComponent<MeshRenderer>();
                meshRenderer.material = GetCheckpointMaterial();
            }
            
            // Add Sphere Collider (trigger)
            SphereCollider collider = obj.GetComponent<SphereCollider>();
            if (collider == null)
            {
                collider = obj.AddComponent<SphereCollider>();
                collider.isTrigger = true;
                collider.radius = 2f;
            }
            
            Debug.Log($"Setup checkpoint: {obj.name}");
        }
        
        private static Mesh GetSphereMesh()
        {
            // Get the default sphere mesh
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh mesh = sphere.GetComponent<MeshFilter>().sharedMesh;
            DestroyImmediate(sphere);
            return mesh;
        }
        
        private static Material GetCheckpointMaterial()
        {
            // Try to find existing material
            string[] guids = AssetDatabase.FindAssets("CheckpointMaterial t:Material");
            
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            
            // Create new material
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = Color.blue;
            mat.name = "CheckpointMaterial";
            
            string assetPath = "Assets/CheckpointMaterial.mat";
            AssetDatabase.CreateAsset(mat, assetPath);
            AssetDatabase.SaveAssets();
            
            return mat;
        }
    }
}

