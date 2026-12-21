using Mirror;
using UnityEngine;

namespace FullCount {

public struct GameFrameMessage : NetworkMessage
{
	public uint sequence;

	public uint play;

	public Vector3 ballPosition;

	public Quaternion ballRotation;

	public Quaternion batRotation;

	public Quaternion trapRotation;

	public byte phase;

	public bool contacted;

	public bool live;

	public bool settling;

	public bool settled;

	public bool prepared;

	public bool revealed;

	public bool charging;

	public bool timeout;

	public bool sweetSpotContact;

	public bool rollFastForward;

	public int pausesLeft;
	public float pauseRemaining;
	public bool pausePending;

	public bool matchPaused;

	public bool strongBatContact;

	public Vector3 batContactPoint;

	public int prediction;

	public int direction;

	public float charge;

	public float previewCharge;

	public float pitchReviewX;

	public bool hasPitchReviewLocation;

	public bool pitchReviewIsFork;

	public bool pitchReviewIsStrike;

	public byte pitchReviewTiming;

	public float pitchCourse;

	public float stamina;

	public float gaugeStamina;

	public bool slider;

	public bool forkLocked;

	public int pitchCountdown;

	public bool gaugeVisible;

	public bool ringVisible;

	public Vector3 ringPosition;

	public int arrivalLane;

	public string gaugeCaption;

	public bool mistake;

	public bool resultVisible;

	public bool rouletteVisible;

	public bool halfInningChangeVisible;

	public float resultLogoElapsed;

	public byte advancedRunnerBases, extraBases;

	public byte awayRunsOnPlay;

	public byte homeRunsOnPlay;

	public byte halfInningRunnerBases;

	public float rouletteAngle;

	public bool sacrificeFlyRoulette;

	public int result;

	public int capturedPocketNumber;

	public int inning;

	public int balls;

	public int strikes;

	public int outs;

	public int awayScore;

	public int homeScore;

	public int completedPlays;

	public int completedBatters;

	public bool resultFromFieldPocket;

	public int homeAtBats;

	public int awayAtBats;

	public int homePitchingOuts;

	public int awayPitchingOuts;

	public int homeCompletedBatters;

	public int awayCompletedBatters;

	public int awayHits;

	public int homeHits;

	public int[] inningRuns;

	public bool isTop;

	public bool first;

	public bool second;

	public bool third;

	public bool gameFinished;

	public bool endedByMercyRule;

	public int startingInning;

	public int finalInning;

	public int stateResult;

	public byte[] outfield;
    public byte[] plateSkills;
    public float reviewSpeed;
    public byte wheelMask, wheelStep;
}

}
