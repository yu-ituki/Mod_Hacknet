using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;

namespace HacknetTabComplete
{
    public static class TabCompleteHandler
    {
        private const int VK_SHIFT = 0x10;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static bool _initialized;
        private static FieldInfo _fiOs;
        private static FieldInfo _fiCurrentLine;
        private static FieldInfo _fiPrompt;
        private static FieldInfo _fiThisComputer;
        private static MethodInfo _miOsWrite;
        private static FieldInfo _fiCompFiles;
        private static FieldInfo _fiFsRoot;
        private static FieldInfo _fiFolderName;
        private static FieldInfo _fiFolderFolders;
        private static FieldInfo _fiFolderFiles;
        private static FieldInfo _fiFileName;
        private static MethodInfo _miGetCurrentFolder;
        private static MethodInfo _miGetFolderAsFarAsPossible;
        private static FieldInfo _fiProgramsList;
        private static MethodInfo _miGetExeList;
        private static MethodInfo _miMoveCursorToEnd;
        private static MethodInfo _miGetLastKeyboardState;
        private static MethodInfo _miIsKeyDown;
        private static object _keysTab;

        private static object _lastTerminal;
        private static List<string> _lastCandidates;
        private static int _lastIndex = -1;
        private static string _lastResultLine;

        private static void EnsureInit(Assembly hacknetAsm)
        {
            if (_initialized) return;

            const BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

            Type tTerminal = hacknetAsm.GetType("Hacknet.Terminal");
            Type tOs = hacknetAsm.GetType("Hacknet.OS");
            Type tComp = hacknetAsm.GetType("Hacknet.Computer");
            Type tFs = hacknetAsm.GetType("Hacknet.FileSystem");
            Type tFolder = hacknetAsm.GetType("Hacknet.Folder");
            Type tFileEntry = hacknetAsm.GetType("Hacknet.FileEntry");
            Type tPrograms = hacknetAsm.GetType("Hacknet.Programs");
            Type tProgramList = hacknetAsm.GetType("Hacknet.ProgramList");
            Type tTextBox = hacknetAsm.GetType("Hacknet.Gui.TextBox");
            Type tGuiData = hacknetAsm.GetType("Hacknet.GuiData");

            _fiOs = tTerminal.GetField("os", bf);
            _fiCurrentLine = tTerminal.GetField("currentLine", bf);
            _fiPrompt = tTerminal.GetField("prompt", bf);
            _fiThisComputer = tOs.GetField("thisComputer", bf);
            _miOsWrite = tOs.GetMethod("write", bf, null, new[] { typeof(string) }, null);
            _fiCompFiles = tComp.GetField("files", bf);
            _fiFsRoot = tFs.GetField("root", bf);
            _fiFolderName = tFolder.GetField("name", bf);
            _fiFolderFolders = tFolder.GetField("folders", bf);
            _fiFolderFiles = tFolder.GetField("files", bf);
            _fiFileName = tFileEntry.GetField("name", bf);
            _miGetCurrentFolder = tPrograms.GetMethod("getCurrentFolder", bf);
            foreach (MethodInfo m in tPrograms.GetMethods(bf))
            {
                if (m.Name == "getFolderAtPathAsFarAsPossible" && m.GetParameters().Length == 3)
                {
                    _miGetFolderAsFarAsPossible = m;
                    break;
                }
            }
            _fiProgramsList = tProgramList.GetField("programs", bf);
            _miGetExeList = tProgramList.GetMethod("getExeList", bf);
            _miMoveCursorToEnd = tTextBox.GetMethod("moveCursorToEnd", bf);
            _miGetLastKeyboardState = tGuiData?.GetMethod("getLastKeyboadState", bf);
            if (_miGetLastKeyboardState != null)
            {
                Type tKbState = _miGetLastKeyboardState.ReturnType;
                _miIsKeyDown = tKbState.GetMethod("IsKeyDown", bf);
                if (_miIsKeyDown != null)
                {
                    Type tKeys = _miIsKeyDown.GetParameters()[0].ParameterType;
                    _keysTab = Enum.ToObject(tKeys, 9); // Keys.Tab
                }
            }

            _initialized = true;
        }

