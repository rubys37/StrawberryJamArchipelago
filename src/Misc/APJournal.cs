using Microsoft.Xna.Framework;
using Monocle;
using System;
using System.Collections.Generic;
using System.Linq;
using Celeste.Mod.CollabUtils2.UI;
using Celeste.Mod.SJArchipelago.Items;
using Celeste.Mod.SJArchipelago.Locations;
using Celeste.Mod.SJArchipelago.Maps;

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
    private static string ModdedCollabID = "StrawberryJam2021";

    public static void Load()
    {
        CU2JournalImports.RemoveJournalEditor(ModdedCollabID);
        CU2JournalImports.AddJournalEditor(ModdedCollabID, RecreateJournal);
    }
    
    public static void Unload()
    {
        CU2JournalImports.RemoveJournalEditor(ModdedCollabID);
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
        
        var cover = journal.Pages[0];
        journal.Pages.Clear();
        journal.Pages.Add(cover);
        journal.Pages.AddRange(APMapJournalPage.GenerateMapPages(journal, levelSet, showOnlyDiscovered));
        if (SJArchipelagoModule.SaveData.Catsanity > 0)
        {
            journal.Pages.Add(APLobbyJournalPage.GeneratePage(journal));
        }

        if (SJArchipelagoModule.SaveData.Gymsanity > 0)
        {
            // add in gym page call here
        }
    }

    public class APLobbyJournalPage : OuiJournalPage
    {
        private const float COL_LOCATION_WIDTH = 420F;
        private const float COL_STATUS_WIDTH = 128f;
        private Table table;
        
        // sue me
        private static void AddCellFromStatus(Row row, LocationStatus status, float width, string icon) => 
            APMapJournalPage.AddMapCellFromStatus(row, status, width, icon);
        
        public APLobbyJournalPage(OuiJournal journal) : base(journal) 
        {
            // Column 1: Map Name/Location Name
            // Column 2: Location Status
            
            PageTexture = "page";
            
            table = new Table()
                .AddColumn(new TextCell(Dialog.Clean("lobby_cats"), new Vector2(0f, 0.5f), 1f, Color.Black * 0.7f, COL_LOCATION_WIDTH))
                .AddColumn(new IconCell("SJArchipelago/gorp", COL_STATUS_WIDTH));
        }

        public static APLobbyJournalPage GeneratePage(OuiJournal journal)
        {
            APLobbyJournalPage page = new(journal);
            var enabledLobbys = MapHandler.MapData.Values.Where(
                value => value.Lobby && SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(value.SID));
            var mapDataList = enabledLobbys.ToList();
            mapDataList.Sort((a, b) => (int)(a.Difficulty - b.Difficulty));
            foreach (var lobby in mapDataList)
            {
                Row row = page.table.AddRow();

                row.Add(new TextCell(lobby.Name, new Vector2(0f, 0.5f), 0.7f, Color.Black * 0.7f, COL_LOCATION_WIDTH));
                row.Add(new EmptyCell(128f));

                var locationsList = LocationHandler.LocationData.Values.Where(value => value.MapSID == lobby.SID);
                foreach (var location in locationsList)
                {
                    row = page.table.AddRow();
                    row.Add(new TextCell(location.Name, new Vector2(1f, 0.5f), 0.6f, Color.Black * 0.6f, COL_STATUS_WIDTH));
                    AddCellFromStatus(row, location.Status, COL_STATUS_WIDTH,"SJArchipelago/gorp");
                }
                
                page.table.AddRow();
            }
            
            return page;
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
                    Where(value => value.Difficulty == difficulty);
                AddMapRows(currentPage, difficultyMapDatas.ToList());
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

                if (!mapData.MainMap)
                {
                    // this skips gyms, pretty much.
                    continue;
                }
                
                var row = page.table.AddRow();

                var mapName = mapData.Name;
                row.Add(new TextCell(mapName, new Vector2(1f, 0.5f), 0.6f, page.TextColor)).Add(null);

                AreaData areaData = AreaData.Get(mapSID);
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
                
                var heartTexture = MTN.Journal.Has("CollabUtils2Hearts/" + ModdedCollabID + "/" + levelSet) ? "CollabUtils2Hearts/" + ModdedCollabID + "/" + levelSet : "heartgem0";
                AddMapCellFromStatus(row, clearLocation.Status, COL_CLEAR_WIDTH, heartTexture);
                
                
                // SECTION 2: STRAWBERRY HANDLING
                var berryLocationList = locations.Where(value => value.Berry).ToList();
                
                var berryStatus = new LocationStatus[5];
                foreach (var berryLocation in berryLocationList)
                {
                    if (berryLocation.BerryNumber != -1)
                    {
                        berryStatus[berryLocation.BerryNumber - 1] = berryLocation.Status;
                    }
                }

                foreach (var status in berryStatus)
                {
                    AddMapCellFromStatus(row, status, COL_BERRY_WIDTH, "strawberry");
                }
                
                
                // SECTION 3: SILVERS/GOLDENS
                if (SJArchipelagoModule.SaveData.Silversanity > 0 || SJArchipelagoModule.SaveData.Goldensanity > 0)
                {
                    var deathlessBerryLocation = locations.FirstOrDefault(value => value.Silver > 0 || value.Golden > 0);
                    if (deathlessBerryLocation != null)
                    {
                        var icon = deathlessBerryLocation.Silver > 0 ? "CollabUtils2/silver_strawberry" : "CollabUtil2/golden_strawberry";
                        AddMapCellFromStatus(row, deathlessBerryLocation.Status, COL_SILVER_WIDTH, icon);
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
                    foreach (var catLocation in catLocationList)
                    {
                        // i don't know what i'm doing with my sad pathetic life
                        // i'm creating peak :3
                        // in logic has the highest priority
                        if ((catLocationStatus is LocationStatus.OutOfLogic or LocationStatus.Checked or null) && catLocation.Status is LocationStatus.InLogic)
                        {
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
                    AddMapCellFromStatus(row, catLocationStatus ?? LocationStatus.Unavailable, COL_CAT_WIDTH);
                    
                }
            }
        }

        public static void AddMapCellFromStatus(Row row, LocationStatus status, float width, string icon="SJArchipelago/dot_green")
        {
            switch (status)
            {
                case LocationStatus.OutOfLogic:
                    row.Add(new IconCell("dot"));
                    break;
                case LocationStatus.InLogic:
                    row.Add(new IconCell("SJArchipelago/dot_orange", width));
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

            if (!MapData.DifficultyToDifficultyStr.TryGetValue(difficulty, out var difficultyStr))
            {
                return;
            }

            var levelSet = MapData.DifficultyToLevelSet[difficulty];
            var clearIcon = MTN.Journal.Has("CollabUtils2Hearts/" + ModdedCollabID + "/" + levelSet) ? "CollabUtils2Hearts/" + ModdedCollabID + "/" + levelSet : "heartgem0";
            table = new Table()
                .AddColumn(new TextCell(Dialog.Clean(difficultyStr), new Vector2(0f, 0.5f), 1f, Color.Black * 0.7f, 420f))
                .AddColumn(new EmptyCell(0f))
                .AddColumn(new EmptyCell(COL_ICON_WIDTH)) // icon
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
                // TODO: get actual icons for this option
                table.AddColumn(new TextCell("cats", new Vector2(0.5f, 0.5f), 0.6f, Color.Black * 0.7f, COL_CAT_WIDTH));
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