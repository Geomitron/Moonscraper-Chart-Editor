// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

// Chart file format specifications- https://docs.google.com/document/d/1v2v0U-9HQ5qHeccpExDOLJ5CMPZZ3QytPmAG5WF0Kzs/edit?usp=sharing

using System.Collections;
using System.Collections.Generic;
using System.IO;
using System;
using UnityEngine;
using System.Linq;
using System.Text;
using MoonscraperEngine;

namespace MoonscraperChartEditor.Song.IO
{
    public class ChartWriter
    {
        string path;
        ExportOptions.Format format = ExportOptions.Format.Chart;

        public ChartWriter(string path)
        {
            this.path = path;
        }

        static readonly string s_chartSectionHeaderFormat = "[{0}]" + Globals.LINE_ENDING + "{{" + Globals.LINE_ENDING;
        static readonly string s_chartSectionFooter = "}" + Globals.LINE_ENDING;
        static readonly string s_chartHeaderSong = string.Format(s_chartSectionHeaderFormat, "Song");
        static readonly string s_chartHeaderSyncTrack = string.Format(s_chartSectionHeaderFormat, "SyncTrack");
        static readonly string s_chartHeaderEvents = string.Format(s_chartSectionHeaderFormat, "Events");
        static readonly string s_chartHeaderTrackFormat = "[{0}{1}]" + Globals.LINE_ENDING + "{{" + Globals.LINE_ENDING;

        // Bi-directional dict lookups
        static readonly IReadOnlyDictionary<Song.Instrument, string> c_instrumentToStrLookup = ChartIOHelper.c_instrumentStrToEnumLookup.ToDictionary((i) => i.Value, (i) => i.Key);
        static readonly IReadOnlyDictionary<Song.Difficulty, string> c_difficultyToTrackNameLookup = ChartIOHelper.c_trackNameToTrackDifficultyLookup.ToDictionary((i) => i.Value, (i) => i.Key);

        static readonly IReadOnlyDictionary<int, int> c_guitarNoteToSaveNumberLookup = ChartIOHelper.c_guitarNoteNumLookup.ToDictionary((i) => i.Value, (i) => i.Key);
        static readonly IReadOnlyDictionary<int, int> c_ghlNoteToSaveNumberLookup = ChartIOHelper.c_ghlNoteNumLookup.ToDictionary((i) => i.Value, (i) => i.Key);
        static readonly IReadOnlyDictionary<Note.Flags, int> c_guitarFlagToNumLookup = ChartIOHelper.c_guitarFlagNumLookup.ToDictionary((i) => i.Value, (i) => i.Key);
        public static readonly IReadOnlyDictionary<int, int> c_drumNoteToSaveNumberLookup = ChartIOHelper.c_drumNoteNumLookup.ToDictionary((i) => i.Value, (i) => i.Key);

        public static readonly IReadOnlyDictionary<int, int> c_drumNoteAccentSaveLookup = new Dictionary<int, int>()
        {
            // { (int)Note.DrumPad.Kick       , ChartIOHelper.c_drumsAccentOffset + 0 },  // Reserved for kick accents, if those ever become a thing
            { (int)Note.DrumPad.Red       , ChartIOHelper.c_drumsAccentOffset + 1 },
            { (int)Note.DrumPad.Yellow    , ChartIOHelper.c_drumsAccentOffset + 2 },
            { (int)Note.DrumPad.Blue      , ChartIOHelper.c_drumsAccentOffset + 3 },
            { (int)Note.DrumPad.Orange    , ChartIOHelper.c_drumsAccentOffset + 4 },
            { (int)Note.DrumPad.Green     , ChartIOHelper.c_drumsAccentOffset + 5 },
        };

        public static readonly IReadOnlyDictionary<int, int> c_drumNoteGhostSaveLookup = new Dictionary<int, int>()
        {
            // { (int)Note.DrumPad.Kick       , ChartIOHelper.c_drumsGhostOffset + 0 },  // Reserved for kick ghosts, if those ever become a thing
            { (int)Note.DrumPad.Red       , ChartIOHelper.c_drumsGhostOffset + 1 },
            { (int)Note.DrumPad.Yellow    , ChartIOHelper.c_drumsGhostOffset + 2 },
            { (int)Note.DrumPad.Blue      , ChartIOHelper.c_drumsGhostOffset + 3 },
            { (int)Note.DrumPad.Orange    , ChartIOHelper.c_drumsGhostOffset + 4 },
            { (int)Note.DrumPad.Green     , ChartIOHelper.c_drumsGhostOffset + 5 },
        };

