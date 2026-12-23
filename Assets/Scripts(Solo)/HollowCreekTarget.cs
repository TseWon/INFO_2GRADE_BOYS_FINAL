using UnityEngine;
namespace HollowCreek
{
    public sealed class HollowCreekTarget : MonoBehaviour
    {
        public Interaction interaction;
        public string label;
        public Route route;
        public HollowCreekCampaign campaign;
        public Transform marker;
        public bool Available => campaign != null && campaign.IsAvailable(this);
        Light halo;
        void Start()
        {
            int index=(int)interaction-(int)Interaction.Note1;
            if(campaign && (campaign.sceneNumber==2 || campaign.sceneNumber==3) && ((index>=0 && index<4) ||
                interaction==Interaction.Acrostic || interaction==Interaction.Digits || interaction==Interaction.Radio ||
                interaction==Interaction.Sliding || interaction==Interaction.Cabinet))
                halo=LabHint.Create(transform);
        }
        void Update()
        {
            if(halo){
                int index=(int)interaction-(int)Interaction.Note1;
                LabHint.Refresh(halo,campaign,marker,Available && !campaign.Rules.HasNote(index));
            }
            if (marker != null)
            {
                marker.gameObject.SetActive(Available);
                marker.localScale = Vector3.one * (.07f + Mathf.Sin(Time.time * 3) * .012f);
            }
        }
        public void Use() { if (Available) campaign.Interact(this); }
        void OnDisable() { if(halo)halo.enabled=false; if (marker != null) marker.gameObject.SetActive(false); }
    }
    internal static class LabHint
    {
        internal static Light Create(Transform owner)
        {
            var light=new GameObject("Lab interaction glow").AddComponent<Light>();
            light.transform.SetParent(owner,false);
            light.type=LightType.Point;
            light.color=Color.white;
            light.range=1.25f;
            light.shadows=LightShadows.None;
            light.enabled=false;
            return light;
        }
        internal static void Refresh(Light light,HollowCreekCampaign campaign,Transform marker,bool available)
        {
            light.enabled=available && campaign.player &&
                (campaign.Rules.stage is Stage.Search or Stage.Radio or Stage.Acrostic or Stage.WeakWall);
            if(!light.enabled)return;
            var anchor=marker?marker.position:light.transform.parent.position;
            var toEye=campaign.player.viewCamera.transform.position-anchor;
            light.transform.position=anchor+Vector3.up*.12f+toEye.normalized*.17f;
            light.intensity=1.6f+.35f*Mathf.Sin(Time.time*2.7f);
        }
    }
}
