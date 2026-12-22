#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace FacilityEscape
{
    // Opt-in two-process integration probe. Omitted from release players.
    public sealed class MultiEscapeLanProbe : MonoBehaviour
    {
        public string output;
        private MultiEscapeLanSession lan;
        private MultiEscapeGame game;
        private MultiEscapeLocalSession ui;
        private MultiEscapePlayer a, b;
        private double nextWrite;
        private int lastCommand;
        private int heldCampaignAction = -1;
        private int voiceTestFrames;
        private uint voiceTestSequence;
        private double nextVoiceTest;
        private readonly short[] testTone = new short[MultiEscapeVoiceBuffer.FrameSamples];
        private readonly float[] voiceOutput = new float[512];
        [Serializable] public class Report
        {
            public long timestamp;
            public bool connected, host, aInput, bInput, timerVisible, aAvatar, bAvatar;
            public string status, clue;
            public string campaignFeedback;
            public bool aClimbing, bClimbing;
            public int command, shocks;
            public int voiceReceived, voiceSent;
            public bool voiceMuted, voiceRecording;
            public string voiceStatus;
            public bool blindfoldVisible, earDefendersVisible, grayscale, voiceSpeakerPlaying, canSendVoice, canReceiveVoice;
            public float voiceOutputPeak;
            public MultiEscapeSnapshot state;
            public Vector3 aPosition, bPosition;
            public Quaternion aRotation, bRotation;
        }
        [Serializable] public class Command
        {
            public int id;
            public int controlId;
            public string action, address;
            public Vector3 position;
            public Vector2 look;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (FindAnyObjectByType<MultiEscapeLanSession>() == null) return;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-escape-lan-probe")
                    new GameObject("LAN_Test_Probe").AddComponent<MultiEscapeLanProbe>().output = args[i + 1];
        }
        void Start()
        {
            lan = FindAnyObjectByType<MultiEscapeLanSession>(); game = FindAnyObjectByType<MultiEscapeGame>();
            ui = FindAnyObjectByType<MultiEscapeLocalSession>();
            var players = FindObjectsByType<MultiEscapePlayer>();
            a = players.Single(p => p.Role == EscapeRole.HostA); b = players.Single(p => p.Role == EscapeRole.ParticipantB);
        }
        void CampaignInput(int action)
        {
            if (lan.IsHost && game.Campaign != null) game.Campaign.Act(EscapeRole.HostA, action);
            else lan.SendCampaignAction(action);
        }
        void LateUpdate()
        {
            int catchup = 0;
            while (voiceTestFrames > 0 && Time.realtimeSinceStartupAsDouble >= nextVoiceTest && catchup++ < 4)
            {
                for (int i = 0; i < testTone.Length; i++)
                    testTone[i] = (short)(Math.Sin((voiceTestSequence * 320 + i) * Math.PI * 2 * 440 / 16000) * 4000);
                lan.SendVoice(voiceTestSequence++, testTone);
                voiceTestFrames--;
                nextVoiceTest += .02;
            }
            if (string.IsNullOrEmpty(output) || Time.realtimeSinceStartupAsDouble < nextWrite) return;
            nextWrite = Time.realtimeSinceStartupAsDouble + .1;
            if (heldCampaignAction >= 0 && lan.Connected) CampaignInput(heldCampaignAction);
            try
            {
                string commandPath = output + ".command.json";
                if (File.Exists(commandPath))
                {
                    var command = JsonUtility.FromJson<Command>(File.ReadAllText(commandPath));
                    if (command.id > lastCommand)
                    {
                        lastCommand = command.id;
                        var local = lan.LocalRole == EscapeRole.HostA ? a : b;
                        if (command.action == "look") local.Look(command.look);
                        if (command.action == "move" && game.Rules.Stage == EscapeStage.Escaped)
                        {
                            var motor = local.GetComponent<CharacterController>(); motor.enabled = false;
                            local.transform.position = command.position; motor.enabled = true;
                        }
                        if (command.action == "start") ui.StartRound();
                        if (command.action == "leave") lan.Leave();
                        if (command.action == "join") lan.Join(command.address);
                        if (command.action == "host") lan.Host();
                        if (command.action == "screenshot") ScreenCapture.CaptureScreenshot(output + ".png");
                        if (command.action == "voice-mute") lan.Voice.ToggleMute();
                        if (command.action == "voice-tone") { voiceTestFrames = 50; voiceTestSequence = 0; nextVoiceTest = Time.realtimeSinceStartupAsDouble; }
                        if (command.action == "campaign") CampaignInput(command.controlId);
                        if (command.action == "campaign-hold") heldCampaignAction = command.controlId;
                    }
                }
                var root = ui.GetComponent<UIDocument>().rootVisualElement;
                var voiceSpeaker = lan.GetComponentsInChildren<AudioSource>().FirstOrDefault(s => s.name == "Partner_Voice");
                float peak = 0;
                if (voiceSpeaker != null && voiceSpeaker.isPlaying)
                {
                    var playback = voiceSpeaker.GetComponent<MultiEscapeVoicePlayback>();
                    peak = playback != null ? playback.OutputPeak : 0;
                }
                var report = new Report {
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), connected = lan.Connected, host = lan.IsHost,
                    status = lan.Status, command = lastCommand, state = game.CaptureSnapshot(),
                    campaignFeedback = game.Campaign != null ? game.Campaign.Message : "",
                    aClimbing = a.GetComponent<MultiEscapeWalk>().IsClimbing,
                    bClimbing = b.GetComponent<MultiEscapeWalk>().IsClimbing,
                    aInput = a.LocalInput, bInput = b.LocalInput,
                    aPosition = a.transform.position, bPosition = b.transform.position,
                    aRotation = a.ViewCamera.transform.rotation, bRotation = b.ViewCamera.transform.rotation,
                    aAvatar = a.transform.Find("Avatar_ReplaceVisuals").gameObject.activeSelf,
                    bAvatar = b.transform.Find("Avatar_ReplaceVisuals").gameObject.activeSelf,
                    timerVisible = !root.Q("timerLabel").ClassListContains("hidden"),
                    shocks = FindAnyObjectByType<MultiEscapeFeedback>().ShockCount,
                    voiceReceived = lan.Voice.ReceivedPackets, voiceSent = lan.Voice.SentPackets,
                    voiceMuted = lan.Voice.Muted, voiceRecording = lan.Voice.IsRecording,
                    voiceStatus = lan.Voice.Status,
                    blindfoldVisible = b.transform.Find("Avatar_ReplaceVisuals/Head_LookPivot/Blindfold").gameObject.activeSelf,
                    earDefendersVisible = a.transform.Find("Avatar_ReplaceVisuals/Head_LookPivot/EarDefenders").gameObject.activeSelf,
                    grayscale = a.ViewCamera.GetComponent<MultiGrayscaleCamera>()?.enabled == true,
                    voiceSpeakerPlaying = voiceSpeaker != null && voiceSpeaker.isPlaying,
                    voiceOutputPeak = peak, canSendVoice = lan.CanSendVoice, canReceiveVoice = lan.CanReceiveVoice,
                    clue = FindAnyObjectByType<MultiEscapeClueBoard>().GetComponent<TextMesh>().text
                };
                File.WriteAllText(output, JsonUtility.ToJson(report));
            }
            catch (IOException) { /* The test runner may be replacing its command file. Retry next tick. */ }
        }
    }
}
#endif
