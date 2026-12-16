using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // One gameplay tip, shown on a fresh Results screen (ResultsView). The id is what a profile records as shown, so keep it
    // when rewording the text; a removed tip's id is simply ignored.
    [Serializable] public sealed class ResultsTip
    {
        [Tooltip("The profile's record of having shown it this round; keep it when rewording.")] public string id;
        [TextArea] public string text;
    }

    // The tips Results draws from after each completed world. Drawn like a shuffled deck per profile (TipDeck): every tip shows
    // once, in random order, before any repeats, and a new round never opens with the tip that closed the last one.
    [CreateAssetMenu(menuName = "EcoSphere/Results Tips")]
    public sealed class ResultsTipCatalog : ScriptableObject
    {
        [Tooltip("Shown before each tip, in the heading's gold.")] public string heading = "Tip";
        public List<ResultsTip> tips = new List<ResultsTip>();

        public ResultsTip Find(string id) => tips.Find(tip => tip != null && tip.id == id);
        public List<string> Ids()
        {
            var ids = new List<string>();
            foreach (var tip in tips) if (tip != null && !string.IsNullOrWhiteSpace(tip.id)) ids.Add(tip.id);
            return ids;
        }

        static ResultsTipCatalog current;
        public static ResultsTipCatalog Current => current ? current : current = Resources.Load<ResultsTipCatalog>("ResultsTips");

        public void Validate()
        {
            var ids = new HashSet<string>();
            foreach (var tip in tips)
                if (tip == null || string.IsNullOrWhiteSpace(tip.id) || !ids.Add(tip.id) || string.IsNullOrWhiteSpace(tip.text))
                    throw new InvalidOperationException("ResultsTips needs unique ids and text for every tip");
        }
    }

    // A shuffled deck over a set of ids, kept as the ids already dealt this round (so ids added later join the current round,
    // and removed ones drop out). Reusable for anything else that should cycle through every option before repeating.
    public static class TipDeck
    {
        // Deals the next id and records it in dealt; null when there are none. previous (the last id dealt, possibly from the
        // round before) is never dealt twice in a row while another id is available.
        public static string Next(IReadOnlyList<string> ids, List<string> dealt, string previous, System.Random random)
        {
            if (ids == null || ids.Count == 0) return null;
            var undealt = new List<string>();
            foreach (var id in ids) if (!dealt.Contains(id)) undealt.Add(id);
            if (undealt.Count == 0) { dealt.Clear(); undealt.AddRange(ids); }
            if (undealt.Count > 1) undealt.Remove(previous);
            var pick = undealt[random.Next(undealt.Count)];
            dealt.Add(pick);
            return pick;
        }
    }
}
