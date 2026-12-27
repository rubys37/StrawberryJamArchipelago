using Microsoft.Xna.Framework;
using Monocle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Archipelago.MultiClient.Net.Models;
using Celeste.Mod.CollabUtils2.UI;
using Celeste.Mod.SJArchipelago.Archipelago;
using Celeste.Mod.SJArchipelago.Locations;
using Celeste.Mod.SJArchipelago.Maps;
using MonoMod;
using Color = Microsoft.Xna.Framework.Color;

// using ModInteropImportGenerator;

namespace Celeste.Mod.SJArchipelago.Misc;

using MapData = SJArchipelago.Maps.MapData;


// [GenerateImports("CollabUtils2.JournalHelper", RequiredDependency = true)]
// public static partial class CU2JournalImports
// {
//     public static partial void AddJournalEditor(string collabID, Action<OuiJournal, string, bool> editor);
//     public static partial void RemoveJournalEditor(string collabID);
// }

// TODO: when the cu2 bug gets fixed, do modinterops for the fun of it
public static class CU2JournalImports
{
    public static void AddJournalEditor(string collabID, Action<OuiJournal, string, bool> editor)
    {
        JournalHelper.AddJournalEditor(collabID, editor);
    }

    public static void RemoveJournalEditor(string collabID)
    {
        JournalHelper.RemoveJournalEditor(collabID);
    }
}

public class APJournal
{
    private const string MODDED_COLLAB_ID = "StrawberryJam2021";
    private static List<long> HintedLocations;

    public static void Load()
    {
        CU2JournalImports.RemoveJournalEditor(MODDED_COLLAB_ID);
        CU2JournalImports.AddJournalEditor(MODDED_COLLAB_ID, RecreateJournal);
    }
    
    public static void Unload()
    {
        CU2JournalImports.RemoveJournalEditor(MODDED_COLLAB_ID);
    }

    private static bool IsHinted(LocationData locationData)
    {
        var hinted = false;
        if (HintedLocations.Contains(locationData.APWorldID))
        {
            hinted = true;
        }

        return hinted;
    }

    private static void RecreateJournal(OuiJournal journal, string levelSet, bool showOnlyDiscovered)
    {
        if (SJArchipelagoModule.SaveData == null)
        {
            return;
        }

        if (!SJArchipelagoModule.SaveData.SJAPSaveFile)
        {
            return;
        }
        // presumably this may fix things with a crash here.
        // this blocks the thread but outsources the async call to another thread which helps avoid deadlocks.
        // this is the reason the journal lags when opening.
        // also, i want to point out that there is likely a better way to do this. 
        // maybe on level load instead to just add to load time? im honestly not sure.
        // i can think about it more
        // TODO
        HintedLocations = Task.Run(async () => await APClient.GetFindingHintedPriorityLocations()).GetAwaiter().GetResult();
        journal.Pages.Clear();
        journal.Pages.Add(new APCoverJournalPage(journal));
        journal.Pages.AddRange(APMapJournalPage.GenerateMapPages(journal, levelSet, showOnlyDiscovered));
        if (SJArchipelagoModule.SaveData.Catsanity > 0)
        {
            journal.Pages.Add(APMiscJournalPage.GenerateLobbyPage(journal));
        }

        if (SJArchipelagoModule.SaveData.Gymsanity > 0)
        {
            journal.Pages.AddRange(APMiscJournalPage.GenerateGymPages(journal));
        }
        
        // call this, or else collab utils doesnt call it and i would like this to be rendered when the journal opens.
        journal.Pages[0].Redraw(journal.CurrentPageBuffer);
    }

    public class APCoverJournalPage(OuiJournal journal) : OuiJournalCover(journal)
    {
        [MonoModLinkTo("Celeste.OuiJournalPage", "System.Void Redraw(Monocle.VirtualRenderTarget)")]
        private void BaseRedraw(VirtualRenderTarget buffer)
        {
            // this essentially skips the normal journal cover page loading
            // this stops the text from rendering on the cover page.
            base.Redraw(buffer);
        }
        
