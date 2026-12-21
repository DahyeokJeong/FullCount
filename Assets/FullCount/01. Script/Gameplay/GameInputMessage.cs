using Mirror;

namespace FullCount {

public struct GameInputMessage : NetworkMessage
{
	public uint sequence;

	public uint play;

	public GameNetworkAction action;

	public int value;
}

}
