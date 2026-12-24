using CoulsonEngine.Game.Dialogue;
using UnityEngine;

// Cached wrapper around the FindObjectOfType<T>() calls that the original
// scripts execute every frame. Unity objects compare equal to null once their
// scene is unloaded, so a cached reference is re-resolved automatically after
// a scene change. Misses are throttled to avoid rescanning every frame when a
// scene genuinely has no such object.
public static class CrackHouseFastFind
{
	private static PlayerStats playerStats;
	private static float nextPlayerStats;

	private static ObjectasksScreen objectasks;
	private static float nextObjectasks;

	private static DialogueManager dialogue;
	private static float nextDialogue;

	private static NeilScript neil;
	private static float nextNeil;

	private static PlayerScript player;
	private static float nextPlayer;

	private static PlayerMovementScript playerMovement;
	private static float nextPlayerMovement;

	private static GameControllerScript gameController;
	private static float nextGameController;

	public static PlayerStats PlayerStats()
	{
		if (playerStats == null && Time.unscaledTime >= nextPlayerStats)
		{
			playerStats = Object.FindObjectOfType<PlayerStats>();
			if (playerStats == null) nextPlayerStats = Time.unscaledTime + 0.5f;
		}
		return playerStats;
	}

	public static ObjectasksScreen Objectasks()
	{
		if (objectasks == null && Time.unscaledTime >= nextObjectasks)
		{
			objectasks = Object.FindObjectOfType<ObjectasksScreen>();
			if (objectasks == null) nextObjectasks = Time.unscaledTime + 0.5f;
		}
		return objectasks;
	}

	public static DialogueManager Dialogue()
	{
		if (dialogue == null && Time.unscaledTime >= nextDialogue)
		{
			dialogue = Object.FindObjectOfType<DialogueManager>();
			if (dialogue == null) nextDialogue = Time.unscaledTime + 0.5f;
		}
		return dialogue;
	}

	public static NeilScript Neil()
	{
		if (neil == null && Time.unscaledTime >= nextNeil)
		{
			neil = Object.FindObjectOfType<NeilScript>();
			if (neil == null) nextNeil = Time.unscaledTime + 0.5f;
		}
		return neil;
	}

	public static bool InDialogue()
	{
		DialogueManager d = Dialogue();
		return d != null && d.InDialogue;
	}

	public static bool InObjectasksMenu()
	{
		ObjectasksScreen o = Objectasks();
		return o != null && o.inmenu;
	}

	public static PlayerScript Player()
	{
		if (player == null && Time.unscaledTime >= nextPlayer)
		{
			player = Object.FindObjectOfType<PlayerScript>();
			if (player == null) nextPlayer = Time.unscaledTime + 0.5f;
		}
		return player;
	}

	public static PlayerMovementScript PlayerMovement()
	{
		if (playerMovement == null && Time.unscaledTime >= nextPlayerMovement)
		{
			playerMovement = Object.FindObjectOfType<PlayerMovementScript>();
			if (playerMovement == null) nextPlayerMovement = Time.unscaledTime + 0.5f;
		}
		return playerMovement;
	}

	public static GameControllerScript CachedGameController()
	{
		if (gameController == null && Time.unscaledTime >= nextGameController)
		{
			gameController = Object.FindObjectOfType<GameControllerScript>();
			if (gameController == null) nextGameController = Time.unscaledTime + 0.5f;
		}
		return gameController;
	}

	public static void Reset()
	{
		playerStats = null;
		nextPlayerStats = 0f;
		objectasks = null;
		nextObjectasks = 0f;
		dialogue = null;
		nextDialogue = 0f;
		neil = null;
		nextNeil = 0f;
		player = null;
		nextPlayer = 0f;
		playerMovement = null;
		nextPlayerMovement = 0f;
		gameController = null;
		nextGameController = 0f;
	}
}
