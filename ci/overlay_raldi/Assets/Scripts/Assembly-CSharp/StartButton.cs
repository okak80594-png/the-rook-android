using UnityEngine;

public class StartButton : MonoBehaviour
{
	public enum Mode
	{
		Story = 0,
		Endless = 1,
		Reflex = 2,
		BSODA = 3,
		Items = 4,
		Baldcloner = 5,
		SpeedShift = 6,
		Deaf = 7,
		Pacman = 8,
		Pizza = 9,
		Oppo = 10
	}

	public Mode currentMode;

	public void StartGame()
	{
		string id = "story";
		string display = "Story";
		switch (currentMode)
		{
		case Mode.Story:
			id = "story"; display = "Story"; break;
		case Mode.Endless:
			id = "endless"; display = "Endless"; break;
		case Mode.Reflex:
			id = "reflex"; display = "Think...Fast!"; break;
		case Mode.BSODA:
			id = "bsoda"; display = "The BSODA Challenge"; break;
		case Mode.Items:
			id = "noitems"; display = "No Items?"; break;
		case Mode.Baldcloner:
			id = "baldcloner"; display = "Baldcloner"; break;
		case Mode.SpeedShift:
			id = "speedshift"; display = "Drunk As Fuck"; break;
		case Mode.Deaf:
			id = "deaf"; display = "Deafened"; break;
		case Mode.Pacman:
			id = "pacman"; display = "Pac-Man's Takeover"; break;
		case Mode.Pizza:
			id = "pizza"; display = "Pizza Madness!"; break;
		case Mode.Oppo:
			id = "oppo"; display = "Holy Shit!"; break;
		}
		PlayerPrefs.SetString("ModeShit", display);
		PlayerPrefs.SetString("CurrentMode", id);
		PlayerPrefs.Save();
	}
}