        delegate void WriteAudioStreamSaveString(Song.AudioInstrument audio, string saveFormat);

        public class ErrorReport
        {
            StringBuilder errorList = new StringBuilder();
            StringBuilder warningList = new StringBuilder();

            public ChartIOHelper.FileSubType resultantFileType = ChartIOHelper.FileSubType.Default;
            public bool hasNonErrorFileTypeRelatedErrors { get; private set; }

            public string GetFullReport()
            {
                return errorList.ToString() + "\n" + warningList.ToString();
            }

            public bool HasErrors => errorList.Length > 0;
            public bool HasErrorsOrWarnings => warningList.Length > 0;

            public void AddError(string message, bool isFileTypeChangeFlag = false)
            {
                errorList.AppendLine(message);

                if (!isFileTypeChangeFlag)
                {
                    hasNonErrorFileTypeRelatedErrors = true;
                }
            }

            public void AddWarning(string message, bool isFileTypeChangeFlag = false)
            {
                warningList.AppendLine(message);

                if (!isFileTypeChangeFlag)
                {
                    hasNonErrorFileTypeRelatedErrors = true;
                }
            }
        }

        // Link the method with which we should write our objects out with
        struct SongObjectWriteParameters
        {
            private Song.Instrument m_instrument;

            public uint scaledTick;
            public float resolutionScaleRatio;
            public ChartIOHelper.TrackLoadType trackLoadType { get; private set; }
            public Song.Instrument instrument
            {
                get { return m_instrument; }
                set 
                { 
                    m_instrument = value;

                    ChartIOHelper.TrackLoadType instrumentParsingType;
                    if (!ChartIOHelper.c_instrumentParsingTypeLookup.TryGetValue(instrument, out instrumentParsingType))
                    {
                        instrumentParsingType = ChartIOHelper.TrackLoadType.Guitar;
                    }

                    trackLoadType = instrumentParsingType;
                }
            }
            public Song.Difficulty difficulty;
            public ExportOptions exportOptions;
            public ErrorReport errorReport;
        }

        delegate void AppendSongObjectData(SongObject so, in SongObjectWriteParameters writeParameters, StringBuilder output);
        static readonly Dictionary<SongObject.ID, AppendSongObjectData> c_songObjectWriteFnLookup = new Dictionary<SongObject.ID, AppendSongObjectData>()
        {
            { SongObject.ID.BPM, AppendBpmData },
            { SongObject.ID.TimeSignature, AppendTsData },
            { SongObject.ID.Event, AppendEventData },
            { SongObject.ID.Section, AppendSectionData },
            { SongObject.ID.Starpower, AppendStarpowerData },
            { SongObject.ID.DrumRoll, AppendDrumRollData },
            { SongObject.ID.ChartEvent, AppendChartEventData },
            { SongObject.ID.Note, AppendNoteData },
        };

        public void Write(Song song, ExportOptions exportOptions, out ErrorReport errorReport)
        {
            string saveString = CreateChartText(song, exportOptions, out errorReport);

            try
            {
                // Save to file
                if (errorReport.resultantFileType == ChartIOHelper.FileSubType.MoonscraperPropriety || exportOptions.format == ExportOptions.Format.Msce)
                {
                    // Rename the file to the correct file type
                    path = Path.ChangeExtension(path, MsceIOHelper.FileExtention);
                }

                File.WriteAllBytes(path, ChartBytes(song, saveString));
            }
            catch (Exception e)
            {
                Logger.LogException(e, "Error when writing text to file");
            }
        }

        /// <summary>
        /// The bytes Write saves for a song's chart text, for writing a chart somewhere other than its own file too, such as into a .sng:
        /// the file the song was opened from when the text is that file's, else <see cref="EncodeChartText"/>.
        /// </summary>
        public static byte[] ChartBytes(Song song, string chartText)
        {
            if (song.openedChartBytes != null && chartText == OpenedChartText(song.openedChartBytes))
                return song.openedChartBytes;

            return EncodeChartText(chartText);
        }

