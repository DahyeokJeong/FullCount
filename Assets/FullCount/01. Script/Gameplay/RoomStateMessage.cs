using Mirror;

namespace FullCount {

public struct RoomStateMessageV2 : NetworkMessage
{
    public string[] hostRoster;
	public int players;

	public int innings;

	public bool extraInnings;

	public bool hostAway;
    public byte hostUniform,guestUniform;

	public string hostName;

	public string guestName;
}

}
