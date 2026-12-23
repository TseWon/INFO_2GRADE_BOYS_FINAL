using UnityEngine;

namespace HollowCreek
{
    [RequireComponent(typeof(Collider))]
    public sealed class HollowCreekDocument : MonoBehaviour
    {
        public string interactionLabel = "연구 문서 읽기";
        public string heading = "PROJECT NULL 연구 보고서";
        public string metadata = "보안 등급 3 · 내부 열람 전용";
        [TextArea(5, 16)] public string[] pages = { "문서 내용이 훼손되어 판독할 수 없습니다." };
        public Route route = Route.Undecided;
        public int minimumScene = 2;
        public int maximumScene = 4;
        public HollowCreekCampaign campaign;
        public Transform marker;

        public bool Available => campaign != null && campaign.IsAvailable(this);

        void Awake()
        {
            if (campaign == null) campaign = FindFirstObjectByType<HollowCreekCampaign>();
        }

        Light halo;
        bool read;
        void Start()
        {
            if(campaign && (campaign.sceneNumber==2 || campaign.sceneNumber==3))halo=LabHint.Create(transform);
        }
        void Update()
        {
            if(halo)LabHint.Refresh(halo,campaign,marker,!read && Available);
            if (marker == null) return;
            marker.gameObject.SetActive(Available);
            marker.localScale = Vector3.one * (.055f + Mathf.Sin(Time.time * 3f) * .009f);
        }

        public void Use()
        {
            if (Available) { read=true; campaign.ReadDocument(this); }
        }

        void OnDisable()
        {
            if(halo)halo.enabled=false;
            if (marker != null) marker.gameObject.SetActive(false);
        }
    }
}