        public static void DoTabComplete(object terminal)
        {
            if (terminal == null) return;

            EnsureInit(terminal.GetType().Assembly);

            // Ignore key-repeat while Tab is held down (1 press = 1 completion)
            if (WasTabDownLastFrame())
            {
                return;
            }

            string currentLine = _fiCurrentLine.GetValue(terminal) as string ?? "";
            if (currentLine.Length == 0)
            {
                ResetState();
                return;
            }

            bool reverse = IsShiftDown();

            // Continue cycling if user pressed Tab repeatedly without editing the line
            if (_lastCandidates != null &&
                _lastCandidates.Count > 1 &&
                ReferenceEquals(terminal, _lastTerminal) &&
                string.Equals(currentLine, _lastResultLine, StringComparison.Ordinal))
            {
                if (_lastIndex < 0)
                {
                    _lastIndex = reverse ? _lastCandidates.Count - 1 : 0;
                }
                else
                {
                    _lastIndex = reverse
                        ? (_lastIndex - 1 + _lastCandidates.Count) % _lastCandidates.Count
                        : (_lastIndex + 1) % _lastCandidates.Count;
                }

                string nextLine = _lastCandidates[_lastIndex];
                ApplyLine(terminal, nextLine);
                _lastResultLine = nextLine;
                return;
            }

            ResetState();

            object os = _fiOs.GetValue(terminal);
            List<string> candidates = BuildCandidates(os, currentLine);

            if (candidates.Count == 0)
            {
                return;
            }

            if (candidates.Count == 1)
            {
                ApplyLine(terminal, candidates[0]);
                return;
            }

            // Multiple candidates: print candidate list (like Linux / original Hacknet)
            string prompt = _fiPrompt.GetValue(terminal) as string ?? "> ";
            _miOsWrite.Invoke(os, new object[] { prompt + currentLine });
            for (int i = 0; i < candidates.Count; i++)
            {
                _miOsWrite.Invoke(os, new object[] { candidates[i] });
            }

            string commonPrefix = GetLongestCommonPrefix(candidates);

            _lastTerminal = terminal;
            _lastCandidates = candidates;

            if (commonPrefix.Length > currentLine.Length)
            {
                // First Tab extends to longest common prefix (bash-style); next Tab starts cycling candidates
                ApplyLine(terminal, commonPrefix);
                _lastIndex = -1;
                _lastResultLine = commonPrefix;
            }
            else
            {
                // Already at common prefix (or empty arg like "rm "): immediately pick first/last candidate and cycle
                _lastIndex = reverse ? candidates.Count - 1 : 0;
                string selected = candidates[_lastIndex];
                ApplyLine(terminal, selected);
                _lastResultLine = selected;
            }
        }

