using Microsoft.Xna.Framework;
using Monocle;
using System;
using System.Collections.Generic;
using System.Linq;
using Celeste.Mod.CollabUtils2.UI;
using Celeste.Mod.SJArchipelago.Locations;
using Celeste.Mod.SJArchipelago.MapMods;

// using ModInteropImportGenerator;

namespace Celeste.Mod.SJArchipelago.Misc;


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

    private static Dictionary<long, string> DifficultyToDifficultyStr = new()
    {
        { 1, "beginner_green" },
        { 2, "beginner_yellow" },
        { 3, "beginner_red" },
        { 4, "intermediate_green" },
        { 5, "intermediate_yellow" },
        { 6, "intermediate_red" },
        { 7, "advanced_green" },
        { 8, "advanced_yellow" },
        { 9, "advanced_red" },
        { 10, "expert_green" },
        { 11, "expert_yellow" },
        { 12, "expert_red" },
        { 13, "grandmaster_green" },
        { 14, "grandmaster_yellow" },
        { 15, "grandmaster_red" },
        { 16, "grandmaster_cracked_red" }
    };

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
        var cover = journal.Pages[0];
        journal.Pages.Clear();
        journal.Pages.Add(cover);
        journal.Pages.AddRange(APJournalPage.GenerateMapPages(journal, levelSet, showOnlyDiscovered));
    }
    
    public class APJournalPage : OuiJournalPage
    {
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

        public static List<APJournalPage> GenerateMapPages(OuiJournal journal, string levelSet, bool showOnlyDiscovered)
        {
            List<APJournalPage> pages = new();
            APJournalPage currentPage;
            foreach (var difficulty in SJArchipelagoModule.SaveData.EnabledDifficulties)
            {
                currentPage = new APJournalPage(journal, difficulty);
                pages.Add(currentPage);
                var difficultyMapSIDs = MapEntranceMod.MapData.Values.
                    Where(value => (long)value["Difficulty"] == difficulty)
                    .Select(value => (string)value["Map SID"]);
                AddRows(currentPage, difficultyMapSIDs.ToList());
            }
            return pages;
        }

        public static void AddRows(APJournalPage page, List<string> maps)
        {
            foreach (var mapEntranceSID in maps)
            {
                if (!SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(mapEntranceSID))
                {
                    continue;
                }

                if (!SJArchipelagoModule.SaveData.MapSwapMappings.TryGetValue(mapEntranceSID, out var mapSID))
                {
                    mapSID = mapEntranceSID;
                }
                
                if (!MapEntranceMod.MapData.TryGetValue(mapEntranceSID, out var mapData))
                {
                    continue;
                }

                if (!(bool)mapData["Main Map"])
                {
                    continue;
                }
                
                var row = page.table.AddRow();

                var mapName = (string)MapEntranceMod.MapData[mapSID]["Stylized Map Name"];
                row.Add(new TextCell(mapName, new Vector2(1f, 0.5f), 0.6f, page.TextColor)).Add(null);

                AreaData areaData = AreaData.Get(mapSID);
                row.Add(new IconCellFromGui(GFX.Gui.Has(areaData.Icon) ? areaData.Icon : "areas/null", 60f, 50f)).Add(null);
                
                var locations = LocationHandler.LocationData.Where(kv => kv.Key.StartsWith(mapName));
                var clearLocationList = locations.Where(kv => (bool)kv.Value["Clear"]).ToList();
                var clearLocation = clearLocationList.FirstOrDefault();
                if (clearLocation.Key == null)
                {
                    // i dont really know how this would be true.
                    continue;
                }

                var apWorldID = (long)clearLocation.Value["APWorld ID"];
                if (SJArchipelagoModule.SaveData.CheckedLocations.Contains(apWorldID))
                {
                    string heartTexture = MTN.Journal.Has("CollabUtils2Hearts/" + ModdedCollabID) ? "CollabUtils2Hearts/" + ModdedCollabID : "heartgem0";
                    row.Add(new IconCell(heartTexture));
                }
                else
                {
                    row.Add(new IconCell("dot"));
                }
            }
        }

        public APJournalPage(OuiJournal journal, long difficulty)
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
            // Column 12: Cat
            PageTexture = "page";

            if (!DifficultyToDifficultyStr.TryGetValue(difficulty, out var difficultyStr))
            {
                return;
            }
            
            table = new Table()
                .AddColumn(new TextCell(Dialog.Clean(difficultyStr), new Vector2(0f, 0.5f), 1f, Color.Black * 0.7f, 420f))
                .AddColumn(new EmptyCell(0f))
                .AddColumn(new EmptyCell(64f)) // icon
                .AddColumn(new EmptyCell(0f))
                .AddColumn(new EmptyCell(64f)) // clear
                .AddColumn(new IconCell("strawberry", 64f)) // b1
                .AddColumn(new EmptyCell(64f)) // b2
                .AddColumn(new EmptyCell(64f)) // b3
                .AddColumn(new EmptyCell(64f)) // b4
                .AddColumn(new EmptyCell(64f)); // b5

            if (SJArchipelagoModule.SaveData.Silversanity > 0 || SJArchipelagoModule.SaveData.Goldensanity > 0)
            {
                table.AddColumn(new IconCell("CollabUtils2/silver_strawberry", 64f));
            }

            if (SJArchipelagoModule.SaveData.Catsanity > 0)
            {
                // TODO: get actual icons for these options
                table.AddColumn(new IconCell("dot", 64f));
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