        /// <summary>
        /// A chart's text in UTF-8, with the byte order mark Moonscraper writes.
        /// </summary>
        public static byte[] EncodeChartText(string chartText)
        {
            byte[] preamble = System.Text.Encoding.UTF8.GetPreamble();
            byte[] text = System.Text.Encoding.UTF8.GetBytes(chartText);
            byte[] contents = new byte[preamble.Length + text.Length];
            Buffer.BlockCopy(preamble, 0, contents, 0, preamble.Length);
            Buffer.BlockCopy(text, 0, contents, preamble.Length, text.Length);
            return contents;
        }

        /// <summary>
        /// The song as .chart text. The error report's resultantFileType says if it can only be saved as .msce.
        /// </summary>
        public string CreateChartText(Song song, ExportOptions exportOptions, out ErrorReport errorReport)
        {
            song.UpdateCache();

            if (Path.GetExtension(path) == MsceIOHelper.FileExtention)
            {
                Debug.Assert(exportOptions.format == ExportOptions.Format.Chart || exportOptions.format == ExportOptions.Format.Msce);
                exportOptions.format = ExportOptions.Format.Msce;
            }

            errorReport = new ErrorReport();
            string saveString = string.Empty;

            try
            {
                // Song properties
                saveString += s_chartHeaderSong;
                saveString += GetPropertiesStringWithoutAudio(song, exportOptions);

                WriteAudioStreamSaveString WriteSaveAudioString = (audio, saveFormat) =>
                {
                    string audioString;
                    string audioLocation = song.GetAudioLocation(audio);

                    if (audioLocation != string.Empty && Path.GetDirectoryName(audioLocation).Replace("\\", "/") == Path.GetDirectoryName(path).Replace("\\", "/"))
                        audioString = Path.GetFileName(audioLocation);
                    else
                        audioString = audioLocation;

                    if (!string.IsNullOrEmpty(audioString))
                        saveString += string.Format(saveFormat, audioString);
                };

                // Song audio
                if (exportOptions.writeAudioLocations)
                {
                    WriteSaveAudioString(Song.AudioInstrument.Song, ChartIOHelper.MetaData.musicStream.saveFormat);
                    WriteSaveAudioString(Song.AudioInstrument.Guitar, ChartIOHelper.MetaData.guitarStream.saveFormat);
                    WriteSaveAudioString(Song.AudioInstrument.Bass, ChartIOHelper.MetaData.bassStream.saveFormat);
                    WriteSaveAudioString(Song.AudioInstrument.Rhythm, ChartIOHelper.MetaData.rhythmStream.saveFormat);
                    WriteSaveAudioString(Song.AudioInstrument.Keys, ChartIOHelper.MetaData.keysStream.saveFormat);
                    WriteSaveAudioString(Song.AudioInstrument.Drum, ChartIOHelper.MetaData.drumStream.saveFormat);
                    WriteSaveAudioString(Song.AudioInstrument.Drums_2, ChartIOHelper.MetaData.drum2Stream.saveFormat);
                    WriteSaveAudioString(Song.AudioInstrument.Drums_3, ChartIOHelper.MetaData.drum3Stream.saveFormat);
                    WriteSaveAudioString(Song.AudioInstrument.Drums_4, ChartIOHelper.MetaData.drum4Stream.saveFormat);
                    WriteSaveAudioString(Song.AudioInstrument.Vocals, ChartIOHelper.MetaData.vocalStream.saveFormat);
                    WriteSaveAudioString(Song.AudioInstrument.Crowd, ChartIOHelper.MetaData.crowdStream.saveFormat);
                }

                saveString += s_chartSectionFooter;
            }
            catch (System.Exception e)
            {
                string error = Logger.LogException(e, "Error with saving song properties");
                errorReport.AddError(error);

                saveString = string.Empty;  // Clear all the song properties because we don't want braces left open, which will screw up the loading of the chart
            }

            // SyncTrack
            {
                saveString += s_chartHeaderSyncTrack;
                if (exportOptions.tickOffset > 0)
                {
                    List<SongObject> defaultsList = new List<SongObject>()
                {
                    new BPM(), new TimeSignature()
                };

                    saveString += GetSaveString(song, defaultsList, exportOptions, errorReport);
                }

                saveString += GetSaveString(song, song.syncTrack, exportOptions, errorReport);
                saveString += s_chartSectionFooter;
            }

            // Events
            {
                saveString += s_chartHeaderEvents;
                saveString += GetSaveString(song, song.eventsAndSections, exportOptions, errorReport);
                saveString += s_chartSectionFooter;
            }

            // Charts      
            foreach (Song.Instrument instrument in EnumX<Song.Instrument>.Values)
            {
                string instrumentSaveString = string.Empty;
                if (!c_instrumentToStrLookup.TryGetValue(instrument, out instrumentSaveString))
                {
                    continue;
                }

                foreach (Song.Difficulty difficulty in EnumX<Song.Difficulty>.Values)
                {
                    string difficultySaveString = difficulty.ToString();
                    if (!c_difficultyToTrackNameLookup.TryGetValue(difficulty, out difficultySaveString))
                    {
                        Debug.Assert(false, "Unable to find string for difficulty " + difficulty.ToString());
                        continue;
                    }

                    string chartString = GetSaveString(song, song.GetChart(instrument, difficulty).chartObjects, exportOptions, errorReport, instrument);

                    if (chartString == string.Empty)
                    {
                        if (exportOptions.copyDownEmptyDifficulty)
                        {
                            Song.Difficulty chartDiff = difficulty;
                            bool exit = false;
                            while (chartString == string.Empty)
                            {
                                switch (chartDiff)
                                {
                                    case (Song.Difficulty.Easy):
                                        chartDiff = Song.Difficulty.Medium;
                                        break;
                                    case (Song.Difficulty.Medium):
                                        chartDiff = Song.Difficulty.Hard;
                                        break;
                                    case (Song.Difficulty.Hard):
                                        chartDiff = Song.Difficulty.Expert;
                                        break;
                                    case (Song.Difficulty.Expert):
                                    default:
                                        exit = true;
                                        break;
                                }

                                chartString = GetSaveString(song, song.GetChart(instrument, chartDiff).chartObjects, exportOptions, errorReport, instrument, chartDiff);

                                if (exit)
                                    break;
                            }

                            if (exit)
                                continue;
                        }
                        else
                            continue;

                    }

                    saveString += string.Format(s_chartHeaderTrackFormat, difficultySaveString, instrumentSaveString);
                    saveString += chartString;
                    saveString += s_chartSectionFooter;
                }
            }

            // Unrecognised charts
            foreach (Chart chart in song.unrecognisedCharts)
            {
                string chartString = GetSaveString(song, chart.chartObjects, exportOptions, errorReport, Song.Instrument.Unrecognised);

                saveString += string.Format(s_chartSectionHeaderFormat, chart.name);
                saveString += chartString;
                saveString += s_chartSectionFooter;
            }

            // The autosave's [Song] section has the audio files, which recovering the song needs
            if (!exportOptions.writeAudioLocations)
                saveString = KeepOpenedChart(saveString, song.openedChartBytes);

            return saveString;
        }

