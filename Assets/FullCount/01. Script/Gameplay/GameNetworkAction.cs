namespace FullCount {

public enum GameNetworkAction : byte
{
	Predict,
	Ready,
	Swing,
	ChargeBegin,
	ChargeEnd,
	Curve,
	Fork,
	Reset,
	NewGame,
	ChargeCancel,
	Aim,
	PitchType,
	PauseRequest,
	PauseResume
}

}
