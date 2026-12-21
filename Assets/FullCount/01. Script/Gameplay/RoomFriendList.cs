using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class RoomFriendList : MonoBehaviour
{
	[Serializable]
	private sealed class Row
	{
		public GameObject root;

		public Text playerName;

		public Graphic uniformStripe;

		public Button invite;
	}

	public readonly struct Friend
	{
		public readonly string Name;

		public readonly Color UniformColor;

		public readonly Action Invite;

		public Friend(string name, Color uniformColor, Action invite)
		{
			Name = name;
			UniformColor = uniformColor;
			Invite = invite;
		}
	}

	[SerializeField]
	private GameObject populatedList;

	[SerializeField]
	private Button addFriend;

	[SerializeField]
	private Row[] rows;

	private IReadOnlyList<Friend> friends = Array.Empty<Friend>();

	public event Action AddFriendRequested;

	private void Awake()
	{
		addFriend.onClick.AddListener(RequestAddFriend);
		for (int i = 0; i < rows.Length; i++)
		{
			int index = i;
			rows[i].invite.onClick.AddListener(delegate
			{
				Invite(index);
			});
		}
		Refresh();
	}

	public void SetFriends(IReadOnlyList<Friend> entries)
	{
		friends = entries ?? Array.Empty<Friend>();
		Refresh();
	}

	private void Refresh()
	{
		populatedList.SetActive(friends.Count > 0);
		addFriend.gameObject.SetActive(friends.Count == 0);
		for (int i = 0; i < rows.Length; i++)
		{
			Row row = rows[i];
			row.root.SetActive(i < friends.Count);
			if (i < friends.Count)
			{
				Friend friend = friends[i];
				row.playerName.text = friend.Name;
				row.uniformStripe.color = friend.UniformColor;
				row.invite.interactable = friend.Invite != null;
			}
		}
	}

	private void RequestAddFriend()
	{
		this.AddFriendRequested?.Invoke();
	}

	private void Invite(int index)
	{
		if (index < friends.Count)
		{
			friends[index].Invite?.Invoke();
		}
	}
}

}