        // Games and leaderboards identify a chart by its file's hash, so leaving metadata out of [Song] mustn't change a chart file
        // that wouldn't change otherwise: if everything after [Song] is as the song was opened, the chart is written as it was opened.
        static string KeepOpenedChart(string chartText, byte[] openedChartBytes)
        {
            if (openedChartBytes == null)
                return chartText;

            string openedChartText = OpenedChartText(openedChartBytes);
            int bodyStart = SongSectionEnd(chartText);
            int openedBodyStart = SongSectionEnd(openedChartText);
            int bodyLength = chartText.Length - bodyStart;
            if (bodyStart < 0 || openedBodyStart < 0 || openedChartText.Length - openedBodyStart != bodyLength)
                return chartText;

            return string.CompareOrdinal(chartText, bodyStart, openedChartText, openedBodyStart, bodyLength) == 0 ? openedChartText : chartText;
        }

        // A chart file's text, read as ChartReader reads it
        static string OpenedChartText(byte[] contents)
        {
            using (StreamReader sr = new StreamReader(new MemoryStream(contents), Encoding.UTF8, true))
                return sr.ReadToEnd();
        }

        // Where the text after a chart's [Song] section starts, or -1 if the chart doesn't start with one as Moonscraper writes it
        static int SongSectionEnd(string chartText)
        {
            if (!chartText.StartsWith(s_chartHeaderSong, StringComparison.Ordinal))
                return -1;

            string footerLine = Globals.LINE_ENDING + s_chartSectionFooter;
            int footer = chartText.IndexOf(footerLine, s_chartHeaderSong.Length - Globals.LINE_ENDING.Length, StringComparison.Ordinal);
            return footer < 0 ? -1 : footer + footerLine.Length;
        }

