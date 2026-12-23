using UnityEngine;
using UnityEngine.Rendering;

namespace HollowCreek
{
    // Two small orthographic views of the live skeletons. No camera recursion or CPU mesh baking.
    [DefaultExecutionOrder(9100)]
    public sealed class SoloActorReflections : MonoBehaviour
    {
        const int Tile = 192;
        const int PaneTile = 512;
        public bool windowReflections = true;
        RenderTexture panes;
        readonly Actor[] visible = new Actor[2];
        sealed class Actor
        {
            public SkinnedMeshRenderer source;
            public Transform[] bones;
            public Matrix4x4[] bind;
            public readonly Matrix4x4[] pose = new Matrix4x4[48];
            public Mesh proxy, paneDetail;
            public bool highDetail;
            public Texture skin;
            public readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        }

        readonly Actor[] actors = new Actor[2];
        readonly Vector4[] centers = new Vector4[2], axes = new Vector4[2], ups = new Vector4[2];
        Camera eye;
        Material capture;
        RenderTexture atlas;
        CommandBuffer commands;
        public static void RegisterCreature(ProjectNullAnimationDriver creature)
        {
            if (creature.gameObject.scene.name != "SoloScene2") return;
            var manager = FindFirstObjectByType<SoloActorReflections>();
            if (manager) manager.Register(creature.transform, 1);
        }

        void OnEnable()
        {
            eye = GetComponent<SnowFirstPerson>().viewCamera;
            capture = new Material(Resources.Load<Shader>("SoloActorCapture"));
            atlas = new RenderTexture(Tile * 2, Tile, 16, RenderTextureFormat.ARGB32)
                { name = "Solo actor reflections", wrapMode = TextureWrapMode.Clamp };
            atlas.Create();
            panes = new RenderTexture(PaneTile * 2, PaneTile, 16, RenderTextureFormat.ARGB32, 5)
                { name = "Solo window reflections", useMipMap = true, autoGenerateMips = false,
                  filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            panes.Create();
            commands = new CommandBuffer { name = "Solo reflected actors" };
            Register(transform, 0);
            var monster = FindFirstObjectByType<ProjectNullAnimationDriver>();
            if (monster) Register(monster.transform, 1);
        }

        void Register(Transform root, int slot)
        {
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!r.sharedMesh || (slot == 1 && r.forceRenderingOff)) continue;
                var key = r.sharedMesh.name;
                if (slot == 0 && key != "USSoldier_Skinned") continue;
                if (slot == 1 && key != "MarrowBody" && key != "NullSkin" && key != "output") continue;
                if (key == "NullSkin") key = "output";
                var mesh = Resources.Load<Mesh>("Mirror_" + key);
                if (!mesh) continue;
                var bones = r.bones;
                var bind = mesh.bindposes;
                if (bones.Length != bind.Length || bones.Length > 48) continue;
                actors[slot] = new Actor { source = r, bones = bones, bind = bind,
                    proxy = mesh, paneDetail = Resources.Load<Mesh>("PaneDetail_" + key), skin = r.sharedMaterial.mainTexture };
            }
        }

        void LateUpdate()
        {
            if (!eye) return;

            Vector3 cameraPos = eye.transform.position;
            Vector3 mirror = cameraPos;
            mirror.y = .18f - cameraPos.y;
            commands.Clear();
            commands.SetRenderTarget(atlas);
            commands.ClearRenderTarget(true, true, Color.clear);
            int count = 0;
            foreach (var a in actors)
            {
                if (a == null || !a.source || !a.source.gameObject.activeInHierarchy || !a.source.enabled) continue;
                var bounds = a.source.bounds;
                Vector3 center = bounds.center;
                if ((center - cameraPos).sqrMagnitude > 144) continue;
                Vector3 forward = (center - mirror).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                if (right.sqrMagnitude < .001f) right = eye.transform.right;
                right.Normalize();
                float extent = Mathf.Max(1.14f, bounds.extents.magnitude * .91f);
                visible[count] = a;
                centers[count] = center;
                centers[count].w = 1f / extent;
                axes[count] = right / extent;
                ups[count] = Vector3.Cross(forward, right) / extent;
                for (int j = 0; j < a.bones.Length; j++)
                    if (a.bones[j]) a.pose[j] = a.bones[j].localToWorldMatrix * a.bind[j];
                var block = a.properties;
                block.SetMatrixArray("_Pose", a.pose);
                block.SetVector("_Origin", center);
                block.SetVector("_Across", axes[count]);
                block.SetVector("_Upward", ups[count]);
                block.SetVector("_Forward", forward);
                if (a.skin) block.SetTexture("_Skin", a.skin);
                commands.SetViewport(new Rect(count * Tile, 0, Tile, Tile));
                commands.DrawMesh(a.proxy, Matrix4x4.identity, capture, 0, 0, block);
                count++;
            }
            // Windows and roof share one camera-facing view, including when looking straight up.
            // Keep the floor view independent so a change of pitch never flips its reflections.
            bool drawPanes = windowReflections && count > 0 && eye.transform.forward.y > -.94f;
            if (drawPanes)
            {
                commands.SetRenderTarget(panes);
                commands.ClearRenderTarget(true, true, Color.clear);
                Vector3 across = -eye.transform.right, up = eye.transform.up;
                for (int i = 0; i < count; i++)
                {
                    var a = visible[i];
                    var block = a.properties;
                    block.SetVector("_Across", across * centers[i].w);
                    block.SetVector("_Upward", up * centers[i].w);
                    block.SetVector("_Forward", -eye.transform.forward);
                    commands.SetViewport(new Rect(i * PaneTile, 0, PaneTile, PaneTile));
                    // A one-metre hysteresis band avoids toggling meshes on the distance boundary.
                    float limit = a.highDetail ? 6f : 5f;
                    a.highDetail = a.paneDetail && (cameraPos - (Vector3)centers[i]).sqrMagnitude < limit * limit
                        && eye.transform.forward.y < .82f;
                    commands.DrawMesh(a.highDetail ? a.paneDetail : a.proxy, Matrix4x4.identity, capture, 0, 0, block);
                }
                commands.GenerateMips(panes);
                Shader.SetGlobalVector("_PaneAcross", across);
                Shader.SetGlobalVector("_PaneUp", up);
                Shader.SetGlobalTexture("_PaneActors", panes);
            }
            Shader.SetGlobalFloat("_PaneCount", drawPanes ? count : 0);
            if (count > 0)
            {
                Graphics.ExecuteCommandBuffer(commands);
                Shader.SetGlobalTexture("_SoloActors", atlas);
                Shader.SetGlobalVectorArray("_SoloCenters", centers);
                Shader.SetGlobalVectorArray("_SoloAxes", axes);
                Shader.SetGlobalVectorArray("_SoloUps", ups);
            }
            Shader.SetGlobalFloat("_SoloCount", count);
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat("_SoloCount", 0);
            Shader.SetGlobalTexture("_SoloActors", null);
            Shader.SetGlobalFloat("_PaneCount", 0);
            Shader.SetGlobalTexture("_PaneActors", null);
            if (panes) { panes.Release(); Destroy(panes); }
            commands?.Release();
            if (atlas) { atlas.Release(); Destroy(atlas); }
            if (capture) Destroy(capture);
        }
    }
}
