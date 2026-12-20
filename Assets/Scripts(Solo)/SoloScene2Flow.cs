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
        void Start()
        {
            if (!elevatorInteractionPoint || gameObject.scene.name!="SoloScene2") return;
            var doors=ReviewedProps.Create("Door",null);
            if (!doors) return;
            indicator=StationPanels.Lift();
            doors.transform.SetPositionAndRotation(new Vector3(0,1.54f,-19.07f),Quaternion.Euler(0,180,0));
            doors.transform.localScale=Vector3.one*3.1f;
            foreach(var panel in doors.GetComponentsInChildren<MeshRenderer>()){
                if(panel.name=="Frame") continue;
                if(panel.bounds.center.x<0)leftPanel=panel.transform;
                else rightPanel=panel.transform;
            }
        }

        void Awake() {
            player = GetComponent<SnowFirstPerson>();
            var companions = GameObject.Find("Companion Soldiers");
            if (companions) companions.SetActive(false);
        }
        void Update()
        {
            if (elevatorInteractionPoint == null) { if (interactionHint != null) interactionHint.SetVisible(false); return; }
            var delta = elevatorInteractionPoint.position - transform.position;
            bool inRange = Mathf.Abs(delta.y) <= 2.5f && new Vector2(delta.x, delta.z).magnitude <= interactionRadius;
            if (interactionHint != null) interactionHint.SetVisible(inRange && !loading);
            if (loading || !inRange || !Input.GetKeyDown(KeyCode.E)) return;
            StartCoroutine(BoardElevator());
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
            if(indicator) indicator.text="1   ▼";
            if (interactionHint != null) interactionHint.SetVisible(false);
            if(leftPanel && rightPanel){
                var l=leftPanel.position;
                var r=rightPanel.position;
                for(float t=0;t<1.2f;t+=Time.deltaTime){
                    var offset=Vector3.right*Mathf.SmoothStep(0,1.21f,t/1.2f);
                    leftPanel.position=l-offset;
                    rightPanel.position=r+offset;
                    yield return null;
                }
                leftPanel.position=l-Vector3.right*1.21f;
                rightPanel.position=r+Vector3.right*1.21f;
                yield return new WaitForSeconds(.35f);
            }
            if (transitionCinematic != null) yield return transitionCinematic.Play();
            HollowCreekSession.Enter(2);
            HollowCreekSession.Save();
            var operation = SceneManager.LoadSceneAsync(nextIndex);
            if (operation == null) { loading = false; player.InputBlocked = false; yield break; }
            while (!operation.isDone) yield return null;
        }
    }
}
