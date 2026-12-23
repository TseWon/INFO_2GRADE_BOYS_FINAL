using UnityEngine;

namespace FacilityEscape
{
    public enum EscapeControl { ColorButton, DialClockwise, DialCounterclockwise, ConfirmLever }

    [DisallowMultipleComponent]
    public sealed class MultiEscapeInteractable : MonoBehaviour
    {
        [SerializeField] private MultiEscapeGame game;
        [SerializeField] private EscapeControl control;
        [SerializeField] private LockColor color;
        [SerializeField, Range(0, 4)] private int dialIndex;

        internal string ActionHint => control switch
        {
            EscapeControl.DialClockwise => "[E]  다이얼 오른쪽으로 돌리기",
            EscapeControl.DialCounterclockwise => "[E]  다이얼 왼쪽으로 돌리기",
            EscapeControl.ConfirmLever => "[E]  확인 레버 당기기",
            _ => "[E]  버튼 누르기"
        };

        internal void SetDial(int index) => dialIndex = index;
        internal void SetColor(LockColor value) => color = value;

        // 각 장치 또는 자식에 비 Trigger Collider를 추가하세요.
        public void Interact(MultiEscapePlayer player)
        {
            if (!isActiveAndEnabled || game == null || !game.IsOperator(player)) return;
            if (player.LocalInput && game.Rules.IsRunning)
            {
                var avatar=player.GetComponentInChildren<MultiEscapeAvatar>(true);
                var surface=GetComponentInChildren<Collider>();
                if(avatar && surface)
                {
                    var eye=player.ViewCamera.transform.position;
                    var ray=new Ray(eye,(surface.bounds.center-eye).normalized);
                    var action=control switch {
                        EscapeControl.DialClockwise=>HandAction.Right,
                        EscapeControl.DialCounterclockwise=>HandAction.Left,
                        EscapeControl.ConfirmLever=>HandAction.Pull,
                        _=>HandAction.Push
                    };
                    if(surface.Raycast(ray,out var hit,4f))avatar.Reach(hit.point,action);
                }
            }
            if (!game.HasAuthority)
            {
                if (player.LocalInput && game.Rules.IsRunning)
                    game.Lan.SendChairInput(control, (int)color, dialIndex);
                return;
            }
            switch (control)
            {
                case EscapeControl.ColorButton: game.PressColor(player, color); break;
                case EscapeControl.DialClockwise: game.RotateDial(player, dialIndex, 1); break;
                case EscapeControl.DialCounterclockwise: game.RotateDial(player, dialIndex, -1); break;
                case EscapeControl.ConfirmLever: game.PullLever(player); break;
            }
        }
    }
}
