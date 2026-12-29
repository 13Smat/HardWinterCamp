using System;
using System.IO;
using HardWinterCamp.Simulation;
using UnityEngine;

namespace HardWinterCamp.Presentation
{
    /// <summary>
    /// Dev-only launch options. Normal play is unchanged unless -hwc-auto is passed.
    /// Automation must name its own data directory, and that directory must not be
    /// the player's save folder.
    /// </summary>
    public static class PlaytestLaunch
    {
        static bool _read;
        static bool _auto;
        static string _dataDir;
        static string _ioDir;

        public static bool AutoEnabled
        {
            get { Read(); return _auto; }
        }

        public static string IoDir
        {
            get { Read(); return _ioDir; }
        }

        public static bool TryResolveDataRoot(string playerDataDir, out string root, out string error)
        {
            Read();
            error = null;
            if (!_auto && string.IsNullOrEmpty(_dataDir))
            {
                root = playerDataDir;
                return true;
            }

            if (string.IsNullOrEmpty(_dataDir))
            {
                root = null;
                error = "-hwc-auto requires -hwc-data-dir so test runs cannot touch the player's saves.";
                return false;
            }

            string full;
            try
            {
                full = Path.GetFullPath(_dataDir);
            }
            catch (Exception ex)
            {
                root = null;
                error = "Bad -hwc-data-dir: " + ex.Message;
                return false;
            }

            if (!PlaytestCommandParser.IsIsolatedDataDir(full, Path.GetFullPath(playerDataDir)))
            {
                root = null;
                error = "-hwc-data-dir points at the player's data folder.";
                return false;
            }

            root = full;
            return true;
        }

        static void Read()
        {
            if (_read)
            {
                return;
            }
            _read = true;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-hwc-auto")
                {
                    _auto = true;
                }
                else if (args[i] == "-hwc-data-dir" && i + 1 < args.Length)
                {
                    _dataDir = args[i + 1];
                }
                else if (args[i] == "-hwc-io-dir" && i + 1 < args.Length)
                {
                    _ioDir = args[i + 1];
                }
            }
        }
    }
}
