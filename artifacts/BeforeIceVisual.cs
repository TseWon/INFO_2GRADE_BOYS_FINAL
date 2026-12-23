using System.Collections.Generic;
using UnityEngine;

namespace HollowCreek
{
    [DefaultExecutionOrder(9000)]
    public sealed class MarrowVisual : MonoBehaviour
    {
        readonly List<(Transform source, Transform target, Quaternion offset)> joints = new();
        Material surface;
        public HollowCreekCampaign pursuit;
        Transform chest,neck,head;
        Transform sourceRoot, targetRoot;
        Vector3 restRoot, restTarget;

        public void Bind()
        {
            var original = GetComponentInChildren<SkinnedMeshRenderer>(true);
            var model = Resources.Load<GameObject>("D9/Marrow/Marrow");
            var color = Resources.Load<Texture2D>("D9/Marrow/Albedo");
            if (!original || !model || !color || !original.sharedMaterial)
            {
                Debug.LogWarning("Marrow assets unavailable. Keeping original visual.", this);
                return;
            }

            var parent = original.transform.parent;
            var bones = new Dictionary<string, Transform>();
            foreach (var bone in parent.GetComponentsInChildren<Transform>(true))
                bones[bone.name] = bone;

            var instance = Instantiate(model, parent, false);
            var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
            foreach (var target in instance.GetComponentsInChildren<Transform>(true))
            {
                if (!bones.TryGetValue(target.name, out var source)) continue;
                if(target.name=="Chest")chest=target;
                if(target.name=="Neck")neck=target;
                if(target.name=="Head")head=target;
                if (target.name == "Root")
                {
                    sourceRoot = source;
                    targetRoot = target;
                    restRoot = source.localPosition;
                    restTarget = target.localPosition;
                }
                // Transfer rotations in world space while keeping the new limb lengths.
                joints.Add((source, target, Quaternion.Inverse(source.rotation) * target.rotation));
            }
            if (!skin || !targetRoot || joints.Count < 27)
            {
                Debug.LogWarning($"Marrow binding incomplete ({joints.Count}). Keeping original visual.", this);
                joints.Clear();
                targetRoot = null;
                instance.SetActive(false);
                Destroy(instance);
                return;
            }

            surface = new Material(original.sharedMaterial);
            surface.mainTexture = color;
            surface.mainTextureScale = Vector2.one;
            surface.mainTextureOffset = Vector2.zero;
            surface.color = Color.white;
            surface.DisableKeyword("_NORMALMAP");
            if (surface.HasProperty("_Glossiness")) surface.SetFloat("_Glossiness", .31f);
            skin.sharedMaterial = surface;
            skin.updateWhenOffscreen = true;
            original.forceRenderingOff = true;
        }

        void LateUpdate()
        {
            if (!targetRoot) return;
            targetRoot.localPosition = restTarget + targetRoot.parent.InverseTransformVector(
                sourceRoot.parent.TransformVector(sourceRoot.localPosition - restRoot));
            foreach (var joint in joints)
                joint.target.rotation = joint.source.rotation * joint.offset;
            float weight=pursuit?pursuit.InspectionWeight:0;
            if(weight<=0)return;
            var axis=Vector3.Cross(Vector3.up,pursuit.monster.right);
            if(chest)chest.rotation=Quaternion.AngleAxis(weight*22,axis)*chest.rotation;
            if(neck)neck.rotation=Quaternion.AngleAxis(weight*8,axis)*neck.rotation;
            if(head)head.rotation=Quaternion.AngleAxis(weight*13*Mathf.Sin(Time.time*2.35f),Vector3.up)*
                Quaternion.AngleAxis(-weight*12,axis)*head.rotation;
        }

        void OnDestroy()
        {
            if (surface) Destroy(surface);
        }
    }
}
