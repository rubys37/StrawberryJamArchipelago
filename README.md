# Strawberry Jam Archipelago Randomizer

![Logo](ReadmeGraphics/sj_archie_promo_art.png)

An [archipelago](https://archipelago.gg/) implementation for the celeste mod [Strawberry Jam](https://gamebanana.com/mods/424541), featuring (optionally) all 5 lobbies!


## Randomization

Here's how randomization affects Strawberry Jam:

### Locations
* Strawberries, including silvers
* Map Clears
* Gym Clears
* Cats!!!!!!

### Items
* All Vanilla Entities, such as dash crystals, coins, etc.
* All Modded Entities in SJ, such as dream dash crystals, jump crystals, blue bubbles/springs, etc.
* Progressive Difficulties/Lobbies to unlock more maps
* All Hearts

### Progression
There are 2 different progression systems that can be chosen:
* Progressive Difficulty: The player begins with access to all maps of the lowest difficulty that the player has enabled (usually beginner greens). The player receives "progressive difficulty" items which unlock the next difficulty of maps!
* Progressive Lobby: The player begins with access to all maps of the lowest difficulty lobby that the player has enabled (usually beginner lobby). The player receives "progressive lobby" items which unlock the next lobby.
* You can also play with no difficulty progression, which has every map unlocked from the start. Keep in mind that this may lead to an overwhelming experience.

### Map Shuffle
Map entrances can ALSO be randomized. This makes it such that the entrance to one map may lead to another map instead!\
For example: The entrance to Forest Path may lead to Pinball Purgatory (if both maps are enabled). This means that Pinball Purgatory would be a part of the initial unlocked difficulty.


## Installation
Please keep in mind that this archipelago is in beta. You may encounter various bugs/crashes.
1. Download the latest SJArchipelago.zip file in [releases](https://github.com/rubys37/StrawberryJamArchipelago/releases). 
2. Put the zip file directly into your mods folder (no unzipping the zip :3).
Your mods folder is in your steam install. by default, it is located at:\
"C:\Program Files (x86)\Steam\steamapps\common\Celeste\Mods"
3. Enable the mod using everest, turn on [the cured version of strawberry jam](https://github.com/rubys37/StrawberryJamArchipelago/blob/main/README.md#a-note-on-licensing)!
* Note that the cured version of Strawberry Jam is a dependency of this mod. You will need to install it to play this mod.
* There are 2 ways to download the alternate version.
  * You can download it the same way you download normal strawberry jam: by pressing the download button next to SJ in everest and selecting the release: "strawberryjammappack_cured.zip", as well as "strawberryjamaudiob_cured.zip". 
  * You can also download it by launching SJ Archipelago and selecting "install missing dependencies" when the mod fails to load.
4. If you have the original version of Strawberry Jam downloaded, make sure that is disabled when launching.


## Generation
If you are not familiar with creating options YAMLs and generating/hosting for custom APWorlds, please familiarize yourself with the downloadable Archipelago software. [This guide](https://archipelago.gg/tutorial/Archipelago/setup_en) may help.


## Connection
To start a new game: open a new save file in celeste. Run the /connect command as shown below, then select the "Strawberry Jam Collab" level set. Then, you can start!\
To reconnect to a game, select the save file that you played on and run /connect. It will connect using the saved connection data.


## Text Client
This archipelago features an in-game text client. You can open this by using the "open chat" bind anywhere in Celeste (T by default). For any parameters (like slot name, for example), if they have a space in them, you should wrap them in double quotes to ensure that they are processed correctly! Commands include:
* /connect \[url:port] \[slot_name] \[password (optional)]
  * Alias: /c
  * This command should be run after selecting a save slot
  * Note that this command can be run without the uri and slot_name if you've connected to the APServer before on the save file that you're playing on.
* /changeport \[port]
  * This command changes the port on an archipelago save file. Using this command outside an AP Save File will give an error.
* /disconnect
  * Alias: /dc
  * This is useful if you are playing multiple SJ Archi save slots and want to switch back and forth, or if you want to refresh your connection.
* /find \[Exact Map Name]
  * Finds the randomized location of a map, along with the number of progressive difficulties needed to access it.
* /resync
  * If you ever run into any problems with a bugged item count, use this command to resync all items, maps, locations, etc.
* /clear
  * Clears chat (clientside)


## Tips for playing
* Collab Lobby UI is a dependency of this mod. If you wish to navigate between maps quickly, in collab lobby UI settings, bind a hotkey to open up the Nav Menu. This will enable you to teleport between maps in the lobby that you're in. 
* The journal has almost every location in the game listed. Locations highlighted in yellow are in logic!
* The journal also displays what difficulties of maps you have unlocked.
* To reconnect, select the save file that you previously played on and before continuing to the game, run "/c"! It'll reconnect with the connection data that is saved to the save file.
* Use /resync if you believe you have a bugged amount of items.


## Tracking
There are 2 ways to track locations that are in logic/collected.
1. The Journal - The journal shows every available location in your multiworld. It will highlight locations that are in logic as yellow (This will be a setting in future updates).
2. Universal Tracker - This implementation features universal tracker support!
It even supports tracking without a YAML (YAML-Less), so your YAML does not even need to be in your players folder for tracker to work! It will successfully track through entrance randomization.


## In Game Settings
* ChatUI has many settings including fontsize, fade time, chat width, and text alignment.
* There are 2 settings to add heartsides/gyms to the difficulty section of the journal.


## APWorld
The APWorld is incredibly customizable to suit exactly the way you want to play.

### Options
Most options are explained in detail in the options creator, but I will explain some notable ones here.
* "Lobbies" lets you select any set of lobbies to play with.
  * This effectively excludes every map in all unselected lobbies.
* "Exclude Difficulties" excludes a certain difficulty if you'd like to keep the difficulty down. (This is useful if, for example, you'd like to play GM greens and yellows, but not reds or cracked reds.)
  * Excluding a difficulty of a particular lobby will disable its heartside!
* "Exclude Maps" lets you exclude maps that you don't want to play from having location checks.
* "Map Progression" is explained in the progression section near the top of this page.
* "Vanilla Items Starting Percentage" lets you select a certain percentage of vanilla entities that you would like to start with. 100% starts you with all vanilla items unlocked. This setting was added to make sphere 1 more open if the player wishes. I highly advise that if you are playing in a larger multiworld, to set this setting at least above 50%, maybe higher.
* "Collect On Heartside Complete" completes all locations in the lobby when completing that lobby's heartside.
* "Randomize Required Hearts" being set to off sets the lobby's hearts at the lobby's map clears. If map randomization is on, then the maps that connect to beginner lobby have beginner hearts, for example.
* "Catsanity", "Silversanity", and "Goldensanity" let you specify which difficulty of cats/silvers/goldens you want to include.


## Known Issues
This is my first project in c# and first game mod, so there are probably numerous problems, especially since this project has not received a lot of playtesting. Please report bugs to me, ill try to fix them promise :3!!!!\
Here are the known problems that will get worked on if I am able to.
* Journal:
  * Beginner Lobby Heartside Cat may display as in logic in the journal when it is not in logic.
    * You do not need to debug early to the heartside cat, as the APWorld does not consider it in logic, even if the journal does.
  * The journal may have logic errors.
  * GM Gym rendering looks a little bad but honestly WHATEVER.
    * Blame SJ for making gm gym so big.
* The crab lobby cat may have issues when trying to unlock the block that the cat is behind. If this happens, use the debug map to teleport in.
* Some entities may require you to reload them if you unlocked the entity while in the same map/room as them.
* Loading a lobby without being connected to the APServer places maps at vanilla locations rather than at randomized locations (if they are randomized). You can fix this by connecting and using f5 to reload the lobby (or restarting chapter).
* If collect on heartside complete is set to true, itll collect even the golden berry for the heartside.
* Universal Tracker's /explain command is not aware of map randomization (Use /get_logical_path if you want map rando aware location logic).
* Speedrun Tool savestates may cause crashes, especially when interacting with anything requiring network interaction. Usually, it is fine.


## Planned Features
In no particular order
* Interactable entities rendering differently if currently disabled.
* Improving the text client (colors, up arrow recomplete, scrolling, copy-paste).
* Improving the network manager (autoreconnect, roomID checks)
* Hiding save files that are not SJ AP save files.
* Adding cat noises for when you receive a cat noise.
* Adding progressive silver forgiveness to make silvers more forgiving.
* Adding traps.
* Adding deathlink.
* Changing the rendering of hearts if a different lobby difficulty's heart is placed at a map clear.
* Adding in more logic difficulties.
* Translations?
* Lobby bench maps - showing map icons instead of jam jars to eliminate the need for debug mode?
* Poptracker integration, especially into universal tracker?
* Proper silly maps for the disabled and locked maps.
* Roomsanity?????? (god please no dont make me)


## Suggestions & Issues
**This archipelago is in beta**, and as such, there may be bugs or features that can be improved.\
If you have suggestions for what I could do to improve this archipelago, or you find a bug, please let me know! You can find me on discord with username: rubys37. You can also go to the [archipelago thread](https://discord.com/channels/731205301247803413/1583676081549082845) dedicated to this custom world, which I check very often! **Please also check the "Known Issues" section of this page BEFORE reporting to make sure I don't already know about the issue** (but i wont bite).


## A Note on Licensing
This mod was made in accordance with Strawberry Jam's Licensing.\
Normally, Strawberry Jam features copyrighted content. Archipelago does not allow custom worlds that are based on games with copyrighted content. However, the SJ organizers put together a cured version of Strawberry Jam specifically for this mod (incredibly kindly)!
* You must use these cured versions of SJ when playing this archipelago. They are a required dependency.
* Please note that downloading the cured version of SJ will download a completely separate mod. It is recommended to only play with one version of SJ enabled at a time.


## Acknowledgements
I would like to acknoledge the many resources out there that helped me on this journey to developing this archipelago implementation. 
* the strawberry jam team, including all of the mappers, modders, asset creators, composers, and playtesters, made this incredible mod. 2 of the orgs, gamation and kahuna, put together an entire version of the mod without any copyrighted assets bundled specifically for this archipelago.
* the archipelago team made the very framework that this mod can exist because of, and they host the servers that make running multiworlds easy.
* the everest team made both strawberry jam and this mod possible in the first place.
* the archipelago for outer wilds, developed by ixrecs, helped me tremendously with the networking and universal tracker integration. 
* the celeste discord helped me with interactable disabling, and the resources they shared made this possible. the base mod template that they maintain is the base of this mod.


also, shoutouts to my friends who helped me with some of the more boring tasks. in particular:
* thanks to maybeGVST for inspiring this idea, making a manual that this mod is based off of, as well as doing beginner, intermediate, advanced, and expert logic.
* thanks to julie for drawing some assets, as well as map IDs, gm logic, some berry ID labeling, and for being an awesome person to just rant about this project to. <3
* thanks to JoG for doing berry ID labeling.
* thanks to isaac for c# help.
* thanks to every playtester who gave feedback and helped squash bugs!


## Disclosure Statement
**ZERO** LLM assistence, AI assistence, or anything of the like was used in the making of the game client nor the apworld, nor anything associated with this project. this repository, along with all of the components that make up SJ Archipelago, will **NOT** accept any PRs made with AI assistence. 