        public override void Redraw(VirtualRenderTarget buffer)
        {
            BaseRedraw(buffer);

            var logo = new MTexture(VirtualContent.CreateTexture("Graphics/Atlases/Textures/SJArchipelago/sj_archie_logo_fancy"));
            Draw.SpriteBatch.Begin();
            logo.DrawCentered(new Vector2(805f, 470f), Color.White, 1f, 0.005f);
            Draw.SpriteBatch.End();
        }
    }

    public class APMiscJournalPage : OuiJournalPage
    {
        private const float COL_LOCATION_WIDTH = 480F;
        private const float COL_STATUS_WIDTH = 128f;
        private const float COL_GAP_WIDTH = 64f;
        private Table table;
        
        // sue me
        private static void AddCellFromStatus(Row row, LocationStatus status, float width, string icon, bool hinted) => 
            APMapJournalPage.AddMapCellFromLData(row, status, width, icon, hinted);
        
        public APMiscJournalPage(OuiJournal journal, Table pTable) : base(journal) 
        {
            // Column 1: Map Name/Location Name 1
            // Column 2: Location Status 1
            // Column 3: Fill
            // Column 4: Map Name/Location Name 2
            // Column 5: Location Status 2
            PageTexture = "page";
            table = pTable;
        }

        public static APMiscJournalPage GenerateLobbyPage(OuiJournal journal)
        {
            var table = new Table()
                .AddColumn(new TextCell(Dialog.Clean("SJArchipelago_lobby_cats"), new Vector2(0f, 0.5f), 1f, Color.Black * 0.7f, COL_LOCATION_WIDTH))
                .AddColumn(new IconCell("SJArchipelago/cat", COL_STATUS_WIDTH))
                .AddColumn(new EmptyCell(COL_GAP_WIDTH))
                .AddColumn(new EmptyCell(COL_LOCATION_WIDTH))
                .AddColumn(new IconCell("SJArchipelago/cat", COL_STATUS_WIDTH));

            var page = new APMiscJournalPage(journal, table);
            var enabledLobbys = MapHandler.MapData.Values.Where(
                value => value.Lobby && SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(value.SID));
            var mapDataList = enabledLobbys.ToList();
            mapDataList.Sort((a, b) => (int)(a.Difficulty - b.Difficulty));
            
            // so this is gonna get complicated now
            // we would like to achieve a 2 column thing going on here.
            // so first, we figure out the layout.
            // 1 lobby:   [0,X]
            
            // 2 lobbies: [0, 1]
            
            // 3 lobbies: [0, 2]
            //            [1, X]
            
            // 4 lobbies: [0, 2]
            //            [1, 3]
            
            // 5 lobbies: [0, 3]
            //            [1, 4]
            //            [2, X]
            
            // we could do this all manually, but its probably easier to just set the right column index based on the number of lobbies and fill from there.
            var numLobbies = mapDataList.Count;
            var rightColIndex = (numLobbies + 1) / 2;
            
            for (var i = 0; i < rightColIndex; i++)
            {
                // last iteration on odd numLobbies means the right col is empty.
                // remarkably, the number of iterations is the index of right col
                var notLastIteration = rightColIndex - 1 != i;
                var shouldUseRightCol = numLobbies % 2 == 0 || notLastIteration;

                var leftLobby = mapDataList[i];
                var rightLobby = shouldUseRightCol ? mapDataList[rightColIndex + i] : null;
                AddRowsFromMapData(page.table, leftLobby, rightLobby, icon: "SJArchipelago/cat");
            }
            return page;
        }

