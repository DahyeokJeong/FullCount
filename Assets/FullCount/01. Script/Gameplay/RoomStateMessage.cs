using Mirror;

namespace FullCount {

public struct RoomStateMessage : NetworkMessage
{
	public int players;

	public int innings;

	public bool extraInnings;

	public bool hostAway;
    public bool hostRed,guestRed;

	public string hostName;

	public string guestName;
}

}
