// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using MoonscraperEngine;
using MoonscraperChartEditor.Song;

/// <summary>
/// Mutes and solos the song's audio while charting, as Audacity's Mute and Solo buttons do, without changing the volume settings.
/// When any audio is soloed, only soloed audio plays. Soloing audio unmutes it, and muting soloed audio silences it.
/// Each chart remembers its own Mute and Solo in Moonscraper's settings folder, not in the chart: opening a chart brings back the Mute and Solo it had when it was last open,
/// and a chart opened for the first time starts with everything playing. A new chart starts with the Mute and Solo the user saved for new charts, or everything playing if none were saved.
/// </summary>
public static class StemMute
{
    static readonly bool[] s_muted = new bool[EnumX<Song.AudioInstrument>.Count];
    static readonly bool[] s_soloed = new bool[EnumX<Song.AudioInstrument>.Count];

    [Serializable]
    class ChartStemMute
    {
        public string chart;                                        // The chart's path without its extension
        public List<string> muted = new List<string>();             // Audio instrument names
        public List<string> soloed = new List<string>();
    }

    [Serializable]
    class ChartStemMuteList
    {
        public List<ChartStemMute> charts = new List<ChartStemMute>();
    }

    static string s_filepath = string.Empty;
    // Another editor saving its own chart must not overwrite the defaults.
    static string NewChartPath { get { return Path.ChangeExtension(s_filepath, "defaults.json"); } }
    static ChartStemMuteList s_chartList = new ChartStemMuteList();
    static string s_chart = string.Empty;       // The open chart, or empty if it hasn't been saved yet

    public static void Load(string filepath)
    {
        s_filepath = filepath;
        s_chartList = new ChartStemMuteList();

        try
        {
            if (File.Exists(filepath))
                s_chartList = JsonUtility.FromJson<ChartStemMuteList>(File.ReadAllText(filepath)) ?? s_chartList;
        }
        catch (Exception e)
        {
            Logger.LogException(e, "Unable to load Mute and Solo");
        }
    }

    /// <summary>
    /// Brings back the Mute and Solo the chart had when it was last open. A chart opened for the first time starts with everything playing,
    /// and so does an opened file that a save wouldn't go back to, as a .mid or a recovered autosave (an empty path).
    /// </summary>
    public static void OpenChart(string chartPath)
    {
        s_chart = GetChartKey(chartPath);
        ChartStemMute saved = s_chart == string.Empty ? null : s_chartList.charts.Find(c => IsSameChart(c.chart, s_chart));
        SetCurrent(saved ?? new ChartStemMute());
    }

    /// <summary>
    /// Starts a new chart with the Mute and Solo saved for new charts. Changing them in the chart leaves the ones saved for new charts as they are.
    /// </summary>
    public static void StartNewChart()
    {
        s_chart = string.Empty;
        ChartStemMute defaults = null;
        try
        {
            if (File.Exists(NewChartPath))
                defaults = JsonUtility.FromJson<ChartStemMute>(File.ReadAllText(NewChartPath));
        }
        catch (Exception e)
        {
            Logger.LogException(e, "Unable to load Mute and Solo defaults");
        }
        SetCurrent(defaults ?? new ChartStemMute());
    }

    /// <summary>
    /// Saves the current Mute and Solo for new charts to start with. With nothing muted or soloed, new charts start with everything playing.
    /// </summary>
    /// <returns>Whether the defaults were saved to the settings folder.</returns>
    public static bool SaveForNewCharts()
    {
        return Save(NewChartPath, GetCurrent(string.Empty));
    }

    static void SetCurrent(ChartStemMute chartMute)
    {
        foreach (Song.AudioInstrument audio in EnumX<Song.AudioInstrument>.Values)
        {
            s_muted[(int)audio] = chartMute.muted != null && chartMute.muted.Contains(audio.ToString());
            s_soloed[(int)audio] = chartMute.soloed != null && chartMute.soloed.Contains(audio.ToString());
        }
    }

    static ChartStemMute GetCurrent(string chart)
    {
        ChartStemMute chartMute = new ChartStemMute() { chart = chart };
        foreach (Song.AudioInstrument audio in EnumX<Song.AudioInstrument>.Values)
        {
            if (s_muted[(int)audio])
                chartMute.muted.Add(audio.ToString());

            if (s_soloed[(int)audio])
                chartMute.soloed.Add(audio.ToString());
        }

        return chartMute;
    }

    /// <summary>
    /// The open chart is now saved at this path: its Mute and Solo are remembered for that chart from now on, including those set before it was first saved.
    /// </summary>
    public static void SaveChartAs(string chartPath)
    {
        string chart = GetChartKey(chartPath);
        if (IsSameChart(chart, s_chart))
            return;

        s_chart = chart;
        Record();
    }

    // A chart saved in another format, as a .mid saved as a .chart, is the same chart
    static string GetChartKey(string chartPath)
    {
        if (chartPath == string.Empty)
            return string.Empty;

        chartPath = Path.GetFullPath(chartPath);
        return Path.Combine(Path.GetDirectoryName(chartPath), Path.GetFileNameWithoutExtension(chartPath));
    }

    static bool IsSameChart(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Remembers the open chart's Mute and Solo, or forgets the chart if it has none.
    /// </summary>
    static void Record()
    {
        if (s_chart == string.Empty)
            return;

        bool changed = s_chartList.charts.RemoveAll(c => IsSameChart(c.chart, s_chart)) > 0;

        ChartStemMute chartMute = GetCurrent(s_chart);
        if (chartMute.muted.Count > 0 || chartMute.soloed.Count > 0)
        {
            s_chartList.charts.Add(chartMute);
            changed = true;
        }

        if (changed)
            Save(s_filepath, s_chartList);
    }

    static bool Save(string path, object settings)
    {
        try
        {
            File.WriteAllText(path, JsonUtility.ToJson(settings, true), System.Text.Encoding.UTF8);
            return true;
        }
        catch (Exception e)
        {
            Logger.LogException(e, "Unable to save Mute and Solo");
            return false;
        }
    }

    public static bool IsMuted(Song.AudioInstrument audio)
    {
        return s_muted[(int)audio];
    }

    public static bool IsSoloed(Song.AudioInstrument audio)
    {
        return s_soloed[(int)audio];
    }

    public static void ToggleMute(Song.AudioInstrument audio)
    {
        s_muted[(int)audio] = !s_muted[(int)audio];
        Record();
    }

    /// <summary>
    /// Unsolos this audio if it's soloed. Otherwise solos only this audio, and unmutes it so it plays.
    /// </summary>
    /// <param name="keepOthers">Keep other audio soloed too, as Shift-clicking Solo does in Audacity</param>
    public static void ToggleSolo(Song.AudioInstrument audio, bool keepOthers)
    {
        if (s_soloed[(int)audio])
        {
            s_soloed[(int)audio] = false;
            Record();
            return;
        }

        if (!keepOthers)
        {
            for (int i = 0; i < s_soloed.Length; ++i)
            {
                s_soloed[i] = false;
            }
        }

        s_soloed[(int)audio] = true;
        s_muted[(int)audio] = false;
        Record();
    }

    public static bool IsSilenced(Song.AudioInstrument audio)
    {
        if (s_muted[(int)audio])
            return true;

        foreach (bool soloed in s_soloed)
        {
            if (soloed)
                return !s_soloed[(int)audio];
        }

        return false;
    }

    /// <summary>
    /// The volume to play this audio at, given its volume setting.
    /// </summary>
    public static float GetVolume(Song.AudioInstrument audio, float volume)
    {
        return IsSilenced(audio) ? 0 : volume;
    }
}
