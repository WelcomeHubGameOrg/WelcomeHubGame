# Blueberry picking minigame

This is a 2D platformer. You walk and jump on platforms, open bushes with E and pick the good berries before the time ends. There are 3 levels. At the end the score (0-1000) is sent to the highscore server.

## Where are the files

- Scene: Assets/Scenes/BluberryMinigame.unity (don't rename it, the map uses this name)
- Scripts: Assets/Scripts/BlueberryMinigameScripts
- Sprites: Assets/Sprites (list is below)

## How to play it

Open BluberryMinigame.unity and press Play. You can play it without the main map. In that case the game makes a test player called BlueberryTester_XXXX for the highscores.

Controls:
- A/D or arrows - move
- Space - jump
- E - open or close a bush
- Esc - pause

## Things you can change in the Inspector

GameManager (BlueberryGameManager script):
- Levels - one for each level. You set the level object (Level1Content etc.), the spawn point, Target Score (how many berries you need) and Total Time (in seconds).
- Bad Berry Score Penalty - how many berries you lose for a bad berry (now 5).
- Max Run Points - max score for the whole game (1000, same as Hiking).
- Art (optional) - slots for the art that is drawn with code (more about it below).

Player (PlayerMovement script):
- Move Speed and Jump Force (now 4 and 6).

Every bush (Bush script):
- Min Capacity / Max Capacity - how many berries a bush can have (8 is max, more don't fit in the window).
- Bad Chance - chance that a new berry is bad (0.2 = 20%).
- Regen Interval - how many seconds until a new berry grows.
- Unavailable After Leaving - how many seconds the bush is locked after you walk away.

Moving platforms (MovingPlatform script):
- Point A, Point B and Speed.

BushUIWindow (on the Canvas):
- Good Berry Sprite and Bad Berry Sprite - the berries in the picking window.

## Sprites

All of them are placeholders. You can just replace the file with the same name, or drag a new sprite into the Sprite Renderer / Image of the object.

- player.png (140x190) - the player, on Player
- bush_world.png (180x180) - bushes on the level, on all Bush_... objects
- bush_panel.png (760x520) - the big bush in the picking window, on BushBackground
- berry_good.png (112x112) - good berry, on BushUIWindow and BerryButton
- berry_bad.png (112x112) - bad berry, on BushUIWindow
- platform_planks.png (128x128) - wooden platforms and moving platforms
- rock.png (128x128) - rocks, on RockGround1 and RockPlatform1
- ground_tile.png (128x128) - the ground, on Ground
- clock.png (96x96) - time icon, on TimeIcon (old UI)

bush_world-1.png and bush_panel-1.png are old versions, they are not used.

## Art that is drawn with code

The background and the berry dots on the bushes don't have image files, they are drawn with code. You can change them with your own sprites in GameManager -> Art (optional). If a slot is empty, the game draws it with code like before, so you can change them one by one.

- Sky Sprite - the sky. It gets stretched to fill the background (120x9 units), so a simple gradient is good.
- Sun Sprite - the sun. It is the same size as the old sun, the glow around it stays.
- Cloud Sprites - clouds. You can add more than one, every cloud is around 4 units wide and moves slowly.
- Far Hills Sprite - the back layer of hills or trees. It is 64 units wide and stands on the ground. There are two of them next to each other, so it should connect on the left and right side.
- Near Hills Sprite - the front layer, works the same as the far one.
- Grass Sprite - small grass on the ground. It is 0.5 units wide and placed around 46 times with random size.
- Underground Sprite - the dirt under the level. It is tiled, so set Mesh Type to Full Rect in the import settings. Pixels Per Unit changes how big one tile is.
- Berry Dots Sprite - the blue dots on a bush when it has berries. It is drawn on top of the bush, so it has to be the same size as bush_world.png (180x180), with the dots where you want the berries.

The UI (score, timer, pause menu, win and lose screens) is still made with code in UiKit.cs, and the sun glow too.

## Highscores

The scores are sent with MinigameApiClient (the team's code) with minigame ID 2. The ID is in BlueberryHighscores.cs (MinigameId).

If you make a new minigame with highscores, first ask the person who has the backend to add it to the database and use that ID. If you don't, saving the score gives {"error":"Database error"}.