        // song.ini holds the song's metadata, so [Song] holds only what reading the chart needs, and Moonscraper's own length
        string GetPropertiesStringWithoutAudio(Song song, ExportOptions exportOptions)
        {
            string saveString = string.Empty;
            if (exportOptions.targetResolution <= 0)
                exportOptions.targetResolution = song.resolution;

            saveString += string.Format(ChartIOHelper.MetaData.resolution.saveFormat, exportOptions.targetResolution);
            if (song.manualLength.HasValue)
                saveString += string.Format(ChartIOHelper.MetaData.c_cultureInfo, ChartIOHelper.MetaData.length.saveFormat, song.manualLength.Value);

            return saveString;
        }

        string GetSaveString<T>(
            Song song, 
            IList<T> list, 
            ExportOptions exportOptions, 
            ErrorReport errorReport, 
            Song.Instrument instrument = Song.Instrument.Guitar, 
            Song.Difficulty difficulty = Song.Difficulty.Expert
        ) where T : SongObject
        {
            System.Text.StringBuilder saveString = new System.Text.StringBuilder();

            float resolutionScaleRatio = song.ResolutionScaleRatio(exportOptions.targetResolution);

            SongObjectWriteParameters writeParameters = new SongObjectWriteParameters();
            writeParameters.resolutionScaleRatio = resolutionScaleRatio;
            writeParameters.instrument = instrument;
            writeParameters.difficulty = difficulty;
            writeParameters.exportOptions = exportOptions;
            writeParameters.errorReport = errorReport;

            for (int i = 0; i < list.Count; ++i)
            {
                SongObject songObject = list[i];

                // Review notes are kept on this computer, never in the chart
                if (songObject.classID == (int)SongObject.ID.ReviewNote)
                    continue;

                try
                {
                    uint tick = (uint)Mathf.Round(songObject.tick * resolutionScaleRatio) + exportOptions.tickOffset;
                    saveString.Append(Globals.TABSPACE + tick);

                    writeParameters.scaledTick = tick;

                    AppendSongObjectData writeMethod;
                    if (c_songObjectWriteFnLookup.TryGetValue((SongObject.ID)songObject.classID, out writeMethod))
                    {
                        writeMethod(songObject, writeParameters, saveString);
                    }
                    else
                    {
                        throw new Exception("Method not defined. Unable to write data for object " + ((SongObject.ID)songObject.classID).ToString());
                    }

                    saveString.Append(Globals.LINE_ENDING);
                }
                catch (System.Exception e)
                {
                    string error = Logger.LogException(e, "Error with saving object #" + i + " as " + songObject);
                    errorReport.AddError(error);
                }
            }

            return saveString.ToString();
        }

        static int GetSaveNoteNumber(int note, IReadOnlyDictionary<int, int> lookupDict)
        {
            int noteNumber;
            if (!lookupDict.TryGetValue(note, out noteNumber))
            {
                noteNumber = 0;
            }

            return noteNumber;
        }

        static int GetStandardSaveNoteNumber(Note note)
        {
            return GetSaveNoteNumber((int)note.guitarFret, c_guitarNoteToSaveNumberLookup);
        }

        static int GetDrumsSaveNoteNumber(Note note)
        {
            return GetSaveNoteNumber((int)note.drumPad, c_drumNoteToSaveNumberLookup);
        }

        static int GetGHLSaveNoteNumber(Note note)
        {
            return GetSaveNoteNumber((int)note.ghliveGuitarFret, c_ghlNoteToSaveNumberLookup);
        }

        #region Per-object write methods