        public static List<APMiscJournalPage> GenerateGymPages(OuiJournal journal)
        {
            var pages = new List<APMiscJournalPage>();
            var enabledGyms = MapHandler.MapData.Values.Where(
                value => value.Gym && SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(value.SID)).ToList();
            enabledGyms.Sort((a, b) => (int)(a.Difficulty - b.Difficulty));
            var numGyms = enabledGyms.Count;
            for (var i = 0; i < numGyms; i += 2)
            {
                var notLastIteration = numGyms > i + 2;
                var shouldUseRightCol = numGyms % 2 == 0 || notLastIteration;
                var leftGym = enabledGyms[i];
                var rightGym = shouldUseRightCol ? enabledGyms[i + 1] : null;
                var leftLocationsList = LocationHandler.LocationData.Values.Where(value => value.MapSID == leftGym.SID).ToList();
                var rightLocationsList = rightGym != null ? 
                    LocationHandler.LocationData.Values.Where(value => value.MapSID == rightGym.SID).ToList() :
                    new List<LocationData>();
                
                var table = new Table()
                    // TODO: Add dialog to gym names.
                    .AddColumn(new TextCell(leftGym.Name, new Vector2(1f, 0.5f), 1f, Color.Black * 0.7f, COL_LOCATION_WIDTH))
                    .AddColumn(new IconCell("SJArchipelago/dumbell", COL_STATUS_WIDTH))
                    .AddColumn(new EmptyCell(COL_GAP_WIDTH))
                    .AddColumn(rightGym != null ? new TextCell(rightGym.Name, new Vector2(1f, 0.5f), 1f, Color.Black * 0.7f, COL_LOCATION_WIDTH) : new EmptyCell(COL_LOCATION_WIDTH))
                    .AddColumn(rightGym != null ? new IconCell("SJArchipelago/dumbell", COL_STATUS_WIDTH) : new EmptyCell(COL_STATUS_WIDTH));
                var currentPage = new APMiscJournalPage(journal, table);
                pages.Add(currentPage);
                
                AddRowsFromLocationLists(currentPage.table, leftLocationsList, rightLocationsList, 0.5f, "SJArchipelago/dumbell");
            }
            
            return pages;
        }

        private static void AddRowsFromMapData(Table table, MapData leftMap, MapData rightMap, float subfontSize = 0.5f, string icon="SJArchipelago/dot_green")
        {
            var row = table.AddRow();
            row.Add(new TextCell(leftMap.Name, new Vector2(1f, 0.5f), 0.7f, Color.Black * 0.7f, COL_LOCATION_WIDTH));
            row.Add(new EmptyCell(COL_STATUS_WIDTH));
                
            row.Add(null);
                
            row.Add(rightMap != null ?
                new TextCell(rightMap.Name, new Vector2(1f, 0.5f), 0.7f, Color.Black * 0.7f, COL_LOCATION_WIDTH) : 
                null);
            row.Add(null);
                
            // determine number of rows to add.
            var leftLocationsList = LocationHandler.LocationData.Values.Where(value => value.MapSID == leftMap.SID).ToList();
            var rightLocationsList = rightMap != null ? 
                LocationHandler.LocationData.Values.Where(value => value.MapSID == rightMap.SID).ToList() :
                new List<LocationData>();
            AddRowsFromLocationLists(table, leftLocationsList, rightLocationsList, subfontSize, icon);
        }

        private static void AddRowsFromLocationLists(
            Table table, 
            List<LocationData> leftLocationsList, 
            List<LocationData> rightLocationsList, 
            float subfontSize = 0.5f, 
            string icon="SJArchipelago/dot_green")
        {
            var numRows = Math.Max(leftLocationsList.Count, rightLocationsList.Count);
                
            for (var j = 0; j < numRows; j++)
            {
                var row = table.AddRow();
                var currentLocation = leftLocationsList.ElementAtOrDefault(j);
                if (currentLocation != null)
                {
                    var hinted = IsHinted(currentLocation);
                    row.Add(new TextCell(currentLocation.Name, new Vector2(1f, 0.5f), subfontSize, Color.Black * 0.6f, COL_LOCATION_WIDTH));
                    AddCellFromStatus(row, currentLocation.Status, COL_STATUS_WIDTH, icon, hinted);
                }
                else
                {
                    row.Add(null).Add(null);
                }

                row.Add(null);
                    
                currentLocation = rightLocationsList.ElementAtOrDefault(j);
                if (currentLocation != null)
                {
                    row.Add(new TextCell(currentLocation.Name, new Vector2(1f, 0.5f), 0.5f, Color.Black * 0.6f, COL_LOCATION_WIDTH));
                    var hinted = IsHinted(currentLocation);
                    AddCellFromStatus(row, currentLocation.Status, COL_STATUS_WIDTH,icon, hinted);
                }
                else
                {
                    row.Add(null).Add(null);
                }
            }
        }

