using UnityEngine;

namespace FacilityEscape
{
    // Replace the child meshes with your own character. Keep the head/pose references.
    public sealed class MultiEscapeAvatar : MonoBehaviour
    {
        [SerializeField] private MultiEscapePlayer player;
        [SerializeField] private Transform visualRoot, head, seatedLegs, standingLegs;
        private Transform blindfold, earDefenders;
        private Vector3 standingScale;

        private readonly System.Collections.Generic.Dictionary<Material,Material> fades = new System.Collections.Generic.Dictionary<Material,Material>();
        private void OnDestroy(){foreach(var m in fades.Values) if(m) Destroy(m);}
        private void Awake()
        {
            if (visualRoot) {
                standingScale = visualRoot.localScale;
                foreach(var renderer in visualRoot.GetComponentsInChildren<Renderer>(true)){
                    var materials=renderer.sharedMaterials;
                    for(int i=0;i<materials.Length;i++){
                        var src=materials[i];
                        if(!src || src.shader.name!="Standard")continue;
                        if(!fades.TryGetValue(src,out var m)){
                            m=new Material(src); fades.Add(src,m);
                            var color=m.color;color.a=.75f;m.color=color;
                            m.SetOverrideTag("RenderType","Transparent");m.SetFloat("_Mode",2);
                            m.SetInt("_SrcBlend",5);m.SetInt("_DstBlend",10);m.SetInt("_ZWrite",0);
                            m.DisableKeyword("_ALPHATEST_ON");m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                            m.EnableKeyword("_ALPHABLEND_ON");m.renderQueue=3000;
                        }
                        materials[i]=m;
                    }
                    renderer.sharedMaterials=materials;
                }
            }
            if (head == null) return;
            blindfold = head.Find("Blindfold");
            earDefenders = head.Find("EarDefenders");
        }

        private void LateUpdate()
        {
            if (player == null || visualRoot == null) return;
            bool free = player.SensoryRestrictionsReleased;
            if (blindfold != null) blindfold.gameObject.SetActive(!free);
            if (earDefenders != null) earDefenders.gameObject.SetActive(false);
            var lan = player.Game.Lan;
            visualRoot.gameObject.SetActive(!player.LocalInput && (lan == null || lan.Connected));
            if (!visualRoot.gameObject.activeSelf) return;
            visualRoot.localScale = Vector3.Scale(standingScale, new Vector3(1, MultiEscapeCampaign.AtVent(player.transform.position) ? .54f : 1, 1));
            visualRoot.localRotation = free
                ? Quaternion.Euler(0, player.ViewCamera.transform.eulerAngles.y, 0) : Quaternion.identity;
            if (head != null) head.rotation = player.ViewCamera.transform.rotation;
            if (seatedLegs != null) seatedLegs.gameObject.SetActive(!free);
            if (standingLegs != null) standingLegs.gameObject.SetActive(free);
        }
    }
}