        static readonly string s_anchorFormat = string.Format(" = A {{0}}{0}{1}{{1}}", Globals.LINE_ENDING, Globals.TABSPACE);
        static readonly string s_bpmFormat = " = B {0}";
        static readonly string s_tsFormat = " = TS {0}";
        static readonly string s_tsDenomFormat = " = TS {0} {1}";
        static readonly string s_sectionFormat = " = E \"section {0}\"";
        static readonly string s_eventFormat = " = E \"{0}\"";
        static readonly string s_chartEventFormat = " = E {0}";
        static readonly string s_starpowerFormat = " = S " + ChartIOHelper.c_starpowerId + " {0}";
        static readonly string s_starpowerDrumFillFormat = " = S " + ChartIOHelper.c_starpowerDrumFillId + " {0}";
        static readonly string s_drumRollStandardFormat = " = S " + ChartIOHelper.c_drumRollStandardId + " {0}";
        static readonly string s_drumRollSpecialFormat = " = S " + ChartIOHelper.c_drumRollSpecialId + " {0}";
        static readonly string s_noteFormat = " = N {0} {1}";

        // Initial tick is automatically written
        static void AppendBpmData(SongObject songObject, in SongObjectWriteParameters writeParameters, StringBuilder output)
        {
            BPM bpm = songObject as BPM;
            if (bpm.anchor != null)
            {
                uint anchorValue = (uint)((double)bpm.anchor * 1000000);
                output.AppendFormat(s_anchorFormat, anchorValue, writeParameters.scaledTick);
            }

            output.AppendFormat(s_bpmFormat, bpm.value);
        }

        static void AppendTsData(SongObject songObject, in SongObjectWriteParameters writeParameters, StringBuilder output)
        {
            TimeSignature ts = songObject as TimeSignature;

            if (ts.denominator == 4)
            {
                output.AppendFormat(s_tsFormat, ts.numerator);
            }
            else
            {
                uint denominatorSaveVal = (uint)Mathf.Log(ts.denominator, 2);
                output.AppendFormat(s_tsDenomFormat, ts.numerator, denominatorSaveVal);
            }
        }

        static void AppendSectionData(SongObject songObject, in SongObjectWriteParameters writeParameters, StringBuilder output)
        {
            Section section = songObject as Section;
            output.AppendFormat(s_sectionFormat, section.title);
        }

        static void AppendEventData(SongObject songObject, in SongObjectWriteParameters writeParameters, StringBuilder output)
        {
            Event songEvent = songObject as Event;
            string eventName = songEvent.title;

            if (songEvent.IsLyric())
            {
                if (writeParameters.exportOptions.substituteCHLyricChars)
                {
                    foreach (var charSubs in LyricHelper.CloneHeroCharSubstitutions)
                    {
                        eventName = eventName.Replace(charSubs.Key, charSubs.Value);
                    }
                }

                // Check for invalid characters
                if (writeParameters.exportOptions.isGeneralSave)
                {
                    string temp = eventName;
                    foreach (var replacement in MsceIOHelper.LyricEventCharReplacementToMsce)
                    {
                        eventName = eventName.Replace(replacement.Key, replacement.Value);
                    }

                    if (eventName != temp && writeParameters.exportOptions.format != ExportOptions.Format.Msce)
                    {
                        writeParameters.errorReport.AddWarning(string.Format("Warning: Found a global event \"{0}\" with invalid character/s. This will force the file to be saved in a propriety format (.msce) and will need to be re-exported to be readable by 3rd party rhythm games.", songEvent.title), true);

                        writeParameters.errorReport.resultantFileType = ChartIOHelper.FileSubType.MoonscraperPropriety;
                    }
                }
                else
                {
                    string doubleQuote = "\"";

                    if (eventName.Contains(doubleQuote))
                    {
                        eventName = eventName.Replace(doubleQuote, LyricHelper.CloneHeroCharSubstitutions[doubleQuote.ToString()]);
                        writeParameters.errorReport.AddWarning(string.Format("Warning: Found a global event \"{0}\" with double quote character/s. This has been automatically replaced with a backtick character as these characters are not supported in these kinds of events within the .chart file format.", songEvent.title));
                    }
                }
            }

            output.AppendFormat(s_eventFormat, eventName);
        }

