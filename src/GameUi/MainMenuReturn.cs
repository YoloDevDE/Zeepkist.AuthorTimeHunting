using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZeepkistClient;

namespace AuthorTimeHunting.GameUi;

/// <summary>The way out of an online lobby to the game's main menu, past the room list the game stops at.</summary>
public static class MainMenuReturn
{
	private const string _roomList = "Online Lobby";

	/// <summary>How long the room list may take to load. After that the player stays where the game took them.</summary>
	private const float _timeoutSeconds = 15f;

	public static void Go()
	{
		Plugin.Instance.StartCoroutine(Leave());
	}

	/// <summary>The game loads the room list once the lobby is left, and its own Back button leads on from there.</summary>
	private static IEnumerator Leave()
	{
		float deadline = Time.unscaledTime + _timeoutSeconds;

		ZeepkistNetwork.Disconnect("ATH Main Menu");

		while (SceneManager.GetActiveScene().name != _roomList)
		{
			if (Time.unscaledTime > deadline)
			{
				yield break;
			}

			yield return null;
		}

		yield return null;

		LobbyManager rooms = Object.FindObjectOfType<LobbyManager>();

		if (rooms == null)
		{
			yield break;
		}

		rooms.BackToMainMenu();
	}
}
