# Throne of Decay

Throne of Decay is a third-person action prototype built in Unity as a university graphics and game-development project. The game focuses on stamina-based melee combat, enemy encounters, and a boss fight built around timing, movement, and health management.

## Portfolio Scope

This repository is a curated portfolio version of the project. It contains:

- core gameplay scripts
- scene files for the main combat space and boss encounter
- the original game design document

Large Unity-generated folders and third-party asset packs are intentionally excluded so the repository stays lightweight and easy to review.

## Highlights

- Implemented third-person movement, sprinting, jumping, and camera-driven control
- Built melee combat with attacking, blocking, dodging, healing, and stamina management
- Developed enemy and boss behavior scripts for combat encounters
- Added HUD logic for player health, stamina, healing charges, and boss health
- Structured progression from the main combat scene into a dedicated boss battle

## Repository Layout

- `Assets/Scripts/`: custom C# gameplay and UI scripts
- `Assets/Scenes/`: Unity scene files for the combat and boss encounters
- `docs/GameDesignDocument.txt`: original course design document

## Key Scripts

- `Assets/Scripts/movement.cs`
- `Assets/Scripts/combat.cs`
- `Assets/Scripts/Stamina.cs`
- `Assets/Scripts/PlayerHealth.cs`
- `Assets/Scripts/EnemyAI.cs`
- `Assets/Scripts/enemy.cs`
- `Assets/Scripts/BossAI.cs`
- `Assets/Scripts/BossHealth.cs`
- `Assets/Scripts/GamePauseManager.cs`
- `Assets/Scripts/GameSettings.cs`

## Future Additions

The full Windows build will be added later as a release artifact once the executable is packaged.
