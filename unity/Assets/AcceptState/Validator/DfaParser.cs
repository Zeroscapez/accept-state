using System;
using System.Collections.Generic;
using System.Linq;

namespace AcceptState.Validator
{
    public static class DfaParser
    {
        public static Dfa Parse(string text)
        {
            string alphabet = null, start = null;
            var accept = new List<string>();
            var transitions = new List<(string from, string symbols, string to, int line)>();

            string[] lines = text.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int hash = line.IndexOf('#');
                if (hash >= 0) line = line.Substring(0, hash);
                line = line.Trim();
                if (line.Length == 0) continue;

                if (TryHeader(line, "alphabet", out string value)) alphabet = value.Replace(" ", "").Replace(",", "");
                else if (TryHeader(line, "start", out value)) start = value;
                else if (TryHeader(line, "accept", out value))
                    accept.AddRange(value.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries));
                else
                {
                    string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length != 3)
                        throw new FormatException($"Line {i + 1}: expected \"from symbol(s) to\", got \"{line}\".");
                    transitions.Add((parts[0], parts[1], parts[2], i + 1));
                }
            }

            if (string.IsNullOrEmpty(alphabet)) throw new FormatException("Missing \"alphabet:\" line.");
            if (string.IsNullOrEmpty(start)) throw new FormatException("Missing \"start:\" line.");

            var dfa = new Dfa(alphabet);
            var ids = new Dictionary<string, int>();
            int Id(string name)
            {
                if (!ids.TryGetValue(name, out int id)) ids[name] = id = dfa.AddState();
                return id;
            }

            dfa.Start = Id(start);
            foreach (string f in accept) dfa.SetAccepting(Id(f), true);
            foreach (var t in transitions)
                foreach (string sym in t.symbols.Split(','))
                {
                    if (sym.Length != 1)
                        throw new FormatException($"Line {t.line}: \"{sym}\" is not a single symbol.");
                    if (!dfa.Alphabet.Contains(sym[0]))
                        throw new FormatException($"Line {t.line}: '{sym}' is not in the alphabet.");
                    if (!dfa.TryAddTransition(Id(t.from), sym[0], Id(t.to)))
                        throw new FormatException($"Line {t.line}: {t.from} already has a move on '{sym}'.");
                }
            return dfa;
        }

        private static bool TryHeader(string line, string name, out string value)
        {
            value = null;
            if (!line.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase)) return false;
            value = line.Substring(name.Length + 1).Trim();
            return true;
        }
    }
}
