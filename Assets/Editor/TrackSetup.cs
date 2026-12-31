using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.U2D;

/// <summary>
/// One-off setup of the open scene for training: Tools > Set Up Training Track.
/// Creates the layers, checkpoints and finish trigger, then turns Environment into a prefab.
/// </summary>
public static class TrackSetup
{
    const int CheckpointCount = 20;
    const float CheckpointThickness = 0.1f;
    const string PrefabPath = "Assets/Prefabs/Environment.prefab";

    [MenuItem("Tools/Set Up Training Track")]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Track setup: leave Play mode first.");
            return;
        }
        if (File.Exists(PrefabPath))
        {
            Debug.LogError($"Track setup: {PrefabPath} already exists, so nothing was changed.");
            return;
        }

        // Find everything before changing anything.
        var objects = new Dictionary<string, GameObject>();
        foreach (string name in new[] { "Environment", "Background", "Closed Sprite Shape", "Inner Wall", "Finish", "Player" })
        {
            objects[name] = GameObject.Find(name);
            if (objects[name] == null)
            {
                Debug.LogError($"Track setup: no active object named '{name}' in the scene, so nothing was changed.");
                return;
            }
        }
        GameObject environment = objects["Environment"];
        GameObject track = objects["Closed Sprite Shape"];
        GameObject innerWall = objects["Inner Wall"];
        GameObject finish = objects["Finish"];
        GameObject player = objects["Player"];

        int wallLayer = GetOrCreateLayer("Wall");
        int carLayer = GetOrCreateLayer("Car");
        int checkpointLayer = GetOrCreateLayer("Checkpoint");

        track.layer = wallLayer;
        innerWall.layer = wallLayer;
        player.layer = carLayer;
        finish.layer = checkpointLayer;

        if (!finish.TryGetComponent(out BoxCollider2D finishTrigger))
            finishTrigger = finish.AddComponent<BoxCollider2D>();
        Bounds flag = finish.GetComponent<SpriteRenderer>().sprite.bounds;
        finishTrigger.offset = flag.center;
        finishTrigger.size = flag.size;
        finishTrigger.isTrigger = true;

        foreach (string name in new[] { "Background", "Closed Sprite Shape", "Inner Wall", "Finish" })
            objects[name].transform.SetParent(environment.transform);
        Collider2D[] checkpoints = CreateCheckpoints(environment.transform, track, innerWall, finish, player, checkpointLayer);
        player.transform.SetParent(environment.transform);

        if (!player.TryGetComponent(out LapTracker tracker))
            tracker = player.AddComponent<LapTracker>();
        tracker.checkpoints = checkpoints;
        tracker.finish = finishTrigger;

        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        AssetDatabase.Refresh();
        PrefabUtility.SaveAsPrefabAssetAndConnect(environment, PrefabPath, InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(environment.scene);
        Debug.Log($"Track setup: done, {checkpoints.Length} checkpoints created. Save the scene to keep it.");
    }

    /// <summary>
    /// Spreads the checkpoints evenly along the middle of the road, starting after the finish line
    /// and going the way the car faces.
    /// </summary>
    static Collider2D[] CreateCheckpoints(Transform environment, GameObject track, GameObject innerWall, GameObject finish, GameObject player, int layer)
    {
        List<Vector2> path = GetRoadCenter(track);

        // Start the path at the finish line.
        Vector2 finishPosition = finish.transform.position;
        int start = 0;
        for (int i = 1; i < path.Count; i++)
            if (Vector2.Distance(path[i], finishPosition) < Vector2.Distance(path[start], finishPosition))
                start = i;
        Vector2 pathDirection = path[(start + 1) % path.Count] - path[start];
        int step = Vector2.Dot(pathDirection, player.transform.right) > 0f ? 1 : -1;

        var ordered = new List<Vector2>();
        for (int i = 0; i <= path.Count; i++)
            ordered.Add(path[((start + i * step) % path.Count + path.Count) % path.Count]);

        float length = 0f;
        for (int i = 1; i < ordered.Count; i++)
            length += Vector2.Distance(ordered[i - 1], ordered[i]);
        float spacing = length / (CheckpointCount + 1); // the finish line fills the last gap

        var parent = new GameObject("Checkpoints").transform;
        parent.SetParent(environment, false);
        Physics2D.SyncTransforms();
        var outerEdge = track.GetComponent<EdgeCollider2D>();
        var innerEdge = innerWall.GetComponent<EdgeCollider2D>();

        var checkpoints = new List<Collider2D>();
        float travelled = 0f;
        for (int i = 1; i < ordered.Count && checkpoints.Count < CheckpointCount; i++)
        {
            Vector2 from = ordered[i - 1];
            Vector2 to = ordered[i];
            float segment = Vector2.Distance(from, to);
            float target = spacing * (checkpoints.Count + 1);
            if (travelled + segment >= target)
            {
                Vector2 position = Vector2.Lerp(from, to, (target - travelled) / segment);
                Vector2 direction = to - from;
                float halfWidth = Mathf.Max(
                    Vector2.Distance(position, outerEdge.ClosestPoint(position)),
                    Vector2.Distance(position, innerEdge.ClosestPoint(position)));

                var checkpoint = new GameObject($"Checkpoint {checkpoints.Count + 1:00}") { layer = layer };
                checkpoint.transform.SetParent(parent);
                checkpoint.transform.SetPositionAndRotation(position,
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));

                var trigger = checkpoint.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(CheckpointThickness, halfWidth * 2f);
                checkpoints.Add(trigger);
            }
            travelled += segment;
        }
        return checkpoints.ToArray();
    }

    static List<Vector2> GetRoadCenter(GameObject track)
    {
        const int samples = 50;
        Spline spline = track.GetComponent<SpriteShapeController>().spline;
        int count = spline.GetPointCount();
        var path = new List<Vector2>();
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            Vector3 a = spline.GetPosition(i);
            Vector3 b = a + spline.GetRightTangent(i);
            Vector3 d = spline.GetPosition(next);
            Vector3 c = d + spline.GetLeftTangent(next);
            for (int s = 0; s < samples; s++)
            {
                float t = s / (float)samples;
                float u = 1f - t;
                Vector3 point = u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
                path.Add(track.transform.TransformPoint(point));
            }
        }
        return path;
    }

    static int GetOrCreateLayer(string name)
    {
        int existing = LayerMask.NameToLayer(name);
        if (existing != -1)
            return existing;

        Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        var serialized = new SerializedObject(tagManager);
        SerializedProperty layers = serialized.FindProperty("layers");
        for (int i = 6; i < layers.arraySize; i++) // lower slots are reserved by Unity
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(layer.stringValue))
                continue;

            layer.stringValue = name;
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(tagManager);
            return i;
        }
        throw new System.InvalidOperationException($"No free layer slot for '{name}'.");
    }
}
