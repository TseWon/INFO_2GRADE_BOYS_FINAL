using UnityEngine;
using UnityEngine.UIElements;

namespace HollowCreek
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class SoloScene2InteractionHint : MonoBehaviour
    {
        public StyleSheet stylesheet;
        HollowCreekHud hud;
        void Awake()
        {
            hud = gameObject.AddComponent<HollowCreekHud>();
            hud.AttachStyle(stylesheet);
            hud.SetMission("보안 구역을 지나 승강기에 탑승하세요");
            hud.SetPrompt("");
            hud.Subtitle("");
        }

        public void TogglePause(SnowFirstPerson player)
        {
            hud.externalPlayer = player;
            hud.Pause();
            player.InputBlocked = hud.Paused;
        }

        public HollowCreekHud Panel => hud;
        public void SetVisible(bool value,bool opened=false)
        {
            if (hud.IsOpen) return;
            hud.SetPrompt(value ? (opened?"E  층 버튼 누르기":"E  승강기 문 열기") : "");
            hud.SetMission(opened?"승강기 안의 층 버튼을 누르세요":value?"승강기 문 열기  [E]":"보안 구역을 지나 승강기를 찾으세요");
        }
    }
}