        public override void Redraw(VirtualRenderTarget buffer) {
            base.Redraw(buffer);
            Draw.SpriteBatch.Begin();
            table.Render(new Vector2(60f, 20f));
            Draw.SpriteBatch.End();
        }
    }
    
    public class APMapJournalPage : OuiJournalPage
    {
        private const float COL_ICON_WIDTH = 64f;
        private const float COL_CLEAR_WIDTH = 128f;
        private const float COL_SILVER_WIDTH = 128f;
        private const float COL_CAT_WIDTH = 128f;
        private const float COL_BERRY_WIDTH = 64f;
        
        private Table table;
        
        // copypaste from collabutils2
        private class IconCellFromGui : Cell {
            private string icon;

            private float width;
            private float height;

            public IconCellFromGui(string icon, float width, float height) {
                this.icon = icon;
                this.width = width;
                this.height = height;
            }

            public override float Width() {
                return width;
            }

            public override void Render(Vector2 center, float columnWidth) {
                GFX.Gui[icon].DrawCentered(center, Color.White, scale: Math.Min(width / GFX.Gui[icon].Width, height / GFX.Gui[icon].Height));
            }
        }

        public static List<APMapJournalPage> GenerateMapPages(OuiJournal journal, string levelSet, bool showOnlyDiscovered)
        {
            List<APMapJournalPage> pages = new();
            APMapJournalPage currentPage;
            foreach (var difficulty in SJArchipelagoModule.SaveData.EnabledDifficulties)
            {
                Logger.Info("SJAP", "Creating Custom Journal Pages...");
                currentPage = new APMapJournalPage(journal, difficulty);
                pages.Add(currentPage);
                var difficultyMapDatas = MapHandler.MapData.Values.
                    Where(value => value.Difficulty == difficulty).ToList();
                
                // check for prologue
                if (difficulty == SJArchipelagoModule.SaveData.EnabledDifficulties.First())
                {
                    difficultyMapDatas = difficultyMapDatas.Prepend(MapHandler.MapData["StrawberryJam2021/0-Lobbies/0-Prologue"]).ToList();
                }
                AddMapRows(currentPage, difficultyMapDatas);
            }
            return pages;
        }

