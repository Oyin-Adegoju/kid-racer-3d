using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Adds the first two traffic cars and their routes to CityTest: menu Kid Racer > Add Traffic Cars.
public static class TrafficSetup
{
    const float RoadHeight = 0.05f;

    [MenuItem("Kid Racer/Add Traffic Cars")]
    static void AddTrafficCars()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Add Traffic Cars", "Stop Play mode first, so the cars are saved in the scene.", "OK");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "CityTest" &&
            !EditorUtility.DisplayDialog("Add Traffic Cars",
                "The traffic routes are made for the CityTest scene. Add them to '" + scene.name + "' anyway?",
                "Add anyway", "Cancel"))
        {
            return;
        }

        // Running the menu again replaces the old traffic instead of adding a second set.
        var old = GameObject.Find("Traffic");
        if (old != null) Undo.DestroyObjectImmediate(old);

        var root = new GameObject("Traffic");
        Undo.RegisterCreatedObjectUndo(root, "Add Traffic Cars");

        // Traffic keeps to the right. Each lane is 6 units from its road's centre line.
        var outerLoop = CreateRoute(root.transform, "Route - Outer Loop", new Color(1f, 0.55f, 0.1f),
            new Vector3(78, 0, -78), new Vector3(78, 0, 78), new Vector3(-78, 0, 78), new Vector3(-78, 0, -78));

        // A figure-eight that drives straight through the centre junction in both directions.
        var centreRoute = CreateRoute(root.transform, "Route - Through The Centre", new Color(0.2f, 0.6f, 1f),
            new Vector3(66, 0, -6), new Vector3(66, 0, -66), new Vector3(6, 0, -66),
            new Vector3(6, 0, 78), new Vector3(-78, 0, 78), new Vector3(-78, 0, -6));

        CreateCar(root.transform, "Traffic Car - Outer Loop", outerLoop, new Vector3(78, 0, -20),
            "Assets/Materials/Car_Orange.mat");
        CreateCar(root.transform, "Traffic Car - Through The Centre", centreRoute, new Vector3(-40, 0, -6),
            "Assets/Materials/Car_Blue.mat");

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log("Kid Racer: added 2 traffic cars. Save the scene (Ctrl+S) to keep them.");
    }

    static TrafficRoute CreateRoute(Transform parent, string name, Color color, params Vector3[] corners)
    {
        var routeObject = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(routeObject, "Add Traffic Cars");
        routeObject.transform.SetParent(parent, false);

        var route = routeObject.AddComponent<TrafficRoute>();
        route.gizmoColor = color;
        route.corners = new List<Vector3>();
        foreach (Vector3 corner in corners)
        {
            route.corners.Add(new Vector3(corner.x, RoadHeight, corner.z));
        }
        route.Rebuild();
        return route;
    }

    static void CreateCar(Transform parent, string name, TrafficRoute route, Vector3 startNear, string materialPath)
    {
        var car = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(car, "Add Traffic Cars");
        car.transform.SetParent(parent, false);

        var paint = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Barrier_Dark.mat");

        // A simple block car, about the same size as the player's car.
        AddPart(car, PrimitiveType.Cube, "Body", new Vector3(0f, 0.85f, 0f), Vector3.zero, new Vector3(3.4f, 1.1f, 7.2f), paint);
        AddPart(car, PrimitiveType.Cube, "Cabin", new Vector3(0f, 1.75f, -0.4f), Vector3.zero, new Vector3(2.9f, 0.8f, 3.6f), dark);
        foreach (float x in new[] { -1.6f, 1.6f })
        {
            foreach (float z in new[] { -2.4f, 2.4f })
            {
                AddPart(car, PrimitiveType.Cylinder, "Wheel", new Vector3(x, 0.6f, z), new Vector3(0f, 0f, 90f),
                    new Vector3(1.2f, 0.3f, 1.2f), dark);
            }
        }

        var box = car.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.95f, 0f);
        box.size = new Vector3(3.4f, 1.8f, 7.2f);

        var rb = car.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        var traffic = car.AddComponent<TrafficCar>();
        traffic.route = route;
        traffic.startDistance = route.NearestDistance(startNear);

        car.transform.position = route.PointAt(traffic.startDistance);
        car.transform.rotation = Quaternion.LookRotation(route.DirectionAt(traffic.startDistance), Vector3.up);
    }

    static void AddPart(GameObject car, PrimitiveType type, string name, Vector3 position, Vector3 rotation,
        Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(car.transform, false);
        part.transform.localPosition = position;
        part.transform.localEulerAngles = rotation;
        part.transform.localScale = scale;

        // The car uses one box collider on its root, so the parts need none.
        Object.DestroyImmediate(part.GetComponent<Collider>());

        if (material != null) part.GetComponent<Renderer>().sharedMaterial = material;
    }
}
