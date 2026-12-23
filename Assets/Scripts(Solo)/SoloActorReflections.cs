using UnityEngine;
using UnityEngine.Rendering;

namespace HollowCreek
{
    // Two small orthographic views of the live skeletons. No camera recursion or CPU mesh baking.
    [DefaultExecutionOrder(9100)]
    public sealed class SoloActorReflections : MonoBehaviour
    {
        const int Tile = 256;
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
        Material capture, portrait;
        Mesh windowSoldier;
        Transform carbine;
        bool searchedEquipment, cachedPortrait, lastArmed;
        Vector3 lastEye;
        Quaternion lastRotation;
        int lastCapture;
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
            portrait = new Material(capture);
            portrait.EnableKeyword("WINDOW_SOLDIER");
            portrait.SetTexture("_Carbine", Resources.Load<Texture2D>("D9/Reviewed/Carbine"));
            windowSoldier = Resources.Load<Mesh>("WindowSoldier");
            atlas = new RenderTexture(Tile * 2, Tile, 16, RenderTextureFormat.ARGB32, 5)
                { name = "Solo actor reflections", useMipMap = true, autoGenerateMips = false,
                  filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            atlas.Create();
            panes = new RenderTexture(PaneTile * 3, PaneTile, 16, RenderTextureFormat.ARGB32, 5)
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

        // FestivalView builds the weapon in Start, so resolve it after all Start calls.
        void FindEquipment()
        {
            searchedEquipment = true;
            foreach (var filter in eye.GetComponentsInChildren<MeshFilter>(true))
                if (filter.name == "Carbine(Clone)") { carbine = filter.transform; break; }
        }

        // The first-person rig retracts both arms behind the backpack. Pose sleeves
        // relative to the animated chest in the FBX's Z-up bind space, only for reflections.
        static void PoseSleeve(Matrix4x4[] pose, int upper, float side, bool armed)
        {
            var shoulder = new Vector3(side*.0018f,0,.01446f);
            var elbow = new Vector3(side*.0034f,0,.012f);
            var palm = new Vector3(side*.0052f,-.0014f,.0093f);
            var joint = new Vector3(side*.00263f,armed ? (side>0 ? -.0009f : -.00165f) : 0,
                armed && side<0 ? .01215f : .01185f);
            var target = armed ? (side>0 ? new Vector3(.0013f,-.00295f,.01225f) : new Vector3(-.00098f,-.00465f,.0122f))
                : new Vector3(side*.003f,-.0018f,.0088f);
            var upperRotation=Quaternion.FromToRotation(elbow-shoulder,joint-shoulder);
            var lowerRotation=Quaternion.FromToRotation(palm-elbow,target-joint);
            pose[upper] = pose[2] * Matrix4x4.TRS(shoulder,upperRotation,Vector3.one) * Matrix4x4.Translate(-shoulder);
            pose[upper+1] = pose[2] * Matrix4x4.TRS(joint,lowerRotation,Vector3.one) * Matrix4x4.Translate(-elbow);
            pose[upper+2] = pose[upper+1];
        }

        void LateUpdate()
        {
            if (!eye) return;
            if (!searchedEquipment) FindEquipment();
            bool armed=carbine && carbine.gameObject.activeInHierarchy;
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
                if (a == actors[0])
                {
                    PoseSleeve(a.pose,6,1,armed);
                    PoseSleeve(a.pose,10,-1,armed);
                    a.pose[19]=armed ? a.pose[2] : Matrix4x4.zero;
                }
                var block = a.properties;
                block.SetMatrixArray("_Pose", a.pose);
                block.SetVector("_Origin", center);
                block.SetVector("_Across", axes[count]);
                block.SetVector("_Upward", ups[count]);
                block.SetVector("_Forward", forward);
                if (a.skin) block.SetTexture("_Skin", a.skin);
                float limit = a.highDetail ? 6f : 5f;
                a.highDetail = a.paneDetail && (cameraPos - center).sqrMagnitude < limit * limit;
                commands.SetViewport(new Rect(count * Tile, 0, Tile, Tile));
                // Reserve the detailed silhouette for downward close inspection.
                commands.DrawMesh(a.highDetail && eye.transform.forward.y < -.55f ? a.paneDetail : a.proxy,
                    Matrix4x4.identity, capture, 0, 0, block);
                count++;
            }
            if (count > 0) commands.GenerateMips(atlas);
            // Windows and roof share one camera-facing view, including when looking straight up.
            // Keep the floor view independent so a change of pitch never flips its reflections.
            bool drawPanes = windowReflections && count > 0 && eye.transform.forward.y > -.94f;
            bool detailed = drawPanes && visible[0] == actors[0] && windowSoldier && visible[0].highDetail
                && Mathf.Abs(eye.transform.forward.y) < .7f;
            // Reuse at most one idle frame. Never throttle camera motion, equipment changes or creatures.
            bool solo = detailed && count == 1;
            bool reuse = solo && cachedPortrait && lastArmed == armed && cameraPos == lastEye
                && eye.transform.rotation == lastRotation && Time.frameCount == lastCapture+1
                && Time.unscaledDeltaTime < 1f/60f && panes.IsCreated();
            cachedPortrait = solo;
            if (drawPanes && !reuse)
            {
                lastCapture = Time.frameCount;
                lastEye = cameraPos;
                lastRotation = eye.transform.rotation;
                lastArmed = armed;
                commands.SetRenderTarget(panes);
                commands.ClearRenderTarget(true, true, Color.clear);
                Vector3 across = -eye.transform.right, up = eye.transform.up;
                Shader.SetGlobalFloat("_PanePortrait", detailed ? 1 : 0);
                for (int i = 0; i < count; i++)
                {
                    var a = visible[i];
                    var block = a.properties;
                    block.SetVector("_Across", across * centers[i].w);
                    block.SetVector("_Upward", up * centers[i].w);
                    block.SetVector("_Forward", -eye.transform.forward);
                    // Rotate the portrait into two adjacent tiles. Leave the last tile for the creature.
                    if (i == 0 && detailed)
                    {
                        block.SetVector("_Across", up * centers[i].w);
                        block.SetVector("_Upward", -across * (2 * centers[i].w));
                        commands.SetViewport(new Rect(0,0,2*PaneTile,PaneTile));
                        commands.DrawMesh(windowSoldier, Matrix4x4.identity, portrait, 0, 0, block);
                        continue;
                    }
                    commands.SetViewport(new Rect(i * 2 * PaneTile, 0, PaneTile, PaneTile));
                    commands.DrawMesh(a.highDetail && eye.transform.forward.y < .82f ? a.paneDetail : a.proxy,
                        Matrix4x4.identity, capture, 0, 0, block);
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
            cachedPortrait = false;
            searchedEquipment = false;
            Shader.SetGlobalFloat("_SoloCount", 0);
            Shader.SetGlobalTexture("_SoloActors", null);
            Shader.SetGlobalFloat("_PaneCount", 0);
            Shader.SetGlobalTexture("_PaneActors", null);
            if (panes) { panes.Release(); Destroy(panes); }
            commands?.Release();
            if (atlas) { atlas.Release(); Destroy(atlas); }
            if (capture) Destroy(capture);
            if (portrait) Destroy(portrait);
        }
    }
}