        public static void AddMapRows(APMapJournalPage page, List<MapData> maps)
        {
            foreach (var mapEntranceData in maps)
            {
                if (!SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(mapEntranceData.SID))
                {
                    continue;
                }

                if (!SJArchipelagoModule.SaveData.MapSwapMappings.TryGetValue(mapEntranceData.SID, out var mapSID))
                {
                    mapSID = mapEntranceData.SID;
                }
                
                if (!MapHandler.MapData.TryGetValue(mapSID, out var mapData))
                {
                    continue;
                }

                if (!(mapData.MainMap || 
                    (mapData.Gym && SJArchipelagoModule.Settings.Journal.AddGymsToDifficultyJournal) ||
                    (mapData.Heartside && SJArchipelagoModule.Settings.Journal.AddHeartsidesToDifficultyJournal) ||
                    mapData.Difficulty == 0))
                {
                    continue;
                }
                
                var row = page.table.AddRow();

                var mapName = mapData.Name;
                if (mapData.Heartside)
                {
                    if (MapHandler.AcquiredHearts.TryGetValue(mapData.LobbyNum, out var acquiredHearts))
                    {
                        var fraction = $"{acquiredHearts}/{mapData.RequiredHearts}";
                        mapName += " (" + fraction + ")";
                    }
                    
                }
                
                row.Add(new TextCell(mapName, new Vector2(1f, 0.5f), 0.6f, page.TextColor)).Add(null);

                var areaData = AreaData.Get(mapSID);
                var levelSet = areaData.LevelSet;
                row.Add(new IconCellFromGui(GFX.Gui.Has(areaData.Icon) ? areaData.Icon : "areas/null", 60f, 50f)).Add(null);
                
                var locations = LocationHandler.LocationData.Values.Where(value => value.MapSID == mapSID).ToList();
                
                // SECTION 1: CLEAR HANDLING
                var clearLocationList = locations.Where(value => value.Clear);
                var clearLocation = clearLocationList.FirstOrDefault();
                if (clearLocation == null)
                {
                    // i dont really know how this would be true.
                    continue;
                }

                var hintedClear = IsHinted(clearLocation);
                var heartTexture = MTN.Journal.Has("CollabUtils2Hearts/" + MODDED_COLLAB_ID + "/" + levelSet) ? "CollabUtils2Hearts/" + MODDED_COLLAB_ID + "/" + levelSet : "heartgem0";
                AddMapCellFromLData(row, clearLocation.Status, COL_CLEAR_WIDTH, heartTexture, hintedClear);
                
                
                // SECTION 2: STRAWBERRY HANDLING
                var berryLocationList = locations.Where(value => value.Berry).ToList();
                
                var berryStatus = new LocationStatus[5];
                var berryHintStatus = new bool[5];
                foreach (var berryLocation in berryLocationList)
                {
                    if (berryLocation.BerryNumber != -1)
                    {
                        berryStatus[berryLocation.BerryNumber - 1] = berryLocation.Status;
                        berryHintStatus[berryLocation.BerryNumber - 1] = IsHinted(berryLocation);;
                    }
                }

                for (int i = 0; i < 5; i++)
                {
                    var status = berryStatus[i];
                    var hintedBerry = berryHintStatus[i];
                    AddMapCellFromLData(row, status, COL_BERRY_WIDTH, "strawberry", hintedBerry);
                }
                
                
                // SECTION 3: SILVERS/GOLDENS
                if (SJArchipelagoModule.SaveData.Silversanity > 0 || SJArchipelagoModule.SaveData.Goldensanity > 0)
                {
                    var deathlessBerryLocation = locations.FirstOrDefault(value => value.Silver > 0 || value.Golden > 0);
                    if (deathlessBerryLocation != null)
                    {
                        var hintedSilver = false;
                        if (HintedLocations.Contains(deathlessBerryLocation.APWorldID))
                        {
                            hintedSilver = true;
                        }
                        var icon = deathlessBerryLocation.Silver > 0 ? "CollabUtils2/silver_strawberry" : "CollabUtil2/golden_strawberry";
                        AddMapCellFromLData(row, deathlessBerryLocation.Status, COL_SILVER_WIDTH, icon, hintedSilver);
                    }
                    else
                    {
                        row.Add(new EmptyCell(COL_SILVER_WIDTH));
                    }
                }
                
                
                // SECTION 4: CATS
                if (SJArchipelagoModule.SaveData.Catsanity > 0)
                {
                    var catLocationList = locations.Where(value => value.Cat > 0);
                    LocationStatus? catLocationStatus = null;
                    var hintedCat = false;
                    foreach (var catLocation in catLocationList)
                    {
                        // i don't know what i'm doing with my sad pathetic life
                        // i'm creating peak :3
                        // in logic has the highest priority
                        if ((catLocationStatus is LocationStatus.OutOfLogic or LocationStatus.Checked or null) && catLocation.Status is LocationStatus.InLogic)
                        {
                            if (HintedLocations.Contains(catLocation.APWorldID))
                            {
                                hintedCat = true;
                            }
                            catLocationStatus = LocationStatus.InLogic;
                            continue;
                        }
                        // out of logic has next highest
                        if (catLocationStatus is LocationStatus.Checked or null && catLocation.Status is LocationStatus.OutOfLogic)
                        {
                            catLocationStatus = LocationStatus.OutOfLogic;
                            continue;
                        }
                        
                        // checked has the lowest
                        if (catLocationStatus is null && catLocation.Status is LocationStatus.Checked)
                        {
                            catLocationStatus = LocationStatus.Checked;
                            continue;
                        }
                    }
                    AddMapCellFromLData(row, catLocationStatus ?? LocationStatus.Unavailable, COL_CAT_WIDTH, "SJArchipelago/cat", hintedCat);
                    
                }
            }
        }

