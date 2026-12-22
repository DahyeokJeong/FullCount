using Mirror;

namespace FullCount {

// Version the Mirror message ID along with the new point budget and roster layout.
public struct RoomPlayerNameMessageV2 : NetworkMessage
{
    public string[] names;
	public string displayName;
    public byte uniform;
    public byte[] skills;
    public byte[] positions;
}

}
