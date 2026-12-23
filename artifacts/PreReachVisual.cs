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
        Transform chest,neck,head,claw,flower;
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
                if(target.name=="ClawArm.Hand")claw=target;
                if(target.name=="FlowerArm.Wrist")flower=target;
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
            if(pursuit && pursuit.ExitStruggle && pursuit.GrateGrip>0){
                PullBar(claw,pursuit.ClawGrip,pursuit.GrateGrip);
                PullBar(flower,pursuit.FlowerGrip,pursuit.GrateGrip);
            }
            float weight=pursuit?pursuit.InspectionWeight:0;
            if(weight<=0)return;
            var axis=Vector3.Cross(Vector3.up,pursuit.monster.right);
            if(chest)chest.rotation=Quaternion.AngleAxis(weight*22,axis)*chest.rotation;
            if(neck)neck.rotation=Quaternion.AngleAxis(weight*8,axis)*neck.rotation;
            if(head)head.rotation=Quaternion.AngleAxis(weight*13*Mathf.Sin(Time.time*2.35f),Vector3.up)*
                Quaternion.AngleAxis(-weight*12,axis)*head.rotation;
        }

        // Solve the two arm chains after retargeting, keeping the animated elbow bend.
        static void PullBar(Transform wrist,Vector3 goal,float blend)
        {
            if(!wrist)return;
            var elbow=wrist.parent;
            var shoulder=elbow.parent;
            var delta=goal-shoulder.position;
            var axis=delta.normalized;
            float upper=Vector3.Distance(shoulder.position,elbow.position);
            float lower=Vector3.Distance(elbow.position,wrist.position);
            float reach=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.001f,upper+lower-.001f);
            float along=(upper*upper-lower*lower+reach*reach)/(2*reach);
            var pole=Vector3.ProjectOnPlane(elbow.position-shoulder.position,axis).normalized;
            var bend=axis*along+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            var start=shoulder.rotation;
            var flex=elbow.localRotation;
            shoulder.rotation=Quaternion.FromToRotation(elbow.position-shoulder.position,bend)*start;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,axis*reach-bend)*elbow.rotation;
            shoulder.rotation=Quaternion.Slerp(start,shoulder.rotation,blend);
            elbow.localRotation=Quaternion.Slerp(flex,elbow.localRotation,blend);
        }

        void OnDestroy()
        {
            if (surface) Destroy(surface);
        }
    }
}