        public static void AddMapCellFromLData(Row row, LocationStatus status, float width, string icon = "SJArchipelago/dot_green", bool hinted = false)
        {
            switch (status)
            {
                case LocationStatus.OutOfLogic:
                    row.Add(new IconCell("dot"));
                    break;
                case LocationStatus.InLogic:
                    var inLogicIcon = "SJArchipelago/dot_orange";
                    if (!SJArchipelagoModule.Settings.Journal.ShowInLogicLocationsAsYellow)
                    {
                        inLogicIcon = "dot";
                    }
                    else if (hinted && SJArchipelagoModule.Settings.Journal.ShowHintedInLogicLocationsAsPurple)
                    {
                        inLogicIcon = "SJArchipelago/dot_blue";
                    }
                    row.Add(new IconCell(inLogicIcon, width));
                    break;
                case LocationStatus.Checked:
                    row.Add(new IconCell(icon, width));
                    break;
                case LocationStatus.Unavailable:
                case LocationStatus.Disabled:
                default:
                    row.Add(new EmptyCell(width));
                    break;
            }
        }

        public APMapJournalPage(OuiJournal journal, long difficulty)
            : base(journal) {
            // Column 1: Map Name
            // Column 2: Fill
            // Column 3: Icon
            // Column 4: Fill
            // Column 5: Heart (on clear)
            // Column 6: Strawberry 1
            // Column 7: Strawberry 2
            // Column 8: Strawberry 3
            // Column 9: Strawberry 4
            // Column 10: Strawberry 5
            // Column 11: Silver/Golden (If exists)
            // Column 12: Cat (If exists)
            PageTexture = "page";

            if (!MapData.DifficultyToDialog.TryGetValue(difficulty, out var difficultyStr))
            {
                return;
            }

            var unlockedIcon = difficulty <= SJArchipelagoModule.SaveData.GetUnlockedDifficulty() ? "SJArchipelago/check" : "SJArchipelago/x";
            var levelSet = MapData.DifficultyToLevelSet[difficulty];
            var clearIcon = MTN.Journal.Has("CollabUtils2Hearts/" + MODDED_COLLAB_ID + "/" + levelSet) ? "CollabUtils2Hearts/" + MODDED_COLLAB_ID + "/" + levelSet : "heartgem0";
            table = new Table()
                .AddColumn(new TextCell(Dialog.Clean(difficultyStr), new Vector2(0f, 0.5f), 1f, Color.Black * 0.7f, 420f))
                .AddColumn(new EmptyCell(0f))
                .AddColumn(new IconCell(unlockedIcon, COL_ICON_WIDTH)) // icon
                .AddColumn(new EmptyCell(0f))
                .AddColumn(new IconCell(clearIcon, COL_CLEAR_WIDTH)); // clear

            table
                .AddColumn(new EmptyCell(COL_BERRY_WIDTH)) // b1
                .AddColumn(new EmptyCell(COL_BERRY_WIDTH)) // b2
                .AddColumn(new IconCell("strawberry", COL_BERRY_WIDTH)) // b3
                .AddColumn(new EmptyCell(COL_BERRY_WIDTH)) // b4
                .AddColumn(new EmptyCell(COL_BERRY_WIDTH)); // b5
            
            if (SJArchipelagoModule.SaveData.Silversanity > 0 || SJArchipelagoModule.SaveData.Goldensanity > 0)
            {
                table.AddColumn(new IconCell("CollabUtils2/silver_strawberry", COL_SILVER_WIDTH));
            }

            if (SJArchipelagoModule.SaveData.Catsanity > 0)
            {
                table.AddColumn(new IconCell("SJArchipelago/cat", COL_CAT_WIDTH));
            }
        }

        public override void Redraw(VirtualRenderTarget buffer) {
            base.Redraw(buffer);
            Draw.SpriteBatch.Begin();
            table.Render(new Vector2(60f, 20f));
            Draw.SpriteBatch.End();
        }
    }
}