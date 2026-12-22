using Mirror;
using UnityEngine;

namespace FullCount
{
    // This project ships Mirror as a precompiled DLL without the assembly weaver.
    // Keep field order identical on both ends. Change the room protocol on incompatible edits.
    internal static class MatchMessageCodecs
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void Register()
        {
            Writer<RoomPlayerNameMessageV2>.write = (w, m) =>
            {
                WriteNames(w, m.names);
                w.WriteString(m.displayName);
                w.WriteByte(m.uniform);
                w.WriteBytesAndSize(m.skills);
                w.WriteBytesAndSize(m.positions);
            };
            Reader<RoomPlayerNameMessageV2>.read = r => new RoomPlayerNameMessageV2
            {
                names = ReadNames(r),
                displayName = r.ReadString(),
                uniform = r.ReadByte(),
                skills = r.ReadBytesAndSize(),
                positions = r.ReadBytesAndSize(),
            };
            Writer<RoomStateMessageV2>.write = (w, m) =>
            {
                WriteNames(w, m.hostRoster);
                w.WriteInt(m.players);
                w.WriteInt(m.innings);
                w.WriteBool(m.extraInnings);
                w.WriteBool(m.hostAway);
                w.WriteByte(m.hostUniform);
                w.WriteByte(m.guestUniform);
                w.WriteString(m.hostName);
                w.WriteString(m.guestName);
            };
            Reader<RoomStateMessageV2>.read = r => new RoomStateMessageV2
            {
                hostRoster = ReadNames(r),
                players = r.ReadInt(),
                innings = r.ReadInt(),
                extraInnings = r.ReadBool(),
                hostAway = r.ReadBool(),
                hostUniform = r.ReadByte(),
                guestUniform = r.ReadByte(),
                hostName = r.ReadString(),
                guestName = r.ReadString(),
            };
            Writer<GameInputMessage>.write = (w, m) =>
            {
                w.WriteUInt(m.sequence);
                w.WriteUInt(m.play);
                w.WriteByte((byte)m.action);
                w.WriteInt(m.value);
            };
            Reader<GameInputMessage>.read = r => new GameInputMessage
            {
                sequence = r.ReadUInt(),
                play = r.ReadUInt(),
                action = (GameNetworkAction)r.ReadByte(),
                value = r.ReadInt(),
            };
            Writer<GameFrameMessage>.write = (w, m) =>
            {
                w.WriteUInt(m.sequence);
                w.WriteUInt(m.play);
                w.WriteVector3(m.ballPosition);
                w.WriteQuaternion(m.ballRotation);
                w.WriteQuaternion(m.batRotation);
                w.WriteQuaternion(m.trapRotation);
                w.WriteByte(m.phase);
                w.WriteBool(m.contacted);
                w.WriteBool(m.live);
                w.WriteBool(m.settling);
                w.WriteBool(m.settled);
                w.WriteBool(m.prepared);
                w.WriteBool(m.revealed);
                w.WriteBool(m.charging);
                w.WriteBool(m.timeout);
                w.WriteBool(m.sweetSpotContact);
                w.WriteBool(m.rollFastForward);
                w.WriteInt(m.pausesLeft);
                w.WriteFloat(m.pauseRemaining);
                w.WriteBool(m.pausePending);
                w.WriteBool(m.matchPaused);
                w.WriteBool(m.strongBatContact);
                w.WriteVector3(m.batContactPoint);
                w.WriteInt(m.prediction);
                w.WriteInt(m.direction);
                w.WriteFloat(m.charge);
                w.WriteFloat(m.previewCharge);
                w.WriteFloat(m.pitchReviewX);
                w.WriteBool(m.hasPitchReviewLocation);
                w.WriteBool(m.pitchReviewIsFork);
                w.WriteBool(m.pitchReviewIsStrike);
                w.WriteByte(m.pitchReviewTiming);
                w.WriteFloat(m.pitchCourse);
                w.WriteFloat(m.stamina);
                w.WriteFloat(m.gaugeStamina);
                w.WriteBool(m.slider);
                w.WriteBool(m.forkLocked);
                w.WriteInt(m.pitchCountdown);
                w.WriteBool(m.gaugeVisible);
                w.WriteBool(m.ringVisible);
                w.WriteVector3(m.ringPosition);
                w.WriteInt(m.arrivalLane);
                w.WriteString(m.gaugeCaption);
                w.WriteBool(m.mistake);
                w.WriteBool(m.resultVisible);
                w.WriteBool(m.rouletteVisible);
                w.WriteBool(m.halfInningChangeVisible);
                w.WriteFloat(m.resultLogoElapsed);
                w.WriteByte(m.advancedRunnerBases);
                w.WriteByte(m.extraBases);
                w.WriteByte(m.awayRunsOnPlay);
                w.WriteByte(m.homeRunsOnPlay);
                w.WriteByte(m.halfInningRunnerBases);
                w.WriteFloat(m.rouletteAngle);
                w.WriteBool(m.sacrificeFlyRoulette);
                w.WriteInt(m.result);
                w.WriteInt(m.capturedPocketNumber);
                w.WriteInt(m.inning);
                w.WriteInt(m.balls);
                w.WriteInt(m.strikes);
                w.WriteInt(m.outs);
                w.WriteInt(m.awayScore);
                w.WriteInt(m.homeScore);
                w.WriteInt(m.completedPlays);
                w.WriteInt(m.completedBatters);
                w.WriteBool(m.resultFromFieldPocket);
                w.WriteInt(m.homeAtBats);
                w.WriteInt(m.awayAtBats);
                w.WriteInt(m.homePitchingOuts);
                w.WriteInt(m.awayPitchingOuts);
                w.WriteInt(m.homeCompletedBatters);
                w.WriteInt(m.awayCompletedBatters);
                w.WriteInt(m.awayHits);
                w.WriteInt(m.homeHits);
                WriteInts(w, m.inningRuns);
                w.WriteBool(m.isTop);
                w.WriteBool(m.first);
                w.WriteBool(m.second);
                w.WriteBool(m.third);
                w.WriteBool(m.gameFinished);
                w.WriteBool(m.endedByMercyRule);
                w.WriteInt(m.startingInning);
                w.WriteInt(m.finalInning);
                w.WriteInt(m.stateResult);
                w.WriteBytesAndSize(m.outfield);
                w.WriteBytesAndSize(m.plateSkills);
                w.WriteFloat(m.reviewSpeed);
                w.WriteByte(m.wheelMask);
                w.WriteByte(m.wheelStep);
            };
            Reader<GameFrameMessage>.read = r => new GameFrameMessage
            {
                sequence = r.ReadUInt(),
                play = r.ReadUInt(),
                ballPosition = r.ReadVector3(),
                ballRotation = r.ReadQuaternion(),
                batRotation = r.ReadQuaternion(),
                trapRotation = r.ReadQuaternion(),
                phase = r.ReadByte(),
                contacted = r.ReadBool(),
                live = r.ReadBool(),
                settling = r.ReadBool(),
                settled = r.ReadBool(),
                prepared = r.ReadBool(),
                revealed = r.ReadBool(),
                charging = r.ReadBool(),
                timeout = r.ReadBool(),
                sweetSpotContact = r.ReadBool(),
                rollFastForward = r.ReadBool(),
                pausesLeft = r.ReadInt(),
                pauseRemaining = r.ReadFloat(),
                pausePending = r.ReadBool(),
                matchPaused = r.ReadBool(),
                strongBatContact = r.ReadBool(),
                batContactPoint = r.ReadVector3(),
                prediction = r.ReadInt(),
                direction = r.ReadInt(),
                charge = r.ReadFloat(),
                previewCharge = r.ReadFloat(),
                pitchReviewX = r.ReadFloat(),
                hasPitchReviewLocation = r.ReadBool(),
                pitchReviewIsFork = r.ReadBool(),
                pitchReviewIsStrike = r.ReadBool(),
                pitchReviewTiming = r.ReadByte(),
                pitchCourse = r.ReadFloat(),
                stamina = r.ReadFloat(),
                gaugeStamina = r.ReadFloat(),
                slider = r.ReadBool(),
                forkLocked = r.ReadBool(),
                pitchCountdown = r.ReadInt(),
                gaugeVisible = r.ReadBool(),
                ringVisible = r.ReadBool(),
                ringPosition = r.ReadVector3(),
                arrivalLane = r.ReadInt(),
                gaugeCaption = r.ReadString(),
                mistake = r.ReadBool(),
                resultVisible = r.ReadBool(),
                rouletteVisible = r.ReadBool(),
                halfInningChangeVisible = r.ReadBool(),
                resultLogoElapsed = r.ReadFloat(),
                advancedRunnerBases = r.ReadByte(),
                extraBases = r.ReadByte(),
                awayRunsOnPlay = r.ReadByte(),
                homeRunsOnPlay = r.ReadByte(),
                halfInningRunnerBases = r.ReadByte(),
                rouletteAngle = r.ReadFloat(),
                sacrificeFlyRoulette = r.ReadBool(),
                result = r.ReadInt(),
                capturedPocketNumber = r.ReadInt(),
                inning = r.ReadInt(),
                balls = r.ReadInt(),
                strikes = r.ReadInt(),
                outs = r.ReadInt(),
                awayScore = r.ReadInt(),
                homeScore = r.ReadInt(),
                completedPlays = r.ReadInt(),
                completedBatters = r.ReadInt(),
                resultFromFieldPocket = r.ReadBool(),
                homeAtBats = r.ReadInt(),
                awayAtBats = r.ReadInt(),
                homePitchingOuts = r.ReadInt(),
                awayPitchingOuts = r.ReadInt(),
                homeCompletedBatters = r.ReadInt(),
                awayCompletedBatters = r.ReadInt(),
                awayHits = r.ReadInt(),
                homeHits = r.ReadInt(),
                inningRuns = ReadInts(r),
                isTop = r.ReadBool(),
                first = r.ReadBool(),
                second = r.ReadBool(),
                third = r.ReadBool(),
                gameFinished = r.ReadBool(),
                endedByMercyRule = r.ReadBool(),
                startingInning = r.ReadInt(),
                finalInning = r.ReadInt(),
                stateResult = r.ReadInt(),
                outfield = r.ReadBytesAndSize(),
                plateSkills = r.ReadBytesAndSize(),
                reviewSpeed = r.ReadFloat(),
                wheelMask = r.ReadByte(),
                wheelStep = r.ReadByte(),
            };
        }

        private static void WriteNames(NetworkWriter w, string[] names)
        {
            w.WriteBool(names != null);
            if (names == null) return;
            if (names.Length != 10) throw new System.IO.InvalidDataException("Invalid lineup");
            foreach (var name in names) w.WriteString(name);
        }

        private static string[] ReadNames(NetworkReader r)
        {
            if (!r.ReadBool()) return null;
            var names = new string[10];
            for (int i=0; i<names.Length; i++) names[i] = r.ReadString();
            return names;
        }

        private static void WriteInts(NetworkWriter w, int[] values)
        {
            w.WriteInt(values?.Length ?? -1);
            if (values != null) foreach (int value in values) w.WriteInt(value);
        }

        private static int[] ReadInts(NetworkReader r)
        {
            int count = r.ReadInt();
            if (count == -1) return null;
            if (count < 0 || count > r.Remaining / sizeof(int))
                throw new System.IO.InvalidDataException("Invalid inning count");
            var values = new int[count];
            for (int i=0; i<count; i++) values[i] = r.ReadInt();
            return values;
        }
    }
}
