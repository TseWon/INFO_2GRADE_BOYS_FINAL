using System;
using UnityEngine;

namespace FacilityEscape.Editor
{
    public static class MultiEscapeCampaignChecks
    {
        static int count;
        static void Check(bool value, string name)
        { if (!value) throw new Exception("Campaign check failed: " + name); count++; }
        static MultiEscapeCampaignRules Search(int hearts = 3)
        { var r = new MultiEscapeCampaignRules(); r.Begin(hearts, hearts, new System.Random(19)); return r; }
        static void OpenDoor(MultiEscapeCampaignRules r)
        {
            for (int i=0;i<3;i++) { r.Act(EscapeRole.ParticipantB,i); for(int n=0;n<r.State.code[i];n++) r.Act(EscapeRole.HostA,3+i); }
            Check(r.Act(EscapeRole.HostA,6), "solved evidence door");
        }
        public static string Run()
        {
            count=0;
            var r=Search();
            Check(r.Remaining==180 && r.State.heartsA==3,"three minute room");
            Check(!r.Act(EscapeRole.ParticipantB,6),"uncollected clues reject door");
            r.Advance(120);Check(r.Remaining==60&&!r.Silent&&!r.Swarming,"warning threshold");
            r.Advance(12);Check(r.Silent,"breath stops before ambush");
            r.Advance(3);Check(r.Swarming&&!r.Silent,"ambush starts");
            Check(!r.Act(EscapeRole.ParticipantB,0),"no puzzle operation during swarm");
            r.Advance(4);Check(r.State.swarmHit&&r.State.heartsA==2&&r.State.heartsB==2,"single shared bruise");
            r.Advance(1);Check(r.State.heartsA==2,"damage not repeated");
            r.Advance(40);Check(r.State.chapter==EscapeChapter.Failed,"room timeout");
            Check(!r.Act(EscapeRole.HostA,3),"terminal input ignored");
            r=Search();r.Advance(150);Check(r.State.heartsA==2,"long frame still applies ambush once");
            r=Search(1);r.Advance(139);Check(r.Terminal,"last heart bruise fails team");
            r=Search();OpenDoor(r);
            Check(r.State.chapter==EscapeChapter.Chase&&r.Remaining==120,"chase start");
            Check(!r.Act(EscapeRole.HostA,7),"gate needs restored power");
            Check(!r.Act(EscapeRole.ParticipantB,13),"wrong relay role rejected");
            Check(r.Act(EscapeRole.HostA,13)&&r.Act(EscapeRole.ParticipantB,14),"both relays restored");
            Check(!r.Act(EscapeRole.ParticipantB,7),"B cannot hold A switch");
            Check(!r.Act(EscapeRole.HostA,8),"A cannot hold B switch");
            for(int tap=0;tap<5;tap++){
                r.Act(EscapeRole.HostA,7);r.Act(EscapeRole.ParticipantB,8);r.Advance(.06);
                r.Act(EscapeRole.ParticipantB,17);r.Advance(.39);
            }
            Check(!r.State.gateOpen && r.State.gateProgress==0,"tap and release cannot accumulate gate progress");
            r.Act(EscapeRole.HostA,7);r.Advance(.3);Check(!r.State.gateOpen&&r.State.gateProgress==0,"one player cannot open gate");
            for(int i=0;i<8;i++){r.Act(EscapeRole.HostA,7);r.Act(EscapeRole.ParticipantB,8);r.Advance(.25);}
            Check(r.State.gateOpen,"two distinct players open gate");
            Check(!r.Act(EscapeRole.ParticipantB,10),"cannot climb alone");
            r.Act(EscapeRole.ParticipantB,9);Check(!r.Act(EscapeRole.ParticipantB,10),"cannot boost self");
            r.Advance(.6);Check(!r.Act(EscapeRole.HostA,10),"released support expires");
            r.Act(EscapeRole.ParticipantB,9);Check(r.Act(EscapeRole.HostA,10)&&r.State.lifted==1,"partner boost");
            Check(!r.Act(EscapeRole.ParticipantB,11),"ground player cannot lower rope");
            Check(!r.Act(EscapeRole.ParticipantB,10),"second player needs rope");
            Check(!r.Act(EscapeRole.HostA,11),"climbing player cannot lower rope early");
            r.Advance(1.5);
            Check(r.Act(EscapeRole.HostA,11),"upper player lowers rope");
            Check(r.Act(EscapeRole.ParticipantB,10)&&r.State.lifted==3,"partner climbs rope");
            Check(r.State.ropeClimber==(int)EscapeRole.ParticipantB,"rope animation assigned to second climber");
            r.Act(EscapeRole.HostA,12);Check(!r.Terminal,"both players required at exit");
            Check(!r.Act(EscapeRole.ParticipantB,12),"climbing player cannot finish early");
            r.Advance(1.5);
            Check(!r.Act(EscapeRole.ParticipantB,12),"rope pull is still in progress");
            r.Advance(MultiEscapeWalk.RopeDuration-1.49);
            r.Act(EscapeRole.ParticipantB,12);Check(r.State.chapter==EscapeChapter.SafeRoom,"room");
            r.Advance(120);
            void Type(EscapeRole role,int start,string keys)
            {
                foreach(char digit in keys) Check(r.Act(role,start+digit-'0'),"valid room key");
            }
            var a=EscapeRole.HostA; var b=EscapeRole.ParticipantB;
            Check(r.Remaining==60 && !r.Act(b,36),"only five colors");
            Type(a,30,"1316"); Type(b,30,"12345");
            Check(r.State.mistakesA==1 && r.State.mistakesB==1 && r.State.openedCases==0,"wrong cases");
            Type(b,30,"42");r.Act(b,22);
            Type(a,30,"1664");
            Check(r.State.openedCases==1 && !r.Act(a,41) && r.State.inputB=="4","independent cases");
            Type(b,30,"3152");
            Check(r.State.openedCases==3 && !r.Act(b,31),"both notes");
            Check(r.State.FinalBoard && !r.Terminal,"both clue boards stay visible");
            for (int key=40;key<50;key++)
                Check(!r.Act(a,key) && !r.Act(b,key),"no digital exit entry");
            Check(!r.Act(a,22) && !r.Act(b,22),"board ignores delete");
            double frozen=r.State.roomTime;
            r.Advance(1000);
            Check(r.State.FinalBoard && r.State.roomTime==frozen && !r.Terminal,"physical lock has no countdown");
            var replica=new MultiEscapeCampaignRules();replica.Restore(JsonUtility.FromJson<CampaignState>(JsonUtility.ToJson(r.State)));
            Check(replica.State.ropeDown&&replica.State.lifted==3&&replica.State.FinalBoard,"wire snapshot preserves campaign");
            r=Search();OpenDoor(r);r.Act(EscapeRole.HostA,13);r.Act(EscapeRole.ParticipantB,14);r.Act(EscapeRole.HostA,7);r.Act(EscapeRole.ParticipantB,8);r.Advance(10);
            Check(!r.State.gateOpen,"long frame cannot invent held switches");
            r.Advance(120);Check(r.Terminal,"chase timeout");
            r=Search();OpenDoor(r);r.Advance(12,10);
            Check(r.State.killerDistance==0,"pursuit head start");
            Check(r.Act(EscapeRole.ParticipantB,15),"either role can distract");
            Check(!r.Act(EscapeRole.HostA,16),"cannot waste second lure during distraction");
            r.Advance(5,10);Check(Math.Abs(r.State.killerDistance-2.25)<.001,"five seconds of slowed pursuit");
            Check(!r.Act(EscapeRole.HostA,15),"lure is single use");
            r.Advance(20,10);Check(r.State.gateForced&&r.State.gateOpen&&r.State.killerDistance>10,"killer breaches closed gate and continues");
            var fine=Search();OpenDoor(fine);var coarse=Search();OpenDoor(coarse);
            for(int i=0;i<400;i++)fine.Advance(.1,20);
            coarse.Advance(40,20);
            Check(Math.Abs(fine.State.killerDistance-coarse.State.killerDistance)<.002&&fine.State.gateForced==coarse.State.gateForced,"frame partition preserves pursuit and breach");
            var wire=JsonUtility.FromJson<CampaignState>(JsonUtility.ToJson(r.State));
            Check(wire.distractions==1&&wire.gateForced&&wire.gateBreach==7,"new chase state survives replication");
            r.Begin(3,3,new System.Random(5));
            Check(r.State.distractions==0&&r.State.powerRelays==0&&r.State.gateBreach==0&&!r.State.gateForced,"restart clears chase devices");
            var chair=new MultiEscapeRules(new[]{LockColor.Red},new[]{DialSymbol.Circle,DialSymbol.Circle,DialSymbol.Circle},120,3,20,3,true);
            chair.StartRound();chair.Advance(20);Check(chair.HeartsA==3,"mistake mode has no periodic damage");
            for(int i=0;i<3;i++){chair.PressColor(EscapeRole.ParticipantB,1);if(i<2)chair.Advance(3);}
            Check(chair.HeartsA==0&&chair.HeartsB==0&&chair.Stage==EscapeStage.Failed,"three errors kill both");
            var copy=MultiEscapeRules.FromSnapshot(chair.Capture());Check(copy.Capture().mistakeDamage,"damage mode survives replication");
            return "PASS: "+count+" campaign checks; "+MultiEscapeChecks.Run();
        }
    }
}
