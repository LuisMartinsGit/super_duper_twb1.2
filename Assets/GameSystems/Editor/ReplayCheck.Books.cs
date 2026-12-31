// ReplayCheck.Books.cs
// `books` in the replay check's orders: the books that a headless batch keeps of a match
// (MatchMetrics: who hit whom with what, who died when and by whose hand, both sides' units
// and stores), kept of a replay while it is watched. So a match somebody has played can be
// asked afterwards what it was that beat them. They lie in the folder of the check, logs/checks.
//
//   use Replays/<match>.twbr
//   books
//   verify

using TheWaningBorder.Core.Diagnostics;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static partial class ReplayCheck
    {
        static bool _books;
        static GameObject _bookkeeper;

        static void BooksBegin()
        {
            if (!_books) return;
            MatchMetrics.Enabled = true;
            _bookkeeper = new GameObject("MatchMetrics of a check", typeof(MatchMetrics));
            Object.DontDestroyOnLoad(_bookkeeper);
        }

        /// <summary>While the match still stands: the last pages are read off the world.</summary>
        static void BooksEnd()
        {
            if (_bookkeeper == null) return;
            MatchMetrics.DumpFinal();
            Say("books: " + System.IO.Path.GetDirectoryName(MatchLogSession.File("Metrics_Damage.csv")));
            MatchMetrics.Enabled = false;
            Object.Destroy(_bookkeeper);
            _bookkeeper = null;
        }
    }
}
