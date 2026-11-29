using System.Collections.Generic;
using UnityEngine;

// A room boundary for props; it never blocks the player's collider.
// The local forward axis points into the next room.
[DefaultExecutionOrder(1000)]
public class ObjectPassageFilter : MonoBehaviour
{
    [SerializeField] private Vector2 openingSize = new Vector2(3, 3);
    [SerializeField] private Transform[] restrictedRoots;
    [SerializeField] private Rigidbody[] allowedObjects;
    [SerializeField] private ObjectInteraction interaction;
    [SerializeField] private bool blockBothDirections = true;

    private struct Pose
    {
        public Vector3 position, scale;
        public Quaternion rotation;
        public Bounds bounds;
    }

    private static readonly List<ObjectPassageFilter> active = new List<ObjectPassageFilter>();
    private readonly Dictionary<Rigidbody, Pose> poses = new Dictionary<Rigidbody, Pose>();
    private Rigidbody[] bodies;
    private float nextDiscovery;

    private void OnEnable() { active.Add(this); Discover(); }
    // During scene loading, OnEnable can run before other room objects exist.
    // Start sees the complete scene, including not-yet-materialized puzzle props.
    private void Start() { Discover(); }
    private void OnDisable() { active.Remove(this); poses.Clear(); }
    private void FixedUpdate() { CheckObjects(); }
    private void LateUpdate() { CheckObjects(); }

    private bool Restricts(Rigidbody body)
    {
        if (body == null) return false;
        if (allowedObjects != null)
            foreach (var allowed in allowedObjects)
                if (body == allowed) return false;
        if (restrictedRoots == null || restrictedRoots.Length == 0) return true;
        foreach (var root in restrictedRoots)
            if (root != null && body.transform.IsChildOf(root)) return true;
        return false;
    }

    private static Bounds WorldBounds(Rigidbody body)
    {
        // Held props have their colliders disabled; include their visible geometry.
        var bounds = new Bounds(body.position, Vector3.zero);
        bool found = false;
        foreach (var renderer in body.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        foreach (var collider in body.GetComponentsInChildren<Collider>())
        {
            if (!collider.enabled || collider.isTrigger) continue;
            if (!found) { bounds = collider.bounds; found = true; }
            else bounds.Encapsulate(collider.bounds);
        }
        return bounds;
    }

    private static float Extent(Bounds bounds, Vector3 direction)
    {
        return Vector3.Dot(bounds.extents,
            new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z)));
    }

    private Pose ReadPose(Rigidbody body)
    {
        return new Pose { position = body.position, rotation = body.rotation,
            scale = body.transform.localScale, bounds = WorldBounds(body) };
    }

    private void Discover()
    {
        bodies = FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var body in bodies)
            if (Restricts(body) && !poses.ContainsKey(body)) poses[body] = ReadPose(body);
        nextDiscovery = Time.unscaledTime + 1;
    }

    private bool InOpening(Bounds bounds)
    {
        Vector3 offset = bounds.center - transform.position;
        return Mathf.Abs(Vector3.Dot(offset, transform.right)) <= openingSize.x * .5f + Extent(bounds, transform.right)
            && Mathf.Abs(Vector3.Dot(offset, transform.up)) <= openingSize.y * .5f + Extent(bounds, transform.up);
    }

    private void CheckObjects()
    {
        if (bodies == null || Time.unscaledTime >= nextDiscovery) Discover();
        foreach (var body in bodies)
        {
            if (!Restricts(body) || !body.gameObject.activeInHierarchy) continue;
            if (!poses.TryGetValue(body, out Pose previous)) previous = ReadPose(body);
            bool unchanged = body.position == previous.position && body.rotation == previous.rotation
                && body.transform.localScale == previous.scale && previous.bounds.size != Vector3.zero;
            if (unchanged && Mathf.Abs(Vector3.Dot(previous.bounds.center - transform.position, transform.forward))
                > Extent(previous.bounds, transform.forward)) continue;
            Pose current = ReadPose(body);
            float oldSide = Vector3.Dot(previous.bounds.center - transform.position, transform.forward);
            float newSide = Vector3.Dot(current.bounds.center - transform.position, transform.forward);
            bool fromSource = oldSide <= 0;
            float radius = Extent(current.bounds, transform.forward);
            bool crosses = fromSource ? newSide + radius > 0 : newSide - radius < 0;
            Bounds swept = previous.bounds;
            swept.Encapsulate(current.bounds);
            if (crosses && (fromSource || blockBothDirections) && InOpening(swept))
            {
                if (interaction != null) interaction.ReleaseIfHolding(body.gameObject);
                body.transform.localScale = previous.scale;
                body.rotation = previous.rotation;
                body.position = previous.position;
                body.transform.SetPositionAndRotation(previous.position, previous.rotation);
                Bounds restored = WorldBounds(body);
                float distance = Vector3.Dot(restored.center - transform.position, transform.forward);
                float reach = Extent(restored, transform.forward) + .06f;
                float correction = fromSource ? Mathf.Min(0, -reach - distance) : Mathf.Max(0, reach - distance);
                body.position += transform.forward * correction;
                body.transform.position = body.position;
                if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                Physics.SyncTransforms();
                current = ReadPose(body);
            }
            poses[body] = current;
        }
    }

    // Prevent picking props back up through a boundary after the player crosses it.
    public static bool CanReach(Vector3 eye, Rigidbody body)
    {
        foreach (var gate in active)
        {
            if (gate == null || !gate.Restricts(body)) continue;
            Vector3 target = WorldBounds(body).center;
            float a = Vector3.Dot(eye - gate.transform.position, gate.transform.forward);
            float b = Vector3.Dot(target - gate.transform.position, gate.transform.forward);
            if (a * b >= 0 || Mathf.Abs(a - b) < .00001f) continue;
            Vector3 crossing = Vector3.Lerp(eye, target, a / (a - b));
            if (gate.InOpening(new Bounds(crossing, Vector3.zero))) return false;
        }
        return true;
    }
}
