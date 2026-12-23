using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowCreek
{
    [RequireComponent(typeof(SnowFirstPerson))]
    public sealed class SoloScene2Flow : MonoBehaviour
    {
        public Transform elevatorInteractionPoint;
        public SoloCinematicSlot transitionCinematic;
        public SoloScene2InteractionHint interactionHint;
        public float interactionRadius = 3f;
        SnowFirstPerson player;
        bool loading;
        Transform leftPanel, rightPanel;
        TextMesh indicator;
        float travel = 1.21f;
        bool opened;
        BoxCollider barrier;
        void Start()
        {
            if (!elevatorInteractionPoint || gameObject.scene.name!="SoloScene2") return;
            float ceiling = 4.2f;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                if (r.name.StartsWith("Ceiling panel ·") && r.bounds.Contains(new Vector3(0,r.bounds.center.y,-19)))
                    ceiling = r.bounds.min.y;
            HollowCreekSession.CarHeight=ceiling-.4f;
            StationPanels.CreateCar(HollowCreekSession.CarHeight,out barrier,out indicator,
                out leftPanel,out rightPanel,out travel);
            indicator.transform.parent.gameObject.SetActive(false);
        }

        void Awake() {
            player = GetComponent<SnowFirstPerson>();
            if (!TryGetComponent<SoloActorReflections>(out _)) gameObject.AddComponent<SoloActorReflections>();
            var companions = GameObject.Find("Companion Soldiers");
            if (companions) companions.SetActive(false);
        }
        void Update()
        {
            if(indicator){
                var at=transform.position;
                indicator.transform.parent.gameObject.SetActive(opened && at.z < -19.3f && at.z > -25.65f && Mathf.Abs(at.x)<1.8f);
            }
            if (interactionHint && interactionHint.Panel.IsOpen && !interactionHint.Panel.Paused){
                if(Input.GetKeyDown(KeyCode.Escape))interactionHint.Panel.Close();
                return;
            }
            if (!loading && interactionHint && Input.GetKeyDown(KeyCode.Escape))
                interactionHint.TogglePause(player);
            if (Time.timeScale == 0) return;
            if (elevatorInteractionPoint == null) { if (interactionHint != null) interactionHint.SetVisible(false); return; }
            var pos=transform.position;
            var delta = new Vector3(0,1,-19.07f) - pos;
            bool inRange = Mathf.Abs(delta.y) <= 2.5f && new Vector2(delta.x, delta.z).magnitude <= interactionRadius;
            if(opened){
                var panel=StationPanels.ButtonPosition;
                inRange=pos.z < -19.55f && pos.z > -25.5f && Mathf.Abs(pos.x)<1.85f &&
                    Vector2.Distance(new Vector2(pos.x,pos.z),new Vector2(panel.x,panel.z))<1.95f;
            }
            if (interactionHint != null) interactionHint.SetVisible(inRange && !loading,opened);
            if (loading || !inRange || !Input.GetKeyDown(KeyCode.E)) return;
            if(!opened)StartCoroutine(BoardElevator());
            else if(interactionHint)interactionHint.Panel.Floors(player, floor=>StartCoroutine(Depart(floor)));
        }
        IEnumerator BoardElevator()
        {
            int nextIndex = SoloSceneRoutes.BuildIndex(SoloSceneRoutes.ElevatorChapter);
            if (nextIndex < 0)
            {
                Debug.LogError("Missing solo scene: " + SoloSceneRoutes.ElevatorChapter, this);
                yield break;
            }
            loading = true; player.InputBlocked = true;

            if (interactionHint != null) interactionHint.SetVisible(false);
            if(leftPanel && rightPanel){
                var l=leftPanel.position;
                var r=rightPanel.position;
                for(float t=0;t<1.2f;t+=Time.deltaTime){
                    var offset=Vector3.right*Mathf.SmoothStep(0,travel,t/1.2f);
                    leftPanel.position=l-offset;
                    rightPanel.position=r+offset;
                    yield return null;
                }
                leftPanel.position=l-Vector3.right*travel;
                rightPanel.position=r+Vector3.right*travel;
                yield return new WaitForSeconds(.35f);
            }
            if(barrier)barrier.enabled=false;
            opened=true; loading=false; player.InputBlocked=false;
        }
        IEnumerator Depart(int floor){
            int nextIndex=SoloSceneRoutes.BuildIndex(SoloSceneRoutes.ElevatorChapter);
            loading=true; player.InputBlocked=true;
            if(indicator)indicator.text="B"+floor+" ▼";
            if(barrier)barrier.enabled=true;
            if(leftPanel && rightPanel){
                var l=leftPanel.position;
                var r=rightPanel.position;
                for(float t=0;t<1;t+=Time.deltaTime){
                    var offset=Vector3.right*Mathf.SmoothStep(0,travel,t);
                    leftPanel.position=l+offset;
                    rightPanel.position=r-offset;
                    yield return null;
                }
                leftPanel.position=l+Vector3.right*travel;
                rightPanel.position=r-Vector3.right*travel;
            }
            HollowCreekSession.BoardingPose=new Pose(transform.position,player.viewCamera.transform.rotation);
            HollowCreekSession.CarFloor=floor;
            if (transitionCinematic != null) yield return transitionCinematic.Play();
            HollowCreekSession.Enter(2);
            var operation = SceneManager.LoadSceneAsync(nextIndex);
            if (operation == null) { loading = false; player.InputBlocked = false; yield break; }
            while (!operation.isDone) yield return null;
        }
    }
}

