// Selector.cs
//
// Which library titles belong in a collection: the downloaded list and the library sources put together, narrowed by
// the library filters, minus everything that is excluded. Used by the sync and by the poster preview, so both always
// agree. No Emby and no network in here.
//
// The order, also described in the README:
//   1. only titles in the chosen libraries count ('library', per collection or in [global])
//   2. tmdb_* / release_years, mdblist, title and tag each ADD titles
//   3. genre, studio, director and country each NARROW that down; with none of the sources above they search the whole
//      library instead
//   4. an exclude always wins, whatever source the title came from
//   5. limit keeps the best rated of what is left

using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimateCollections.Core
{
    public sealed class Selection
    {
        public HashSet<long> Want { get; set; } = new HashSet<long>();
        public int Listed { get; set; }             // how many titles the sources had, in the library or not
        public List<(LibraryItem item, string key, string value)> LeftOut { get; } = new List<(LibraryItem, string, string)>();
        public int BeforeLimit { get; set; }
        public List<string> Warnings { get; } = new List<string>();
    }

    public static class Selector
    {
        // list: the downloaded part (null = none). libraryNames and byDirector (name -> item ids) come from Emby and are
        // only asked when the collection uses them.
        public static Selection Select(CollectionsConfig cfg, CollectionDefinition c, SourceList list, List<LibraryItem> movies,
            List<LibraryItem> shows, Func<List<string>> libraryNames, Func<string, HashSet<long>> byDirector)
        {
            var s = new Selection();
            var limit = Limit(c);
            var libs = c.GetList("library").Count > 0 ? c.GetList("library") : cfg.Libraries;
            if (libs.Count > 0)
            {
                CheckLibraries(libs, libraryNames());
                movies = movies.Where(i => i.Libraries.Any(l => Has(libs, l))).ToList();
                shows = shows.Where(i => i.Libraries.Any(l => Has(libs, l))).ToList();
            }
            var pool = c.WantsTv ? movies.Concat(shows).ToList() : movies;

            // ---- sources that add ----
            var want = new HashSet<long>();
            if (list != null)
            {
                s.Listed = list.Listed;
                want.UnionWith(Matcher.ByIds(list.Tmdb, list.Imdb, movies));
                if (c.WantsTv)
                    want.UnionWith(Matcher.ByIds(list.TvTmdb, list.TvImdb, shows));
            }
            if (c.GetList("title").Count > 0)
            {
                var byTitle = Matcher.ByTitle(c, pool);
                want.UnionWith(byTitle);
                s.Listed += byTitle.Count;
            }
            var tags = c.GetList("tag");
            if (tags.Count > 0)
            {
                foreach (var t in tags.Where(t => !pool.Any(i => Has(i.Tags, t))))
                    s.Warnings.Add($"no title in your library has the tag '{t}'{Hint(t, pool.SelectMany(i => i.Tags))}");
                var byTag = pool.Where(i => i.Tags.Any(t => Has(tags, t))).Select(i => i.Id).ToList();
                want.UnionWith(byTag);
                s.Listed += byTag.Count;
            }

            // ---- filters that narrow ----
            var whole = !Keys.Adding.Any(c.Has);
            if (whole)
                want.UnionWith(pool.Select(i => i.Id));
            Narrow(s, want, c, "genre", pool, i => i.Genres, x => x);
            Narrow(s, want, c, "studio", pool, i => i.Studios, x => x);
            Narrow(s, want, c, "country", pool, i => i.Countries, Country.Normalize);
            var directors = c.GetList("director");
            if (directors.Count > 0)
            {
                var ids = new HashSet<long>();
                foreach (var d in directors)
                {
                    var found = byDirector(d);
                    if (!pool.Any(i => found.Contains(i.Id)))
                        s.Warnings.Add($"no title in your library has the director '{d}'");
                    ids.UnionWith(found);
                }
                if (!pool.Any(i => ids.Contains(i.Id)))
                    throw new InvalidOperationException(s.Warnings.Last());
                want.IntersectWith(ids);
            }
            if (whole)
                s.Listed = want.Count;

            // ---- excludes ----
            foreach (var i in pool.Where(i => want.Contains(i.Id)))
            {
                var why = Excluded(c, i, list);
                if (why == null)
                    continue;
                s.LeftOut.Add((i, why.Value.key, why.Value.value));
                want.Remove(i.Id);
            }

            s.BeforeLimit = want.Count;
            if (limit.HasValue && want.Count > limit.Value)
                want = new HashSet<long>(pool.Where(i => want.Contains(i.Id)).OrderByDescending(i => i.Rating ?? -1).ThenBy(i => i.Id)
                    .Take(limit.Value).Select(i => i.Id));
            s.Want = want;
            return s;
        }

        // The first exclude that hits, or null. exclude_genre uses Emby's genres (TMDb searches also leave the genre out
        // themselves); exclude_keyword needs TMDb's answer, see SourceList.ExcludedTmdb.
        static (string key, string value)? Excluded(CollectionDefinition c, LibraryItem i, SourceList list)
        {
            foreach (var v in c.GetList("exclude_tag"))
                if (Has(i.Tags, v))
                    return ("exclude_tag", v);
            foreach (var v in c.GetList("exclude_title"))
                if (v.Length > 0 && (i.Name ?? "").IndexOf(v, StringComparison.OrdinalIgnoreCase) >= 0)
                    return ("exclude_title", v);
            foreach (var v in c.GetList("exclude_genre"))
                if (Has(i.Genres, v))
                    return ("exclude_genre", v);
            if (list != null && long.TryParse(i.TmdbId, out var id) && (i.IsSeries ? list.ExcludedTvTmdb : list.ExcludedTmdb).Contains(id))
                return ("exclude_keyword", string.Join(" or ", c.GetList("exclude_keyword")));
            return null;
        }

        // Several lines of one key = ANY of them. A value nothing in the library has is most likely a typo: with other
        // lines that do match it is a warning, on its own it stops this collection, so a typo never empties it.
        static void Narrow(Selection s, HashSet<long> want, CollectionDefinition c, string key, List<LibraryItem> pool,
            Func<LibraryItem, string[]> values, Func<string, string> norm)
        {
            var lines = c.GetList(key);
            if (lines.Count == 0)
                return;
            var wanted = new HashSet<string>(lines.Select(norm), StringComparer.OrdinalIgnoreCase);
            var hits = new HashSet<long>(pool.Where(i => values(i).Any(v => wanted.Contains(norm(v)))).Select(i => i.Id));
            var all = new HashSet<string>(pool.SelectMany(values).Select(norm), StringComparer.OrdinalIgnoreCase);
            if (all.Count == 0)
                throw new InvalidOperationException($"Emby has no {key} stored for any title this collection looks at");
            foreach (var l in lines.Where(l => !all.Contains(norm(l))))
                s.Warnings.Add($"no title in your library has the {key} '{l}'{Hint(l, pool.SelectMany(values))}");
            if (hits.Count == 0)
                throw new InvalidOperationException(s.Warnings.Last());
            want.IntersectWith(hits);
        }

        // "; did you mean Marvel Studios, Marvel Entertainment?": names in the library that contain the text (or the other
        // way round), most used first.
        static string Hint(string text, IEnumerable<string> names)
        {
            if (text.Length < 2)
                return "";
            var near = names.Where(n => n.Length > 2 && (n.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                         text.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0))
                .GroupBy(n => n, StringComparer.OrdinalIgnoreCase).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .Take(5).Select(g => g.Key).ToList();
            return near.Count == 0 ? "" : $"; did you mean {string.Join(", ", near)}?";
        }

        static void CheckLibraries(IEnumerable<string> wanted, List<string> names)
        {
            foreach (var l in wanted.Where(l => !Has(names, l)))
                throw new InvalidOperationException($"there is no library called '{l}' (yours: {string.Join(", ", names)})");
        }

        static int? Limit(CollectionDefinition c)
        {
            var v = c.Get("limit");
            if (v == null)
                return null;
            if (!int.TryParse(v, out var n) || n < 1)
                throw new ConfigException($"limit needs a number of 1 or more, e.g. 'limit 100' (got '{v}')");
            return n;
        }

        static bool Has(IEnumerable<string> list, string v) => list.Any(x => string.Equals(x, v, StringComparison.OrdinalIgnoreCase));

        // One log line for what the excludes took out: "left out 3 titles: exclude_genre Horror 2, exclude_tag kids 1".
        public static string LeftOutSummary(Selection s) =>
            $"left out {s.LeftOut.Count} title{(s.LeftOut.Count == 1 ? "" : "s")}: " +
            string.Join(", ", s.LeftOut.GroupBy(x => $"{x.key} {x.value}").OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}"));
    }

    // Emby stores most countries as a name ("United States of America"), but some titles have a two-letter code ("us"), often
    // ones added years ago (34 of 3130 movies on a real server, 2026-12-17; its TV shows had no country at all). Both, and
    // the usual short forms, count as the same country.
    public static class Country
    {
        static readonly string[][] Same =
        {
            new[] { "united states of america", "united states", "usa", "us" },
            new[] { "united kingdom", "great britain", "uk", "gb" },
            new[] { "canada", "ca" }, new[] { "germany", "de" }, new[] { "france", "fr" }, new[] { "australia", "au" },
            new[] { "japan", "jp" }, new[] { "china", "cn" }, new[] { "spain", "es" }, new[] { "italy", "it" },
            new[] { "new zealand", "nz" }, new[] { "south korea", "korea", "kr" }, new[] { "czech republic", "czechia", "cz" },
            new[] { "ireland", "ie" }, new[] { "india", "in" }, new[] { "mexico", "mx" }, new[] { "brazil", "br" },
            new[] { "argentina", "ar" }, new[] { "sweden", "se" }, new[] { "norway", "no" }, new[] { "denmark", "dk" },
            new[] { "finland", "fi" }, new[] { "iceland", "is" }, new[] { "netherlands", "the netherlands", "nl" },
            new[] { "belgium", "be" }, new[] { "austria", "at" }, new[] { "switzerland", "ch" }, new[] { "poland", "pl" },
            new[] { "hungary", "hu" }, new[] { "romania", "ro" }, new[] { "greece", "gr" }, new[] { "portugal", "pt" },
            new[] { "turkey", "türkiye", "tr" }, new[] { "russia", "russian federation", "ru" }, new[] { "ukraine", "ua" },
            new[] { "israel", "il" }, new[] { "south africa", "za" }, new[] { "hong kong", "hk" }, new[] { "taiwan", "tw" },
            new[] { "thailand", "th" }, new[] { "philippines", "ph" }, new[] { "indonesia", "id" },
        };

        static readonly Dictionary<string, string> Names = Same.SelectMany(g => g.Select(n => (n, g[0])))
            .ToDictionary(x => x.Item1, x => x.Item2, StringComparer.OrdinalIgnoreCase);

        public static string Normalize(string v) => Names.TryGetValue((v ?? "").Trim(), out var n) ? n : (v ?? "").Trim();
    }

    // Which libraries a file is in, by its path.
    public static class LibraryPaths
    {
        public static string[] For(string path, IEnumerable<(string name, string[] folders)> libraries)
        {
            if (string.IsNullOrEmpty(path))
                return Array.Empty<string>();
            var p = Clean(path);
            return libraries.Where(l => (l.folders ?? Array.Empty<string>()).Any(f => !string.IsNullOrEmpty(f) &&
                p.StartsWith(Clean(f) + "/", StringComparison.OrdinalIgnoreCase))).Select(l => l.name).ToArray();
        }

        // Windows and network paths too: one kind of slash, none at the end.
        static string Clean(string p) => p.Replace('\\', '/').TrimEnd('/');
    }
}
