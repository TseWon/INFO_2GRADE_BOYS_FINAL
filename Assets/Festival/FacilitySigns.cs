using UnityEngine;
using UnityEngine.SceneManagement;
namespace HollowCreek
{
    static class FacilitySigns
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }
        static void Install(Scene scene, LoadSceneMode mode)
        {
            if (!scene.path.StartsWith("Assets/Scene/SoloScene")) return;
            var roots = scene.GetRootGameObjects();
            Transform eye = null;
            foreach (var root in roots) {
                var p = root.GetComponentInChildren<SnowFirstPerson>();
                if (p && p.viewCamera) { eye = p.viewCamera.transform; break; }
            }
            if (!eye) return;
            foreach (var root in roots) {
                var flow = root.GetComponentInChildren<SoloScene2Flow>();
                if (flow && flow.elevatorInteractionPoint)
                    Plate(flow.elevatorInteractionPoint, eye, "SECURITY   /   02\nAUTHORIZED LIFT", false);
                foreach (var l in root.GetComponentsInChildren<Light>())
                    if (scene.name == "SoloScene2" && l.name == "Passage light")
                        l.color = Color.Lerp(l.color,new Color(.55f,.84f,.85f),.48f);
                foreach (var t in root.GetComponentsInChildren<HollowCreekTarget>(true)) {
                    string caption = t.interaction switch {
                        Interaction.Entrance => "HOLLOW CREEK\nSTATION 01    RESTRICTED",
                        Interaction.Profile => "ORDERS   /   N",
                        Interaction.WeakWall => "ISOLATION   B1\nSEAL BROKEN",
                        Interaction.Sliding => "B2   /   ARCHIVES\nSECURITY   04",
                        Interaction.Radio => "SIGNAL CORPS   /   RX",
                        Interaction.SealDoor => "FIRE DOOR   /   LOCK",
                        Interaction.Vent => "AIR RETURN   /   05",
                        _ => null
                    };
                    if (caption != null) Plate(t.transform,eye,caption,t.interaction == Interaction.WeakWall || t.interaction == Interaction.SealDoor);
                }
            }
        }
        static void Plate(Transform anchor, Transform eye, string caption, bool danger)
        {
            var box = anchor.GetComponent<Collider>();
            var pos = box ? box.bounds.center + Vector3.up * box.bounds.extents.y : anchor.position;
            var face = Vector3.ProjectOnPlane(pos-eye.position,Vector3.up);
            if (face.sqrMagnitude < .001f) face = Vector3.forward;
            var plate = new GameObject("Facility ID").transform;
            plate.SetPositionAndRotation(pos+Vector3.up*.23f, Quaternion.LookRotation(face));
            plate.SetParent(anchor,true);
            var mesh = plate.gameObject.AddComponent<TextMesh>();
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontSize = 64;
            mesh.characterSize = .023f;
            mesh.color = danger ? new Color(1,.62f,.32f) : new Color(.92f,.9f,.72f);
            mesh.text = caption;
            plate.gameObject.AddComponent<SignSight>();
            var panel = new GameObject("Enamel");
            panel.transform.SetPositionAndRotation(plate.position+plate.forward*.012f,plate.rotation);
            panel.transform.localScale = new Vector3(mesh.GetComponent<Renderer>().localBounds.size.x+.14f,caption.Contains("\n")?.39f:.23f,.018f);
            panel.transform.SetParent(plate,true);
            panel.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var surface = panel.AddComponent<MeshRenderer>();
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.sharedMaterial = Resources.Load<Material>("D9/Sleeve");
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_Color", new Color(.08f,.13f,.14f));
            surface.SetPropertyBlock(tint);
        }
    }
}
