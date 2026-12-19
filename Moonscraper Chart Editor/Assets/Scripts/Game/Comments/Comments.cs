// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using MoonscraperEngine;
using MoonscraperChartEditor.Song;

/// <summary>
/// Keeps comments on this computer, in comments.json in Moonscraper's settings folder, never in the chart's files.
/// Each opened file (a .chart, a .mid or a .sng, by its full path) has an entry with each chart's comments, and every change is written at once.
/// A new chart keeps its comments in the editor until its first save. Saving to another file copies the open song's comments there, added to the
/// comments that file already has, and the old file keeps its own.
/// </summary>
public static class Comments
{
    [Serializable]
    class SavedComment
    {
        public string instrument;       // Song.Instrument name
        public string difficulty;       // Song.Difficulty name
        public uint tick;
        public string text;
    }

    [Serializable]
    class SavedFile
    {
        public string path;             // The file's full path, with its extension
        public float resolution;        // The song's resolution, which the ticks are in
        public List<SavedComment> comments = new List<SavedComment>();
    }

    [Serializable]
    class SavedFileList
    {
        public List<SavedFile> files = new List<SavedFile>();
    }

    // The charts in the Instrument menu's order, with the menu's names
    static readonly KeyValuePair<Song.Instrument, string>[] c_instrumentMenu =
    {
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.Guitar, "Guitar"),
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.GuitarCoop, "Guitar - Co-op"),
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.Bass, "Bass"),
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.Rhythm, "Rhythm"),
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.Drums, "Drums"),
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.Keys, "Keys"),
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.GHLiveGuitar, "GHLive Guitar"),
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.GHLiveBass, "GHLive Bass"),
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.GHLiveRhythm, "GHLive Rhythm"),
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.GHLiveCoop, "GHLive Coop"),
        new KeyValuePair<Song.Instrument, string>(Song.Instrument.GHLiveKeys, "GHLive Keys"),
    };

    static string s_filepath = string.Empty;
    static SavedFileList s_fileList = new SavedFileList();
    static string s_openFile = string.Empty;        // The open song's file, or empty if it hasn't been saved yet

    /// <summary>
    /// The open song's comments changed, or another song was opened.
    /// </summary>
    public static event Action changed;

    public static void Load(string filepath)
    {
        s_filepath = filepath;
        s_fileList = new SavedFileList();

        try
        {
            if (File.Exists(filepath))
                s_fileList = JsonUtility.FromJson<SavedFileList>(File.ReadAllText(filepath)) ?? s_fileList;
        }
        catch (Exception e)
        {
            Logger.LogException(e, "Unable to load comments");
        }
    }

    /// <summary>
    /// Adds the comments kept for the opened file to the song's charts, before the song is shown.
    /// </summary>
    /// <param name="path">The opened file, or empty for a new chart and an autosave</param>
    /// <param name="autosavePath">For an autosave being recovered: the comments saved with it, or null</param>
    public static void OpenSong(Song song, string path, string autosavePath = null)
    {
        s_openFile = path == string.Empty ? string.Empty : Path.GetFullPath(path);

        SavedFile saved = null;
        if (s_openFile == string.Empty && autosavePath != null)
        {
            // An autosave of a saved file goes on with that file's comments, which every change wrote. A new chart's autosave has its own.
            SavedFile autosave = ReadAutosave(autosavePath);
            if (autosave != null && string.IsNullOrEmpty(autosave.path))
                saved = autosave;
            else if (autosave != null)
                s_openFile = autosave.path;
        }

        if (s_openFile != string.Empty)
            saved = Find(s_openFile);

        if (saved != null)
            AddToSong(song, saved);

        Changed();
    }

    /// <summary>
    /// The open song is now saved at this path. Saving to another file copies its comments there, added to the comments that file already has.
    /// </summary>
    public static void SaveSongAs(Song song, string path)
    {
        string file = Path.GetFullPath(path);
        if (IsSameFile(file, s_openFile))
            return;

        SavedFile existing = Find(file);
        if (existing != null)
            AddToSong(song, existing);

        s_openFile = file;
        Record(song);
    }

    /// <summary>
    /// Writes the open song's comments, after any change to them. A song that hasn't been saved yet keeps them in the editor.
    /// </summary>
    public static void Record(Song song)
    {
        if (s_openFile != string.Empty)
        {
            s_fileList.files.RemoveAll(f => IsSameFile(f.path, s_openFile));

            SavedFile file = Collect(song, s_openFile);
            if (file.comments.Count > 0)
                s_fileList.files.Add(file);

            try
            {
                File.WriteAllText(s_filepath, JsonUtility.ToJson(s_fileList, true), Encoding.UTF8);
            }
            catch (Exception e)
            {
                Logger.LogException(e, "Unable to save comments");
            }
        }

        Changed();
    }

    /// <summary>
    /// The open song's comments as the autosave keeps them, so recovering a new chart's autosave brings its comments back.
    /// </summary>
    public static string GetAutosaveText(Song song)
    {
        return JsonUtility.ToJson(Collect(song, s_openFile), true);
    }

    static SavedFile ReadAutosave(string autosavePath)
    {
        try
        {
            if (File.Exists(autosavePath))
                return JsonUtility.FromJson<SavedFile>(File.ReadAllText(autosavePath));
        }
        catch (Exception e)
        {
            Logger.LogException(e, "Unable to read the autosave's comments");
        }

        return null;
    }

    static void Changed()
    {
        if (changed != null)
            changed();
    }

    static bool IsSameFile(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    static SavedFile Find(string file)
    {
        return s_fileList.files.Find(f => IsSameFile(f.path, file));
    }

    static SavedFile Collect(Song song, string path)
    {
        SavedFile file = new SavedFile() { path = path, resolution = song.resolution };
        foreach (var instrument in c_instrumentMenu)
        {
            foreach (Song.Difficulty difficulty in EnumX<Song.Difficulty>.Values)
            {
                foreach (Comment comment in song.GetChart(instrument.Key, difficulty).comments)
                {
                    file.comments.Add(new SavedComment() { instrument = instrument.Key.ToString(), difficulty = difficulty.ToString(), tick = comment.tick, text = comment.text });
                }
            }
        }

        return file;
    }

    // Adds the saved comments the song's charts don't have yet
    static void AddToSong(Song song, SavedFile saved)
    {
        HashSet<Chart> changedCharts = new HashSet<Chart>();
        foreach (SavedComment savedComment in saved.comments)
        {
            Song.Instrument instrument;
            Song.Difficulty difficulty;
            if (!Enum.TryParse(savedComment.instrument, out instrument) || !Enum.TryParse(savedComment.difficulty, out difficulty) || instrument == Song.Instrument.Unrecognised)
                continue;

            uint tick = saved.resolution > 0 ? TickFunctions.TickScaling(savedComment.tick, saved.resolution, song.resolution) : savedComment.tick;
            Comment comment = new Comment(tick, savedComment.text);
            Chart chart = song.GetChart(instrument, difficulty);
            if (SongObjectHelper.FindObjectPosition(comment, chart.chartObjects) != SongObjectHelper.NOTFOUND)
                continue;

            chart.Add(comment, false);
            changedCharts.Add(chart);
        }

        foreach (Chart chart in changedCharts)
        {
            chart.UpdateCache();
        }
    }

    /// <summary>
    /// Every chart of the song that can have comments, in the Instrument menu's order, Expert to Easy.
    /// </summary>
    public static IEnumerable<Chart> Charts(Song song)
    {
        foreach (var instrument in c_instrumentMenu)
        {
            foreach (Song.Difficulty difficulty in EnumX<Song.Difficulty>.Values)
            {
                yield return song.GetChart(instrument.Key, difficulty);
            }
        }
    }

    /// <summary>
    /// The number of comments on every chart of the song.
    /// </summary>
    public static int Count(Song song)
    {
        int count = 0;
        foreach (Chart chart in Charts(song))
        {
            count += chart.comments.Count;
        }

        return count;
    }

    /// <summary>
    /// Every chart's comments as one list to copy: "<artist> - <name>", with "Unknown Artist" and "Unknown Name" for what's missing,
    /// then each chart's name above its comments by time, each with its time in the Copied Time Format setting. Charts without comments are left out.
    /// </summary>
    public static string GetCopiedList(Song song)
    {
        const string lineEnding = "\n";
        StringBuilder list = new StringBuilder();

        string artist = song.iniProperties.Get("artist").Trim();
        string name = song.name.Trim();
        list.Append('"').Append(artist != string.Empty ? artist : "Unknown Artist").Append(" - ")
            .Append(name != string.Empty ? name : "Unknown Name").Append('"');

        foreach (var instrument in c_instrumentMenu)
        {
            foreach (Song.Difficulty difficulty in EnumX<Song.Difficulty>.Values)
            {
                Chart chart = song.GetChart(instrument.Key, difficulty);
                if (chart.comments.Count <= 0)
                    continue;

                list.Append(lineEnding + lineEnding);
                list.Append(difficulty.ToString() + " " + instrument.Value);
                foreach (Comment comment in chart.comments)
                {
                    float time = song.TickToTime(comment.tick, song.resolution);
                    list.Append(lineEnding + "- " + TimelineMovementController.FormatTime(time, Globals.gameSettings.copyTimePattern) + ": " + comment.text);
                }
            }
        }

        return list.ToString();
    }

    /// <summary>
    /// Text typed for a comment, as one line.
    /// </summary>
    public static string CleanText(string text)
    {
        return text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Trim();
    }
}
