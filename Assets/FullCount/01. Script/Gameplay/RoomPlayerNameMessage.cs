using Mirror;

namespace FullCount {

public struct RoomPlayerNameMessage : NetworkMessage
{
	public string displayName;
    public bool red;
    public byte[] skills;
    public byte[] positions;
}

}
