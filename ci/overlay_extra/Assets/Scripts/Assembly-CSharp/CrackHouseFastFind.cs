using CoulsonEngine.Game.Dialogue;
using UnityEngine;

// Cached wrapper around per-frame FindObjectOfType<T>() calls. Unity objects
// compare equal to null after their scene unloads, so cached references are
// re-resolved automatically. Misses are throttled to avoid scene rescans.
public static class CrackHouseFastFind
{
	private static PlayerStats playerStats;
	private static float nextPlayerStats;

	private static DialogueManager dialogue;
	private static float nextDialogue;

	private static PlayerScript player;
	private static float nextPlayer;

	private static PlayerMovementScript playerMovement;
	private static float nextPlayerMovement;

	private static GameControllerScript gameController;
	private static float nextGameController;

	private static ItemManager itemManager;
	private static float nextItemManager;

	private static PauseMenuScript pauseMenu;
	private static float nextPauseMenu;

	public static void Reset()
	{
		// Cached references either belong to the old scene or are destroyed
		// with it; a fresh scan after load is cheap and always correct.
		playerStats = null;
		dialogue = null;
		player = null;
		playerMovement = null;
		gameController = null;
		itemManager = null;
		pauseMenu = null;
		float now = Time.unscaledTime;
		nextPlayerStats = now;
		nextDialogue = now;
		nextPlayer = now;
		nextPlayerMovement = now;
		nextGameController = now;
		nextItemManager = now;
		nextPauseMenu = now;
	}

	public static PlayerStats CachedPlayerStats()
	{
		if (playerStats == null)
		{
			PlayerStats cur = PlayerStats.current;
			if (cur != null)
			{
				playerStats = cur;
			}
			else if (Time.unscaledTime >= nextPlayerStats)
			{
				playerStats = Object.FindObjectOfType<PlayerStats>();
				if (playerStats == null) nextPlayerStats = Time.unscaledTime + 0.5f;
			}
		}
		return playerStats;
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

	public static bool InDialogue()
	{
		DialogueManager d = Dialogue();
		return d != null && d.InDialogue;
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
		if (gameController == null)
		{
			GameControllerScript cur = GameControllerScript.current;
			if (cur != null)
			{
				gameController = cur;
			}
			else if (Time.unscaledTime >= nextGameController)
			{
				gameController = Object.FindObjectOfType<GameControllerScript>();
				if (gameController == null) nextGameController = Time.unscaledTime + 0.5f;
			}
		}
		return gameController;
	}

	public static ItemManager ItemManager()
	{
		GameControllerScript gc = CachedGameController();
		if (itemManager == null || (gc != null && gc.itemManager != null && itemManager != gc.itemManager))
		{
			if (gc != null && gc.itemManager != null)
			{
				itemManager = gc.itemManager;
			}
			else if (Time.unscaledTime >= nextItemManager)
			{
				itemManager = Object.FindObjectOfType<ItemManager>();
				if (itemManager == null) nextItemManager = Time.unscaledTime + 0.5f;
			}
		}
		return itemManager;
	}

	public static PauseMenuScript PauseMenu()
	{
		if (pauseMenu == null)
		{
			PauseMenuScript cur = PauseMenuScript.current;
			if (cur != null)
			{
				pauseMenu = cur;
			}
			else if (Time.unscaledTime >= nextPauseMenu)
			{
				pauseMenu = Object.FindObjectOfType<PauseMenuScript>();
				if (pauseMenu == null) nextPauseMenu = Time.unscaledTime + 0.5f;
			}
		}
		return pauseMenu;
	}
}
