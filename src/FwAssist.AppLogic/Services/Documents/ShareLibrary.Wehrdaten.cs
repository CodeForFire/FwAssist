using FwAssist.AppLogic.Services.Wehrdaten;

namespace FwAssist.AppLogic.Services.Documents;

// The Wehrdaten half of a sync (#210): the known files of the share's .fwassist folder. Each is
// checked whole before the index is written; one that fails keeps the copy the phone had of that kind,
// and the documents and the other kinds still update.
public sealed partial class ShareLibrary
{
    private sealed class WehrdatenRun
    {
        private readonly Dictionary<string, SharedDocument> _old = new(StringComparer.Ordinal);
        private readonly Dictionary<string, SharedDocument> _accepted = new(StringComparer.Ordinal);
        private readonly Func<string, bool> _exists;

        // old is the previous index's list, null when it was another share or there was none; exists
        // tells whether a local name still has its file.
        public WehrdatenRun(IReadOnlyList<SharedDocument>? old, Func<string, bool> exists)
        {
            _exists = exists;
            foreach (var document in old ?? [])
            {
                _old.TryAdd(document.Path, document);
            }
        }

        /// <summary>The files to check this run, each with its kind.</summary>
        public List<(ShareEntry Entry, WehrdatenArt Art)> Wanted { get; } = [];

        /// <summary>What was refused, one per kind, in the order it happened.</summary>
        public List<WehrdatenFehler> Errors { get; } = [];

        /// <summary>
        /// Takes an entry of the folder: a known name under its cap is wanted, a known name over it
        /// refused, and anything else passed over without a word; the folder is the app's.
        /// </summary>
        public void Offer(ShareEntry entry)
        {
            if (!WehrdatenArt.TryOfPath(entry.Path, out var art))
            {
                return;
            }

            if (entry.Size > art.MaxBytes)
            {
                Refuse(art, WehrdatenJson.TooBig(art));
            }
            else
            {
                Wanted.Add((entry, art));
            }
        }

        /// <summary>The previous copy of <paramref name="path"/>, if the phone has one.</summary>
        public SharedDocument? Old(string path) => _old.GetValueOrDefault(path);

        public void Accept(SharedDocument document) => _accepted[document.Path] = document;

        /// <summary>Records why a file of <paramref name="art"/> was refused, and keeps the copy the phone had.</summary>
        public void Refuse(WehrdatenArt art, string message)
        {
            var kept = false;
            if (_old.TryGetValue(art.Path, out var existing) && _exists(existing.LocalFile))
            {
                _accepted[art.Path] = existing;
                kept = true;
            }

            Errors.Add(new WehrdatenFehler(art.Name, kept ? $"{message} Die bisherigen {art.Label} bleiben." : message));
        }

        /// <summary>The files of the new index, in the order of <see cref="WehrdatenArt.All"/>.</summary>
        public List<SharedDocument> Accepted() =>
            WehrdatenArt.All.Where(a => _accepted.ContainsKey(a.Path)).Select(a => _accepted[a.Path]).ToList();
    }
}