        private static List<string> BuildCandidates(object os, string currentLine)
        {
            var list = new List<string>();
            int spaceIdx = currentLine.IndexOf(' ');

            if (spaceIdx >= 1)
            {
                string cmd = currentLine.Substring(0, spaceIdx);
                string arg = currentLine.Substring(spaceIdx + 1);

                if (cmd.Equals("upload", StringComparison.Ordinal) || cmd.Equals("up", StringComparison.Ordinal))
                {
                    object thisComp = _fiThisComputer.GetValue(os);
                    object fs = _fiCompFiles.GetValue(thisComp);
                    object rootFolder = _fiFsRoot.GetValue(fs);

                    int lastSlash = arg.LastIndexOf('/');
                    string pathPrefix = lastSlash >= 0 ? arg.Substring(0, lastSlash + 1) : "";
                    if (pathPrefix.StartsWith("/", StringComparison.Ordinal))
                    {
                        pathPrefix = pathPrefix.Substring(1);
                    }
                    string partial = lastSlash >= 0 ? arg.Substring(lastSlash + 1) : arg;

                    object folder = string.IsNullOrEmpty(arg)
                        ? rootFolder
                        : _miGetFolderAsFarAsPossible.Invoke(null, new object[] { arg, os, rootFolder });

                    bool invalidPath = ReferenceEquals(folder, rootFolder) && pathPrefix.Length > 1;
                    if (folder == null) folder = rootFolder;

                    if (!invalidPath)
                    {
                        CollectFolderEntries(folder, partial, cmd + " " + pathPrefix, list);
                    }
                }
                else
                {
                    object folder;
                    string pathPrefix = "";
                    string partial = arg;

                    int lastSlash = arg.LastIndexOf('/');
                    if (lastSlash >= 0)
                    {
                        pathPrefix = arg.Substring(0, lastSlash + 1);
                        partial = arg.Substring(lastSlash + 1);
                        object curFolder = _miGetCurrentFolder.Invoke(null, new object[] { os });
                        folder = _miGetFolderAsFarAsPossible.Invoke(null, new object[] { pathPrefix, os, curFolder });
                        if (folder == null) folder = curFolder;
                    }
                    else
                    {
                        folder = _miGetCurrentFolder.Invoke(null, new object[] { os });
                    }

                    if (folder != null)
                    {
                        CollectFolderEntries(folder, partial, cmd + " " + pathPrefix, list);
                    }
                }
            }
            else
            {
                var allCommands = new List<string>();
                if (_fiProgramsList.GetValue(null) is IEnumerable progs)
                {
                    foreach (object p in progs)
                    {
                        if (p is string s) allCommands.Add(s);
                    }
                }
                if (_miGetExeList.Invoke(null, new object[] { os }) is IEnumerable exes)
                {
                    foreach (object e in exes)
                    {
                        if (e is string s) allCommands.Add(s);
                    }
                }

                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < allCommands.Count; i++)
                {
                    string c = allCommands[i];
                    if (c.StartsWith(currentLine, StringComparison.OrdinalIgnoreCase) && seen.Add(c))
                    {
                        list.Add(c);
                    }
                }
            }

            return list;
        }

        private static void CollectFolderEntries(object folder, string partial, string prefix, List<string> list)
        {
            if (_fiFolderFolders.GetValue(folder) is IEnumerable subFolders)
            {
                foreach (object sf in subFolders)
                {
                    string name = _fiFolderName.GetValue(sf) as string;
                    if (name != null && (partial.Length == 0 || name.StartsWith(partial, StringComparison.InvariantCultureIgnoreCase)))
                    {
                        list.Add(prefix + name + "/");
                    }
                }
            }

            if (_fiFolderFiles.GetValue(folder) is IEnumerable files)
            {
                foreach (object f in files)
                {
                    string name = _fiFileName.GetValue(f) as string;
                    if (name != null && (partial.Length == 0 || name.StartsWith(partial, StringComparison.InvariantCultureIgnoreCase)))
                    {
                        list.Add(prefix + name);
                    }
                }
            }
        }

        private static string GetLongestCommonPrefix(List<string> items)
        {
            string prefix = items[0];
            for (int i = 1; i < items.Count; i++)
            {
                string s = items[i];
                int len = Math.Min(prefix.Length, s.Length);
                int j = 0;
                while (j < len && char.ToLowerInvariant(prefix[j]) == char.ToLowerInvariant(s[j]))
                {
                    j++;
                }
                prefix = prefix.Substring(0, j);
                if (prefix.Length == 0) break;
            }
            return prefix;
        }

        private static void ApplyLine(object terminal, string line)
        {
            _fiCurrentLine.SetValue(terminal, line);
            _miMoveCursorToEnd.Invoke(null, new object[] { line });
        }

        private static void ResetState()
        {
            _lastTerminal = null;
            _lastCandidates = null;
            _lastIndex = -1;
            _lastResultLine = null;
        }

        private static bool WasTabDownLastFrame()
        {
            if (_miGetLastKeyboardState == null || _miIsKeyDown == null || _keysTab == null)
            {
                return false;
            }
            try
            {
                object lastKb = _miGetLastKeyboardState.Invoke(null, null);
                return lastKb != null && (bool)_miIsKeyDown.Invoke(lastKb, new[] { _keysTab });
            }
            catch
            {
                return false;
            }
        }

        private static bool IsShiftDown()
        {
            try
            {
                return (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0;
            }
            catch
            {
                return false;
            }
        }
    }
}
