using UnityEngine;

namespace HollowCreek
{
    public static class HollowCreekSession
    {
        public static HollowCreekRules Rules { get; private set; } = new HollowCreekRules();
        internal static Pose? CorridorPose, BoardingPose;
        internal static float CarHeight=3.8f;
        internal static int CarFloor=1;
        public static int Scene { get; private set; } = 1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { BoardingPose = CorridorPose = null; CarHeight=3.8f; CarFloor=1; Rules = new HollowCreekRules(); Scene = 1; }
        public static void NewGame() { BoardingPose = CorridorPose = null; CarHeight=3.8f; CarFloor=1; Rules = new HollowCreekRules(); Scene = 1; }
        public static void Enter(int scene)
        {
            if (Scene == scene) return;
            Scene = scene;
            switch (scene)
            {
                case 1: NewGame(); break;
                case 2: Rules.stage = Stage.Lift; break;
                case 3:
                    if (Rules.route == Route.Undecided) Rules.route = Route.Upper;
                    Rules.stage = Stage.Search; Rules.puzzleSolved = false; break;
                case 4:
                    if (Rules.route == Route.Undecided) Rules.route = Route.Upper;
                    Rules.stage = Stage.Chase; break;
            }
        }
    }
}