        static void AppendChartEventData(SongObject songObject, in SongObjectWriteParameters writeParameters, StringBuilder output)
        {
            ChartEvent chartEvent = songObject as ChartEvent;

            string eventName = chartEvent.eventName;

            // Track events are read to the end of the line, so spaces can be saved into a .chart as they are.
            // Msce files still store them as full-width spaces, as older versions of the editor read only the first word.
            // The [Events] section is written before any track, so resultantFileType is already final here.
            if (writeParameters.exportOptions.format == ExportOptions.Format.Msce || writeParameters.errorReport.resultantFileType == ChartIOHelper.FileSubType.MoonscraperPropriety)
            {
                foreach (var replacement in MsceIOHelper.LocalEventCharReplacementToMsce)
                {
                    eventName = eventName.Replace(replacement.Key, replacement.Value);
                }
            }

            output.AppendFormat(s_chartEventFormat, eventName);
        }

        static void AppendStarpowerData(SongObject songObject, in SongObjectWriteParameters writeParameters, StringBuilder output)
        {
            Starpower sp = songObject as Starpower;
            string saveFormat = sp.flags.HasFlag(Starpower.Flags.ProDrums_Activation) ? s_starpowerDrumFillFormat : s_starpowerFormat;

            output.AppendFormat(saveFormat, (uint)Mathf.Round(sp.length * writeParameters.resolutionScaleRatio));
        }

        static void AppendDrumRollData(SongObject songObject, in SongObjectWriteParameters writeParameters, StringBuilder output)
        {
            DrumRoll roll = songObject as DrumRoll;
            string saveFormat = roll.type == DrumRoll.Type.Standard ? s_drumRollStandardFormat : s_drumRollSpecialFormat;

            output.AppendFormat(saveFormat, (uint)Mathf.Round(roll.length * writeParameters.resolutionScaleRatio));
        }

