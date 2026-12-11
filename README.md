# DON'T STARE!

<p align="center">
  <strong>A First-Person Survival Horror Experience</strong>
  <br>
  Explore the darkness. Manage your resources. Avoid what is watching you.
</p>

---

## About the Game

**DON'T STARE!** is a first-person survival-horror maze game developed using **Unity 6 and C#**.

Set inside an abandoned industrial facility, players must explore dark corridors, navigate unfamiliar environments, collect objectives, and survive encounters with hostile creatures.

The game focuses on exploration, stealth, resource management, and psychological horror. Players are given tools to help them understand their surroundings, but using those tools may introduce additional risks.

Inspired by the atmosphere of retro survival-horror games, DON'T STARE! combines PSX-inspired low-poly visuals with a 1990s VHS found-footage aesthetic.

## Game Features

### Exploration and Survival
- First-person exploration through an abandoned industrial maze.
- Dark corridors, storage areas, machinery rooms, and interconnected spaces.
- Environmental exploration and objective collection.
- Survival-focused gameplay with limited resources.

### Player Mechanics
- First-person movement and mouse look.
- Walking, sprinting, and crouching.
- Flashlight with limited battery.
- Interactive objects and environmental elements.
- Resource management and stealth-oriented movement.

### Radar Navigation
- Radar replaces the traditional map system.
- Activated using **Q**.
- Expands into a fullscreen circular interface.
- Displays only a limited surrounding area.
- Information fades toward the outer edge of the radar.
- Designed to provide useful information without revealing the entire maze.

### Emergency Flash
- Activated using **E**.
- Produces a powerful burst of light.
- Has limited charges.
- Helps illuminate nearby surroundings.
- May alert nearby monsters to the approximate location of the flash.

### Monster AI
Hostile creatures use detection and behavior systems to create unpredictable encounters.

Depending on their individual capabilities, monsters may:
- Detect the player through vision.
- Hear movement and environmental sounds.
- Investigate suspicious noises.
- Search previously detected locations.
- Pursue the player.
- Return to previous behaviors when appropriate.

The player must understand monster behavior and make careful decisions to survive.

### Night Vision Camera
The camcorder-inspired night-vision system is designed to:
- Reveal dark environments through green monochrome imaging.
- Amplify visibility in low-light areas.
- Provide a retro recording-camera presentation.
- Introduce electronic noise and visual interference.
- Encourage careful battery management.

### Retro Visual Presentation
- PSX-inspired low-poly graphics.
- 1990s VHS found-footage atmosphere.
- Camcorder recording HUD.
- Analog scanlines and vignette.
- Pixelated static and screen interference.
- Green night-vision effects.
- Dark industrial environments and atmospheric lighting.

### Audio and Atmosphere
- Industrial environmental ambience.
- Player footsteps and movement sounds.
- Spatial monster audio.
- Electronic interference and radar sounds.
- Atmospheric sound effects designed to increase tension.

## Gameplay Loop

1. **Enter the Maze** – Begin exploring the abandoned industrial facility.
2. **Explore and Navigate** – Use the radar to understand nearby areas.
3. **Find Objectives** – Search for required items and progression objectives.
4. **Avoid Threats** – Use stealth, environmental awareness, and sound management.
5. **Manage Equipment** – Conserve flashlight battery and emergency flash charges.
6. **Survive** – Complete the required objectives or face the consequences of being caught.

## Controls

| Key / Input | Action |
|---|---|
| W / A / S / D | Player movement |
| Mouse | Look around |
| Q | Open / close radar |
| E | Emergency flash |
| Shift | Sprint |
| Ctrl | Crouch |
| Mouse interaction | Interact with objects, where supported |

*Night-vision activation and other configurable controls should be checked in the current game build.*

## Technology Stack

| Technology | Purpose |
|---|---|
| Unity 6 | Game engine |
| C# | Gameplay programming |
| Universal Render Pipeline (URP) | Rendering |
| Unity New Input System | Player input |
| TextMeshPro | UI text |
| FREEPSXUI | Retro user interface assets |
| LESED Analog Horror Screen FX | VHS and camcorder effects |
| VNTG | Visual and analog effects |

