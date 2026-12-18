# Strawberry Jam Archipelago

An archipelago implementation for the celeste mod "Strawberry Jam", featuring (optionally) all 5 lobbies!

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
* Progressive Difficulties to unlock more maps
* All Hearts

### Progression
The player begins with the lowest difficulty that the player has enabled (beginner greens in most instances). The player receives progressive difficulties items which unlocks the next difficulty of maps!

### Map Shuffle
Map Entrances can ALSO be randomized. This makes it such that the entrance to one map may lead to another map instead!\
For example: The entrance to Forest Path may lead to Pinball Purgatory (if both maps are enabled). This means that Pinball Purgatory would be a part of the initial unlocked difficulty.


## Installation
Please keep in mind that this archipelago is in beta. You may encounter various bugs/crashes.
1. Download the latest zip file in releases 
2. Put the zip file directly into your mods folder (no unzipping the zip :3).
Your mods folder is in your steam install. by default, it is located at:\
"C:\Program Files (x86)\Steam\steamapps\common\Celeste\Mods"
3. Enable the mod using everest, turn on [the cured version of strawberry jam](https://github.com/rubys37/StrawberryJamArchipelago/blob/main/README.md#a-note-on-licensing)!


## Connection
To start a new game: open a new save file in celeste and select the campaign "Strawberry Jam Collab"
After starting, run /connect in the text client as shown below.

This archipelago features a text client. commands include:
* /connect \[uri:port] \[slot_name]
  * Alias: /c
  * This command should be run after selecting a save slot
  * Note that this command can be run without the uri and slot_name if you've connected to the APServer before on the save file that you're playing on.
* /changeport \[port]
  * This command changes the port on an archipelago save file. Using this command outside an AP Save File will give an error.
* /disconnect
  * Alias: /dc
  * This is useful if you are playing multiple SJ Archi save slots and want to switch back and forth, or if you want to refresh your connection.
* /find \[Exact Map Name]
  * Finds the randomized location of a map, along with the number of progressive difficulties needed to access it (I will make a better solution to this one day).
* /resync
  * If you ever run into any problems, use this command to resync all items, maps, locations, etc.
* /clear
  * Clears chat (clientside)


## Tracking
There are 2 ways to track locations that are in logic/collected.
1. The Journal (In active development) - The journal will highlight locations that are in logic as yellow, assuming you can reach the map.
2. Universal Tracker - This implementation features universal tracker support!
It even supports tracking without a YAML, so your YAML does not even need to be in your players folder for tracker to work!\


## APWorld
The APWorld is incredibly customizable to suit exactly the way you want to play. It also supports Universal Tracker, even with map randomization.


### Options
Most options are explained in detail in the options creator, but I will explain some notable ones here.
* "Lobbies" lets you select any set of lobbies to play with.
* "Exclude Maps" lets you exclude maps that you don't want to play from having location checks.
* "Vanilla Items Starting Percentage" lets you select a certain percentage of vanilla entities that you would like to start with. 100% starts you with all vanilla items unlocked. This setting was added to make sphere 1 more open if the player wishes. I highly advise that if you are playing in a larger multiworld, to set this setting at least above 50%, maybe higher.
* "Collect On Heartside Complete" collects all items in the lobby when completing that lobby's heartside.
* "Randomize Required Hearts" being set to off sets the lobby's hearts at the lobby's map clears. If map randomization is on, then the maps that connect to beginner lobby have beginner hearts, for example.
* "Catsanity", "Silversanity", and "Goldensanity" let you specify which difficulty of cats/silvers/goldens you want to include.


## Known Issues
This is my first project in c# and first game mod, so there are probably numerous problems, especially since this project has not received a lot of playtesting. Please report bugs to me, ill try to fix them promise :3!!!!
* Speedrun Tool savestates may cause crashes, especially when interacting with anything requiring network interaction
* There seems to be issues with map unlocking involving the client believing you have too many progressive difficulties. If this happens, run /resync in the text client and reload lobby.
* Some entities may require you to reload them if you unlocked the entity while in the same map/room as them.
* The text client may have rendering bugs.
* Loading a lobby without being connected to the APServer places maps at vanilla locations rather than at randomized locations (if they are randomized). You can fix this by connecting and using f5 to reload the lobby (or restarting chapter).
* There may be issues if a disconnection occurs while in a save file. The mod attempts to keep track of locations you collect and resend them when you next connect, but it may not be perfect.
* Universal Tracker's /explain command is not aware of map randomization (Use /get_logical_path if you want map rando aware location logic).
* The APWorld generates too much filler if randomize required hearts is set to false in a yaml. This will not cause generation failures, but may cause warnings. 
* Beginner Lobby's strawberries may be acquirable before logic believes that they are acquirable.


## Planned Features
In no particular order
* Interactable entities rendering differently if currently disabled.
* Improving the text client (colors, up arrow recomplete, scrolling, additional customization).
* Improving the network manager (autoreconnect, roomID checks)
* Journal pages detailing what you have, randomized maps, what's in logic, etc.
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
This archipelago is in beta, and as such, there may be bugs or features that can be improved.\
If you have suggestions for what I could do to improve this archipelago, or you find a bug, please let me know! You can find me on discord with username: rubiks37


## A Note on Licensing
This mod was made in accordance with Strawberry Jam's Licensing.\
Normally, Strawberry Jam features copyrighted content. However, a different version of the mod without any copyrighted assets is available to download! You can download it the same way you download normal strawberry jam by selecting the release: "strawberryjammappack_cured.zip", as well as "strawberryjamaudiob_cured.zip". You should use these cured versions of the mod when playing this archipelago.
* Please note that downloading the cured version overwrites previously installed strawberry jam files (if they exist). Your save data is not lost during this process.


## Acknowledgements
I would like to acknoledge the many resources out there that helped me on this journey to developing this archipelago implementation. 
* the archipelago for outer wilds, developed by ixrecs, helped me tremendously with the networking and universal tracker integration. 
* the celeste discord helped me with interactable disabling, and the resources they shared made this possible. the base mod template that they maintain is the base of this mod.
* the everest team made both strawberry jam and this mod possible in the first place.
* the archipelago team made the very framework that this mod can exist because of, and they host the servers that make running multiworlds easy.
* the strawberry jam team put together an entire version of the mod without any copyrighted assets bundled specifically for this archipelago.

also, shoutouts to my friends who helped me with some of the more boring tasks. in particular:
* thanks to gvst for inspiring this idea, making a manual that this mod is based off of, as well as doing beginner, intermediate, advanced, and expert logic.
* thanks to julie for doing graphics, map IDs, gm logic, some berry ID labeling, and for being an awesome person to just rant about this project to. <3
* thanks to jog for doing berry ID labeling.
* thanks to isaac for c# help and for letting me bounce the wonders of my mind off of him.
* thanks to every playtester who gave feedback and helped squash bugs!


## Disclosure Statement
no LLM assistence, AI assistence, or anything of the like was used in the making of either the celeste client or the apworld, nor anything associated with this project. this repository will not accept any PRs made with AI assistence.