        static void AppendNoteData(SongObject songObject, in SongObjectWriteParameters writeParameters, StringBuilder output)
        {
            Note note = songObject as Note;
            int fretNumber;

            Song.Instrument instrument = writeParameters.instrument;
            Song.Difficulty difficulty = writeParameters.difficulty;

            if (writeParameters.instrument != Song.Instrument.Unrecognised)
            {
                switch (writeParameters.trackLoadType)
                {
                    case ChartIOHelper.TrackLoadType.Drums:
                        {
                            fretNumber = GetDrumsSaveNoteNumber(note);
                            break;
                        }
                    case ChartIOHelper.TrackLoadType.GHLiveGuitar:
                        {
                            fretNumber = GetGHLSaveNoteNumber(note);
                            break;
                        }
                    case ChartIOHelper.TrackLoadType.Guitar:
                    default:
                        {
                            fretNumber = GetStandardSaveNoteNumber(note);
                            break;
                        }
                }
            }
            else
            {
                fretNumber = note.rawNote;
            }

            // Write out the instrument+ version of the note if applicable
            if (writeParameters.exportOptions.forced && note.flags.HasFlag(Note.Flags.DoubleKick) && NoteFunctions.AllowedToBeDoubleKick(note, difficulty))
            {
                Debug.Assert(writeParameters.trackLoadType == ChartIOHelper.TrackLoadType.Drums, "Writing out double kick value on non-drums track");
                fretNumber += ChartIOHelper.c_instrumentPlusOffset;
            }

            output.AppendFormat(s_noteFormat, fretNumber, (uint)Mathf.Round(note.length * writeParameters.resolutionScaleRatio));

            if (writeParameters.exportOptions.forced)
            {
                Note.Flags bannedFlags = Note.GetBannedFlagsForGameMode(Song.InstumentToChartGameMode(instrument));
                Note.Flags noteFlags = note.flags & ~bannedFlags;   // Last ditched error correction. Can't write out forced flags as it will be confused for 5th lane drums notes on drum tracks etc.
                if (noteFlags != Note.Flags.None)
                {
                    // Only need to get the flags of one note of a chord
                    if (note.next == null || (note.next != null && note.next.tick != note.tick))
                    {
#if UNITY_EDITOR
                        // Verify that there are no conflicting flags
                        if (!ChartIOHelper.NoteFlagPriority.AreFlagsValidForAll(noteFlags, out var priority))
                        {
                            Debug.Assert(priority != null);
                            if (priority.blockingFlag != Note.Flags.None)
                            {
                                Debug.LogError($"Conflicting flags found during export. Higher priority: {priority.blockingFlag}, lower priority: {priority.flagToAdd}");
                            }
                            else if (priority.flagToRemove != Note.Flags.None)
                            {
                                Debug.LogError($"Conflicting flags found during export. Higher priority: {priority.flagToAdd}, lower priority: {priority.flagToRemove}");
                            }
                        }
#endif

                        // Write out forced flag
                        {
                            Note.Flags flagToTest = Note.Flags.Forced;
                            if (noteFlags.HasFlag(flagToTest))
                            {
                                int value;
                                if (c_guitarFlagToNumLookup.TryGetValue(flagToTest, out value))  // Todo, if different flags have different values for the same flags, we'll need to use different lookups
                                {
                                    output.Append(Globals.LINE_ENDING);
                                    output.Append(Globals.TABSPACE + writeParameters.scaledTick);
                                    output.AppendFormat(s_noteFormat, value, 0);
                                }
                            }
                        }

                        // Write out tap flag
                        {
                            Note.Flags flagToTest = Note.Flags.Tap;
                            if (noteFlags.HasFlag(flagToTest))
                            {
                                int value;
                                if (c_guitarFlagToNumLookup.TryGetValue(flagToTest, out value))  // Todo, if different flags have different values for the same flags, we'll need to use different lookups
                                {
                                    output.Append(Globals.LINE_ENDING);
                                    output.Append(Globals.TABSPACE + writeParameters.scaledTick);
                                    output.AppendFormat(s_noteFormat, value, 0);
                                }
                            }
                        }
                    }
                }

                if (writeParameters.instrument == Song.Instrument.Drums)
                {
                    // Write out accent/ghost flags
                    {
                        if (noteFlags.HasFlag(Note.Flags.ProDrums_Accent))
                        {
                            int value;
                            if (c_drumNoteAccentSaveLookup.TryGetValue(note.rawNote, out value))
                            {
                                output.Append(Globals.LINE_ENDING);
                                output.Append(Globals.TABSPACE + writeParameters.scaledTick);
                                output.AppendFormat(s_noteFormat, value, 0);
                            }
                        }
                        else
                        {
                            if (noteFlags.HasFlag(Note.Flags.ProDrums_Ghost))
                            {
                                int value;
                                if (c_drumNoteGhostSaveLookup.TryGetValue(note.rawNote, out value))
                                {
                                    output.Append(Globals.LINE_ENDING);
                                    output.Append(Globals.TABSPACE + writeParameters.scaledTick);
                                    output.AppendFormat(s_noteFormat, value, 0);
                                }
                            }
                        }
                    }

                    // Write out cymbal flag for each note
                    int writeValue = ChartIOHelper.c_proDrumsOffset;
                    int noteOffset;
                    if (!c_drumNoteToSaveNumberLookup.TryGetValue(note.rawNote, out noteOffset))
                    {
                        throw new Exception("Cannot find pro drum note offset for note " + note.drumPad.ToString());
                    }

                    writeValue += noteOffset;

                    Note.Flags defaultFlagsForNote;
                    if (!ChartIOHelper.c_drumNoteDefaultFlagsLookup.TryGetValue(note.rawNote, out defaultFlagsForNote))
                    {
                        defaultFlagsForNote = Note.Flags.None;
                    }

                    bool cymbalByDefault = defaultFlagsForNote.HasFlag(Note.Flags.ProDrums_Cymbal);
                    bool flaggedAsCymbal = noteFlags.HasFlag(Note.Flags.ProDrums_Cymbal);
                    bool writeCymbalFlag = cymbalByDefault != flaggedAsCymbal;

                    if (writeCymbalFlag && !note.IsOpenNote())
                    {
                        output.Append(Globals.LINE_ENDING);
                        output.Append(Globals.TABSPACE + writeParameters.scaledTick);
                        output.AppendFormat(s_noteFormat, writeValue, 0);
                    }
                }
            }
        }

        #endregion
    }
}