## Art Direction

DON'T STARE! uses a combination of retro graphics and analog horror presentation.

**Visual identity:**
- Low-poly PSX-inspired environments.
- Muted industrial colors.
- Dark and claustrophobic spaces.
- VHS recording aesthetics.
- Pixelated analog interference.
- Camcorder-inspired interface elements.

The goal is to create the feeling of exploring a dangerous abandoned facility through an old recording camera.

## System Requirements

The intended release target is:

- **Platform:** Windows PC (64-bit)
- **Game Engine:** Unity 6
- **Rendering Pipeline:** Universal Render Pipeline
- **Reference Resolution:** 1920 × 1080
- **Input:** Keyboard and Mouse

Actual minimum and recommended hardware requirements will be documented after performance testing.

## Installation and Setup

### Option 1: Play the Windows Build

1. Download or clone the repository.
2. Locate the available Windows build.
3. Extract the game files if they are compressed.
4. Run the game's executable.
5. Follow the on-screen instructions.

A standalone Windows build must be provided before the game can be played without Unity.

### Option 2: Open the Unity Project

**Requirements:**
- Unity Hub.
- Unity 6 compatible Editor.
- Windows development environment.
- Git.

**Steps:**

1. Clone the repository:

   ```bash
   git clone YOUR_REPOSITORY_URL
   ```

2. Open Unity Hub.
3. Select **Add Project from Disk**.
4. Browse to the cloned project directory.
5. Open the project using its compatible Unity 6 Editor version.
6. Wait for Unity to import the assets and packages.
7. Open the project's main scene.
8. Press Play to run the game.

*Replace `YOUR_REPOSITORY_URL` with the actual GitHub repository URL.*

## Project Structure

The following is a suggested organization. Refer to the actual Unity project for the current folder and scene names.

```text
DONT-STARE/
│
├── Assets/
│   ├── Animations/
│   ├── Audio/
│   ├── Materials/
│   ├── Models/
│   ├── Prefabs/
│   ├── Scenes/
│   ├── Scripts/
│   ├── Settings/
│   ├── Textures/
│   └── UI/
│
├── Packages/
├── ProjectSettings/
│
├── README.md
└── .gitignore
```

## Development Status

DON'T STARE! is an ongoing game development project.

The project direction includes:

- First-person survival-horror gameplay.
- Industrial maze exploration.
- Player movement and interaction.
- Flashlight and resource management.
- Radar navigation.
- Emergency flash mechanic.
- Monster detection and AI.
- VHS and PSX-inspired visual presentation.
- Night-vision camera system.
- Windows standalone deployment.

**Note:** This list describes the project's intended systems and development scope. It does not certify that every feature is complete or fully tested. Refer to the current build for verified functionality.

## Release Goals

Before release, the project aims to:

- Complete and test the full player journey.
- Resolve compilation errors and critical bugs.
- Verify interactions between gameplay systems.
- Test monster AI and detection behavior.
- Check UI scaling and visual readability.
- Optimize performance.
- Verify audio and visual effects.
- Generate a Windows 64-bit standalone build.
- Test the executable independently of the Unity Editor.

## Credits and Asset Acknowledgments

Third-party assets and resources used in the project should be credited according to their respective licenses and attribution requirements.

Relevant asset packs include:

- FREEPSXUI
- LESED_Analog_Horror_Screen_FX_Free
- VNTG_Unity_6_3_Or_Higher
- Industrial environment assets

Additional credits should be added for individual asset creators, sound designers, fonts, and other external resources.

## License

This project is a game development project. A formal repository license should be added by the project owner before public redistribution.

Third-party assets remain subject to their original licenses and terms of use.

---

<p align="center">
  <strong>DON'T STARE!</strong>
  <br>
  <em>Something is waiting in the dark.</em>
</p>
