using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace NineDTech.AdsKit.Ads
{
    /// <summary>
    /// Keeps paid impressions that arrive off the main thread on disk until AdsKit has logged them.
    /// MAX pays while its full-screen ad covers the game, and the game is paused then: the revenue waits in
    /// <see cref="KitRunner"/>'s memory queue until the next frame. If the player closes the app during or right
    /// after the ad, that queue is gone. With the journal, those impressions are logged on the next launch instead.
    /// Append/MarkDone are safe from any thread; Init and TakePending run on the main thread.
    /// </summary>
    internal static class RevenueJournal
    {
        private const string FileName = "adskit_revenue_journal.txt";
        private static readonly object Lock = new object();
        private static readonly Dictionary<long, string> Open = new Dictionary<long, string>();
        private static string _path;
        private static long _nextId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lock (Lock)
            {
                Open.Clear();
                _path = null;
                _nextId = 0;
            }
        }

        /// <summary>Main thread (Application.persistentDataPath is main-thread only).</summary>
        public static void Init()
        {
            lock (Lock) _path ??= Path.Combine(Application.persistentDataPath, FileName);
        }

        /// <summary>
        /// Impressions a previous session journaled but never logged. Main thread, before any new Append.
        /// Clears the file: the caller logs them now.
        /// </summary>
        public static List<AdRevenueEvent> TakePending()
        {
            var result = new List<AdRevenueEvent>();
            lock (Lock)
            {
                if (_path == null || !File.Exists(_path)) return result;
                try
                {
                    foreach (var line in File.ReadAllLines(_path))
                        if (TryParse(line, out var e)) result.Add(e);
                    File.Delete(_path);
                }
                catch (Exception ex)
                {
                    KitLog.Warn("Revenue journal: could not read " + _path + ": " + ex.Message);
                }
            }
            return result;
        }

        /// <summary>Any thread. Returns the id to pass to <see cref="MarkDone"/>, or -1 if the journal is off.</summary>
        public static long Append(AdRevenueEvent e)
        {
            lock (Lock)
            {
                if (_path == null) return -1;
                var id = ++_nextId;
                Open[id] = Serialize(e);
                Persist();
                return id;
            }
        }

        /// <summary>Any thread. The impression was logged: forget it.</summary>
        public static void MarkDone(long id)
        {
            if (id < 0) return;
            lock (Lock)
            {
                if (!Open.Remove(id)) return;
                Persist();
            }
        }

        // Called under Lock. Usually 0-2 open lines, so the whole file is rewritten each time.
        private static void Persist()
        {
            try
            {
                if (Open.Count == 0)
                {
                    if (File.Exists(_path)) File.Delete(_path);
                    return;
                }
                var sb = new StringBuilder();
                foreach (var line in Open.Values) sb.Append(line).Append('\n');
                File.WriteAllText(_path, sb.ToString());
            }
            catch (Exception ex)
            {
                KitLog.Warn("Revenue journal: could not write " + _path + ": " + ex.Message);
            }
        }

        private static string Serialize(AdRevenueEvent e) => string.Join("\t",
            "v1",
            ((int)e.Format).ToString(CultureInfo.InvariantCulture),
            Clean(e.AdUnitId),
            Clean(e.Network),
            e.Value.ToString("R", CultureInfo.InvariantCulture),
            Clean(e.Currency),
            Clean(e.Precision),
            Clean(e.Placement));

        private static bool TryParse(string line, out AdRevenueEvent e)
        {
            e = default;
            var p = line.Split('\t');
            if (p.Length != 8 || p[0] != "v1") return false; // a torn write from a kill mid-save: skip it
            if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var format)) return false;
            if (!double.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) return false;
            e = new AdRevenueEvent
            {
                Format = (AdFormat)format,
                AdUnitId = p[2],
                Network = p[3],
                Value = value,
                Currency = p[5],
                Precision = p[6],
                Placement = p[7]
            };
            return true;
        }

        private static string Clean(string s) =>
            string.IsNullOrEmpty(s) ? "" : s.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
    }
}
