using UnityEngine;
using System.Collections.Generic;

namespace HollowCreek
{
    public sealed partial class HollowCreekCampaign
    {
        void PrepareLabReview()
        {
            var props = new List<Transform>();
            var floors = new List<Renderer>();
            Material resin = null;
            Vector3 note = new Vector3(68, 0, -2);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.StartsWith("Note4 ") && t.position.x > 50) note = t.position;
                if (n == "Original wall side panel" && t.TryGetComponent<MeshRenderer>(out var panel))
                    ObservationWindow(panel);
                if (t.TryGetComponent<Renderer>(out var r))
                {
                    if (n == "Resin floor tile · 54") resin = r.sharedMaterial;
                    if (n.StartsWith("Resin floor tile") || n == "Recessed perimeter floor" ||
                        n == "Movable lift platform" || ((n.StartsWith("B1 ") || n.StartsWith("B2 ")) &&
                        (n.Contains("floor") || n.Contains("landing") || n.Contains("step ") || n.Contains("tread"))))
                        floors.Add(r);
                }
                if (n.StartsWith("Lab Props Batch") || n is "LabProps_Batch04" or "HeavyLabAssets_Batch05"
                    or "Laboratory Fixtures & Missing Props" or "Laboratory Prop Expansion")
                    foreach (Transform child in t) props.Add(child);
            }
            var shader = Resources.Load<Shader>("D9/LabTileWorld");
            if (resin && shader)
            {
                var tile = new Material(shader) { mainTexture = resin.mainTexture, color = resin.color };
                gameObject.AddComponent<PropMaterialLifetime>().owned = tile;
                foreach (var floor in floors) floor.sharedMaterial = tile;
            }

            var groups = new [] { new List<Transform>(), new List<Transform>() };
            foreach (var prop in props)
            {
                var parts = prop.GetComponentsInChildren<MeshRenderer>(true);
                if (parts.Length == 0 || prop.GetComponentInChildren<HollowCreekTarget>(true)) continue;
                bool meshy = prop.parent.name.Contains("Batch") || prop.name.Split(' ')[0] is
                    "VisitorLogbook" or "SampleVialRack" or "DeskPhone" or "MicroscopeSlideBox" or
                    "CompactDataLogger" or "LifeSupportHose" or "AccessBadgeTray" or "LabStorageCanister";
                foreach (var part in parts)
                    if (part.name.Contains("Meshy")) meshy = true;
                groups[meshy ? 0 : 1].Add(prop);
            }
            foreach (var group in groups)
            for (int index = 0; index < group.Count; index++)
            {
                var prop = group[index];
                var parts = prop.GetComponentsInChildren<MeshRenderer>(true);
                bool meshy = group == groups[0];
                int columns = meshy ? 7 : 11;
                float pitch = 10f / columns;
                int rows = Mathf.Max(1,(group.Count-1)/columns);
                float z = meshy ? Mathf.Lerp(note.z - 1, -6.4f, (index / columns) / (float)rows)
                                : Mathf.Lerp(note.z + 2.8f, 6.4f, (index / columns) / (float)rows);
                prop.gameObject.SetActive(true);
                var bounds = parts[0].bounds;
                foreach (var part in parts) bounds.Encapsulate(part.bounds);
                float factor = Mathf.Min(1, (pitch - .1f) / Mathf.Max(.01f,bounds.size.x),
                    Mathf.Min(.8f,(meshy ? 3.2f : 5.4f)/rows) / Mathf.Max(.01f,bounds.size.z));
                var foot = new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                var target = new Vector3(note.x + .3f + (index % columns - (columns-1)*.5f)*pitch,.035f,z);
                prop.position = target + (prop.position-foot)*factor;
                prop.localScale *= factor;
            }
            Debug.Log($"Lab review: Meshy {groups[0].Count}, other {groups[1].Count}, floors {floors.Count}");
        }
    }
}
