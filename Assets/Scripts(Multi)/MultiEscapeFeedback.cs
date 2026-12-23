using UnityEngine;

namespace FacilityEscape
{
    public sealed class MultiEscapeFeedback : MonoBehaviour
    {
        [SerializeField] private MultiEscapeGame game;
        [SerializeField] private Transform exitDoor;
        private float dropTime;
        [SerializeField] private Transform leverHandle;
        [SerializeField] private Light[] chairShockLights = new Light[0];
        private Vector3 closedDoor;
        private Quaternion leverRest;
        private double flashUntil;
        private bool escaped;
        public int ShockCount { get; private set; }

        private void Awake()
        {
            if (exitDoor != null) closedDoor = exitDoor.localPosition;
            if (leverHandle != null) leverRest = leverHandle.localRotation;
        }
        private void OnEnable()
        {
            if (game == null) return;
            game.onRoundStarted.AddListener(ResetFeedback);
            game.onElectricShock.AddListener(Shock);
            game.onEscaped.AddListener(Escape);
        }
        private void OnDisable()
        {
            if (game != null)
            {
                game.onRoundStarted.RemoveListener(ResetFeedback);
                game.onElectricShock.RemoveListener(Shock);
                game.onEscaped.RemoveListener(Escape);
            }
            foreach (var light in chairShockLights) if (light != null) light.enabled = false;
        }
        private void ResetFeedback()
        {
            escaped = false;
            dropTime = 0;
            ShockCount = 0;
            flashUntil = 0;
            if (exitDoor != null) exitDoor.localPosition = closedDoor;
            if (leverHandle != null) leverHandle.localRotation = leverRest;
        }
        private void Shock() { ShockCount++; flashUntil = Time.realtimeSinceStartupAsDouble + 0.4; }
        private void Escape()
        {
            escaped = true;
            if (leverHandle != null) leverHandle.localRotation = leverRest * Quaternion.Euler(40, 0, 0);
        }
        private void Update()
        {
            if (exitDoor != null)
            {
                bool landing=escaped && dropTime<1;
                dropTime = escaped ? Mathf.Min(1,dropTime+Time.unscaledDeltaTime/.46f) : 0;
                exitDoor.localPosition = closedDoor + Vector3.down * (3.25f*dropTime*dropTime);
                if(landing && dropTime>=1 && game.Campaign)
                    game.Campaign.GetComponent<MultiEscapeAtmosphere>()?.GrilleImpact(exitDoor.position+Vector3.up*2);
            }
            foreach (var light in chairShockLights)
                if (light != null) light.enabled = Time.realtimeSinceStartupAsDouble < flashUntil;
        }
    }
}
